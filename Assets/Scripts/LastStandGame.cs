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
    [SerializeField, Min(1f)] float roundTwoDuration = 90f;
    [SerializeField, Min(1f)] float roundThreeDuration = 90f;

    enum Page { Main, Play, Pause, Settings, Exit, Victory, Defeat }
    Page page, settingsReturn, exitReturn;
    Camera eye;
    bool godMode;
    const int MaxHealth = 10;
    public int CurrentHealth => health;
    public int MaximumHealth => MaxHealth;
    public bool IsGameplayActive => page == Page.Play;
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
    }

    void Begin()
    {
        ClearEnemies();
        godMode = false;
        elapsed = 0;
        round = deflections = sequence = 0;
        SetHealth(MaxHealth);
        guardUntil = attackAt = guardAt = lastDamage = -10;
        ResetPose();
        Show(Page.Play);
        NextRound();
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
        Signal(titles[round-1].ToUpperInvariant(), 2.5f);
    }

    void Show(Page value)
    {
        page = value;
        bool play = page == Page.Play;
        Cursor.lockState = play ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !play;
        blade.gameObject.SetActive(play);
        if (!play && fxSource) fxSource.Stop();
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
        if (!focused && page == Page.Play) Show(Page.Pause);
    }

    void Update()
    {
        var keys = Keyboard.current;
        var mouse = Mouse.current;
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
        if (mouse != null)
        {
            Vector2 delta = mouse.delta.ReadValue() * sensitivity * .09f;
            yaw = Mathf.Repeat(yaw + delta.x, 360f);
            pitch = Mathf.Clamp(pitch - delta.y, -90f, 90f);
            transform.rotation = Quaternion.Euler(pitch,yaw,0);
            if (mouse.rightButton.wasPressedThisFrame && elapsed >= guardAt + ParryCooldown)
            {
                guardAt = elapsed;
                guardUntil = elapsed + .32f;
            }
            if (mouse.leftButton.wasPressedThisFrame && elapsed >= attackAt + .44f)
            {
                attackAt = elapsed;
                Strike();
            }
        }
        if (keys != null)
        {
            Vector3 input = new Vector3((keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0),0,
                (keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0));
            Vector3 pos = transform.position + Quaternion.Euler(0,yaw,0) * input.normalized * (dt * 4.6f);
            transform.position = LimitMovement(pos);
        }
        float swing = Mathf.Sin(Mathf.PI * Mathf.Clamp01((elapsed-attackAt)/.36f));
        float guard = Mathf.Clamp01((guardUntil-elapsed)*12);
        blade.localRotation = bladeRestRotation * Quaternion.Euler(18*swing,0,70*guard+86*swing);
        RunWave();
    }

    void RunWave()
    {
        if (page != Page.Play) return;
        float age = elapsed - roundStart;
        int cap = round == 1 ? 2 : 3;
        if (round == 2) TickRoundTwoPattern(age);
        else if (!finalSniper && !FlowActive && elapsed >= nextSniper && snipers.Count < Mathf.Min(cap, windows.Count))
        {
            SpawnSniper();
            finalSniper = age >= RoundDuration && (round != 5 || fighters.Count == 0);
            GetSniperTiming(out _, out _, out float spawnInterval);
            nextSniper = elapsed + spawnInterval;
        }
        if (round == 5 && !bossSpawned)
        {
            SpawnFighter(true);
            bossSpawned = true;
        }
        if ((round == 3 || round == 4) && age < RoundDuration && elapsed >= nextFighter &&
            fighters.Count < (round == 3 ? 1 : 2))
        {
            SpawnFighter(false);
            nextFighter = elapsed + (round == 3 ? 6 : 4);
        }
        TickSnipers();
        if (page != Page.Play) return;
        TickFighters();
        if (page != Page.Play || !finalSniper || snipers.Count + fighters.Count != 0) return;
        FinishRound();
    }

    void FinishRound()
    {
        SetHealth(MaxHealth);
        if (round == 5) Show(Page.Victory);
        else NextRound();
    }

    void SetHealth(int value)
    {
        health = Mathf.Clamp(value, 0, MaxHealth);
        OnHealthChanged?.Invoke(health, MaxHealth);
    }

    void Hurt()
    {
        if (page != Page.Play || godMode || elapsed-lastDamage < .45f) return;
        lastDamage = elapsed;
        SetHealth(health - 1);
        if (health == 0) Show(Page.Defeat);
    }
}