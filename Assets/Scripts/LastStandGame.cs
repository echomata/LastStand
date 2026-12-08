using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class LastStandGame : MonoBehaviour
{
    [Header("Screen backgrounds (optional PNG textures)")]
    public Texture2D mainMenu, pauseMenu, exitConfirmation, victory, defeat;
    [Header("Sound overrides (optional AudioClips)")]
    public AudioClip sniperShot, swordStrike, parryClash, rain, music;

    [Header("Round lengths (seconds)")]
    [SerializeField, Min(1f)] float roundTwoDuration = 60f;
    [SerializeField, Min(1f)] float roundThreeDuration = 60f;

    enum Page { Main, Play, Pause, Settings, Exit, Victory, Defeat, KitSelection, UpgradeSelection }
    Page page, settingsReturn, exitReturn;
    Camera eye;
    bool godMode;
    const int MaxHealth = 10;
    public int CurrentHealth => health;
    public int MaximumHealth => MaxHealth;
    public bool IsGameplayActive => page == Page.Play && !IsScreenshotMode;
    public event System.Action<int, int> OnHealthChanged;
    const float ParryCooldown = .54f;
    float yaw, pitch, elapsed, roundStart, guardUntil, attackAt, guardAt, lastDamage;
    float nextSniper, nextFighter, nextAim, nextSwing, noticeUntil;
    int round, health, deflections, sequence;
    string notice;
    bool finalSniper, bossSpawned;
    float master, effects, sensitivity;
    float RoundDuration => round switch
    {
        2 => roundTwoDuration,
        3 => roundThreeDuration,
        _ => 60f
    };
    readonly List<Sniper> snipers = new();
    readonly List<Fighter> fighters = new();
    static readonly string[] titles = { "First light", "Crossfire", "Close quarters", "Steel rain", "The Warden" };

    void Start()
    {
        eye = GetComponent<Camera>();
        ReadArena();
        BuildAudio();
        ReadSettings();
        ResetPose();
        InitializeMenus();
        Show(Page.Main);
    }

    void ResetPose()
    {
        yaw = Mathf.DeltaAngle(0, startRotation.eulerAngles.y);
        pitch = Mathf.DeltaAngle(0, startRotation.eulerAngles.x);
        transform.SetPositionAndRotation(startPosition, startRotation);
    }

    void ClearEnemies()
    {
        foreach (var s in snipers) Destroy(s.root.gameObject);
        foreach (var f in fighters) Destroy(f.root.gameObject);
        snipers.Clear();
        fighters.Clear();
        ClearDeflectedShots();
    }

    void Begin()
    {
        ClearEnemies();
        godMode = false;
        elapsed = 0;
        round = deflections = sequence = 0;
        SetHealth(MaxHealth);
        guardUntil = attackAt = guardAt = lastDamage = -10;
        SelectedKit = Kit.Balanced;
        SelectedUpgrade = Upgrade.None;
        ActiveDeflectionMode = DeflectionMode.AutoReturn;
        jumpOffset = jumpVelocity = 0;
        blockingBullets = false;
        ResetPose();
        Show(Page.KitSelection);
    }

    void NextRound()
    {
        round++;
        flowParries = 0;
        flowUntil = 0;
        roundTwoPatternNumber = 0;
        roundTwoStaggered = false;
        roundTwoSingle = false;
        roundTwoSinglesRemaining = Random.Range(1, 3);
        nextRoundTwoPattern = elapsed;
        roundStart = elapsed;
        nextSniper = nextFighter = nextAim = nextSwing = elapsed;
        finalSniper = bossSpawned = false;
        jumpOffset = jumpVelocity = 0;
        Vector3 position = transform.position;
        position.y = startPosition.y;
        transform.position = position;
        Signal(titles[round-1].ToUpperInvariant(), 2.5f);
    }

    void Show(Page value)
    {
        page = value;
        bool play = page == Page.Play && !IsScreenshotMode;
        bool cameraControl = play || IsScreenshotMode;
        Cursor.lockState = cameraControl ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !cameraControl;
        blade.gameObject.SetActive(play);
        if (!play && fxSource) fxSource.Stop();
        if (!play) blockingBullets = false;
        if (rainSource && page != Page.Settings && page != Page.Exit)
            rainSource.mute = page == Page.Main || page == Page.KitSelection;
        UpdateMenuScreens();
        healthHud.SetVisible(play);
    }

    void Signal(string message, float seconds)
    {
        notice = message;
        noticeUntil = elapsed + seconds;
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused && !IsScreenshotMode && page == Page.Play) Show(Page.Pause);
    }

    void Update()
    {
        var keys = Keyboard.current;
        var mouse = Mouse.current;
        if (keys != null && keys.f8Key.wasPressedThisFrame)
        {
            SetScreenshotMode(!IsScreenshotMode);
            return;
        }
        if (IsScreenshotMode)
        {
            UpdateCamera(keys, mouse, Time.deltaTime);
            return;
        }
        if (keys != null && keys.escapeKey.wasPressedThisFrame)
        {
            if (page == Page.Play) Show(Page.Pause);
            else if (page == Page.Pause) Show(Page.Play);
            else if (page == Page.Settings) Show(settingsReturn);
            else if (page == Page.Exit) Show(exitReturn);
            else OpenExit();
            return;
        }
        if (page != Page.Play) return;
        if (keys != null && deflectionToggleKey != Key.None && keys[deflectionToggleKey].wasPressedThisFrame)
            ToggleDeflectionMode();
        if (keys != null && keys.f5Key.wasPressedThisFrame)
        {
            godMode = !godMode;
            Signal(godMode ? "GOD MODE ON" : "GOD MODE OFF", 1.5f);
        }
        if (keys != null && keys.f6Key.wasPressedThisFrame)
        {
            ClearEnemies();
            FinishRound();
            return;
        }
        float dt = Time.deltaTime;
        elapsed += dt;
        UpdateCamera(keys, mouse, dt);
        UpdateJump(keys, dt);
        blockingBullets = SelectedKit == Kit.Brawler && mouse != null && mouse.rightButton.isPressed;
        if (mouse != null)
        {
            if (mouse.rightButton.wasPressedThisFrame && elapsed >= guardAt + ParryCooldown)
            {
                guardAt = elapsed;
                guardUntil = elapsed + .32f;
            }
            if (SelectedKit != Kit.ParryGod && mouse.leftButton.wasPressedThisFrame && elapsed >= attackAt + .44f)
            {
                attackAt = elapsed;
                Strike();
            }
        }
        float swing = Mathf.Sin(Mathf.PI * Mathf.Clamp01((elapsed-attackAt)/.36f));
        float guard = blockingBullets ? 1 : Mathf.Clamp01((guardUntil-elapsed)*12);
        blade.localRotation = bladeRestRotation * Quaternion.Euler(18*swing,0,70*guard+86*swing);
        RunWave();
    }

    void RunWave()
    {
        if (page != Page.Play || IsScreenshotMode) return;
        float age = elapsed - roundStart;
        SpawnWaveEnemies(age);
        TickSnipers();
        if (page != Page.Play) return;
        TickDeflectedShots();
        if (page != Page.Play) return;
        TickFighters();
        if (SelectedKit == Kit.Brawler && round < 5 && age >= RoundDuration && fighters.Count == 0)
        {
            ClearEnemies();
            FinishRound();
            return;
        }
        if (page != Page.Play || !finalSniper || snipers.Count + fighters.Count != 0) return;
        FinishRound();
    }

    void FinishRound()
    {
        if (!IsGameplayActive) return;
        ClearDeflectedShots();
        SetHealth(MaxHealth);
        if (round == 5) Show(Page.Victory);
        else if (round == 2)
        {
            ClearEnemies();
            Show(Page.UpgradeSelection);
        }
        else NextRound();
    }

    void SetHealth(int value)
    {
        health = Mathf.Clamp(value, 0, MaxHealth);
        OnHealthChanged?.Invoke(health, MaxHealth);
    }

    void Hurt()
    {
        if (page != Page.Play || IsScreenshotMode || godMode || elapsed-lastDamage < .45f) return;
        lastDamage = elapsed;
        SetHealth(health - 1);
        if (health == 0) Show(Page.Defeat);
    }
}