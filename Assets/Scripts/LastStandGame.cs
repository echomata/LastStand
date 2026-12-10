using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public partial class LastStandGame : MonoBehaviour
{
    [Header("Screens")]
    public Texture2D mainMenu;
    public Texture2D pauseMenu;
    public Texture2D exitConfirmation;
    public Texture2D victory;
    public Texture2D defeat;
    [Header("Sniper Sound")]
    [InspectorName("Sniper Shot Sound")] public AudioClip sniperShot;
    [Range(0f, 1f)] public float sniperShotVolume = 1f;
    [Header("Sword Sound")]
    [InspectorName("Sword Swing Sound")] public AudioClip swordStrike;
    [Range(0f, 1f), InspectorName("Sword Swing Volume")] public float swordStrikeVolume = 1f;
    [Header("Parry Sound")]
    [InspectorName("Parry Sound")] public AudioClip parryClash;
    [Range(0f, 1f)] public float parryVolume = 1f;
    [Header("Rain Sound")]
    public AudioClip rain;
    [Range(0f, 1f)] public float rainVolume = .17f;
    [Header("Menu Music")]
    [InspectorName("Menu Music")] public AudioClip mainMenuMusic;
    [Range(0f, 1f), InspectorName("Menu Music Volume")] public float mainMenuMusicVolume = .5f;
    [Header("Game Music")]
    [FormerlySerializedAs("music"), InspectorName("Game Music")] public AudioClip gameplayMusic;
    [Range(0f, 1f), InspectorName("Game Music Volume")] public float gameplayMusicVolume = .5f;
    [Header("Victory music")]
    public AudioClip victoryMusic;
    [Range(0f, 1f)] public float victoryMusicVolume = .5f;
    [Header("Defeat music")]
    public AudioClip defeatMusic;
    [Range(0f, 1f)] public float defeatMusicVolume = .5f;

    [Header("Round lengths")]
    [SerializeField, Min(1f)] float roundTwoDuration = 60f;
    [SerializeField, Min(1f)] float roundThreeDuration = 60f;

    enum Page { Main, Play, Pause, Settings, Exit, Victory, Defeat, KitSelection, UpgradeSelection, GeneralControls, KitMechanics }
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
    float master, effects, musicVolume, sensitivity;
    float RoundDuration => round switch
    {
        2 => roundTwoDuration,
        3 => roundThreeDuration,
        _ => 60f
    };
    readonly List<Sniper> snipers = new();
    readonly List<Fighter> fighters = new();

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
        if (arenaBounds) arenaBounds.SetBossArenaOpen(false);
        yaw = Mathf.DeltaAngle(0, startRotation.eulerAngles.y);
        pitch = Mathf.DeltaAngle(0, startRotation.eulerAngles.x);
        transform.SetPositionAndRotation(startPosition, startRotation);
    }

    void ClearEnemies()
    {
        ClearSnipers();
        foreach (var f in fighters) Destroy(f.root.gameObject);
        fighters.Clear();
        ClearDeflectedShots();
    }

    void ClearSnipers()
    {
        foreach (var s in snipers) Destroy(s.root.gameObject);
        snipers.Clear();
    }

    void Begin()
    {
        ResetLightningPower();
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
        brawlerGuardBreakReadyAt = elapsed;
        if (arenaBounds) arenaBounds.SetBossArenaOpen(round == 5);
        flowParries = 0;
        flowUntil = 0;
        sniperPatternNumber = 0;
        staggeredSniperPattern = false;
        singleSniperPattern = false;
        sniperSinglesRemaining = Random.Range(1, 3);
        nextSniperPattern = elapsed;
        roundStart = elapsed;
        nextSniper = nextFighter = nextAim = nextSwing = elapsed;
        finalSniper = bossSpawned = false;
        jumpOffset = jumpVelocity = 0;
        Vector3 position = transform.position;
        position.y = startPosition.y;
        transform.position = position;
        noticeUntil = elapsed;
    }

    void Show(Page value)
    {
        page = value;
        bool play = page == Page.Play && !IsScreenshotMode;
        bool cameraControl = play || IsScreenshotMode;
        Cursor.lockState = cameraControl ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !cameraControl;
        UpdateLightningVisibility(play);
        if (!play && fxSource) fxSource.Stop();
        if (!play && shotSource) shotSource.Stop();
        if (!play && parrySource) parrySource.Stop();
        if (!play) blockingBullets = false;
        if (rainSource && page != Page.Settings && page != Page.Exit)
        {
            bool silent = page == Page.Main || page == Page.KitSelection || page == Page.GeneralControls || page == Page.KitMechanics ||
                page == Page.Victory || page == Page.Defeat;
            rainSource.mute = silent;
            if (silent) rainSource.Stop();
            else if (!rainSource.isPlaying) rainSource.Play();
        }
        UpdateMusic();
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
        ApplyVolume();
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
        if (keys != null && lightningTestKey != Key.None && keys[lightningTestKey].wasPressedThisFrame && lightningWeather)
            lightningWeather.StrikePlayer();
        if (keys != null && keys.f9Key.wasPressedThisFrame)
        {
            SetHealth(0);
            Show(Page.Defeat);
            return;
        }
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
        UpdateLightningAura();
        blockingBullets = SelectedKit == Kit.Brawler && mouse != null && mouse.rightButton.isPressed;
        if (mouse != null)
        {
            if (mouse.rightButton.wasPressedThisFrame && elapsed >= guardAt + ParryCooldown)
            {
                guardAt = elapsed;
                guardUntil = elapsed + .32f;
            }
            if ((HasLightningPower || SelectedKit != Kit.ParryGod) && mouse.leftButton.wasPressedThisFrame && elapsed >= attackAt + .44f)
            {
                attackAt = elapsed;
                Strike();
            }
        }
        AnimatePlayerSword();
        RunWave();
    }

    void AnimatePlayerSword()
    {
        float swing = Mathf.Sin(Mathf.PI * Mathf.Clamp01((elapsed-attackAt)/Mathf.Max(.05f,swordSwingDuration)));
        float guard = blockingBullets ? 1 : Mathf.Clamp01((guardUntil-elapsed)*12);
        blade.localPosition = bladeRestPosition + new Vector3(0,-swordSwingDrop*swing,swordSwingReach*swing);
        blade.localRotation = Quaternion.AngleAxis(swordSwingAngle*swing,Vector3.right) *
            bladeRestRotation * Quaternion.Euler(0,0,70*guard);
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