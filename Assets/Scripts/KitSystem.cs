using UnityEngine;
using UnityEngine.InputSystem;

public partial class LastStandGame
{
    public enum Kit { Brawler, Balanced, ParryGod }
    public enum Upgrade { None, Lifesteal, EliteSlayer, Leap, Flow, Ricochet, Multitasker }
    public enum DeflectionMode { AutoReturn, CrosshairAim }
    public Kit SelectedKit { get; private set; } = Kit.Balanced;
    public Upgrade SelectedUpgrade { get; private set; }
    public DeflectionMode ActiveDeflectionMode { get; private set; }

    [Header("Kit balance")]
    [SerializeField, Min(1)] int lifestealPerHit = 1;
    [SerializeField, Min(2)] int eliteSlayerBossDamage = 2;
    [SerializeField, Min(0f)] float brawlerGuardBreakCooldown = 3f;
    float brawlerGuardBreakReadyAt;
    [SerializeField, Range(1, 80)] float deflectionAimAssistDegrees = 45f;
    [SerializeField, Min(1)] float deflectionAimRange = 50f;
    [SerializeField, Min(.1f)] float ricochetRadius = 6f;
    [SerializeField, Min(.1f)] float parryGodRespawnDelay = 1.5f;
    [SerializeField] Key deflectionToggleKey = Key.R;
    [SerializeField, Min(.1f), Tooltip("Leap's maximum height above the street, in Unity units.")]
    float leapHeight = 5f;
    const float JumpGravity = 18f;
    float jumpOffset, jumpVelocity;
    bool blockingBullets;
    string KitName => SelectedKit == Kit.ParryGod ? "Parry God" : SelectedKit.ToString();

    bool HasLeap => SelectedKit == Kit.Balanced && SelectedUpgrade == Upgrade.Leap;
    bool HasFlow => SelectedKit == Kit.Balanced && SelectedUpgrade == Upgrade.Flow;
    public void SelectBrawler() => SelectKit(Kit.Brawler);
    public void SelectBalanced() => SelectKit(Kit.Balanced);
    public void SelectParryGod() => SelectKit(Kit.ParryGod);

    void SelectKit(Kit kit)
    {
        if (page != Page.KitSelection || IsScreenshotMode) return;
        SelectedKit = kit;
        Show(Page.GeneralControls);
    }

    public void ContinueHowToPlay()
    {
        if (page == Page.GeneralControls) Show(Page.KitMechanics);
        else if (page == Page.KitMechanics)
        {
            Show(Page.Play);
            NextRound();
        }
    }

    public void SelectFirstUpgrade() => SelectUpgrade(false);
    public void SelectSecondUpgrade() => SelectUpgrade(true);

    void SelectUpgrade(bool second)
    {
        if (page != Page.UpgradeSelection || IsScreenshotMode) return;
        SelectedUpgrade = SelectedKit switch
        {
            Kit.Brawler => second ? Upgrade.EliteSlayer : Upgrade.Lifesteal,
            Kit.Balanced => second ? Upgrade.Flow : Upgrade.Leap,
            _ => second ? Upgrade.Multitasker : Upgrade.Ricochet
        };
        Show(Page.Play);
        NextRound();
    }

    public void ToggleDeflectionMode()
    {
        if (!IsGameplayActive || SelectedKit != Kit.ParryGod) return;
        ActiveDeflectionMode = ActiveDeflectionMode == DeflectionMode.AutoReturn
            ? DeflectionMode.CrosshairAim : DeflectionMode.AutoReturn;
    }

    void UpdateJump(Keyboard keys, float dt)
    {
        if (HasLeap && keys != null && keys.spaceKey.wasPressedThisFrame && jumpOffset <= 0)
            jumpVelocity = Mathf.Sqrt(2f * JumpGravity * leapHeight);
        if (jumpVelocity == 0 && jumpOffset == 0) return;
        jumpOffset = Mathf.Max(0, jumpOffset + jumpVelocity * dt - .5f * JumpGravity * dt * dt);
        jumpVelocity -= JumpGravity * dt;
        if (jumpOffset == 0) jumpVelocity = 0;
        Vector3 position = transform.position;
        position.y = startPosition.y + jumpOffset;
        Vector3 actual = LimitMovement(position);
        if (actual.y < position.y - .01f && jumpVelocity > 0) jumpVelocity = 0;
        jumpOffset = Mathf.Max(0, actual.y - startPosition.y);
        transform.position = actual;
    }

    void SpawnWaveEnemies(float age)
    {
        bool brawler = SelectedKit == Kit.Brawler;
        bool parryGod = SelectedKit == Kit.ParryGod;
        bool ricochet = parryGod && SelectedUpgrade == Upgrade.Ricochet;
        bool meleeRound = brawler ? round <= 4 : round == 3 || round == 4;

        if (round == 5 && !bossSpawned)
        {
            SpawnFighter(true);
            bossSpawned = true;
        }
        if (meleeRound && age < RoundDuration && elapsed >= nextFighter)
        {
            int groupSize = ricochet ? 2 : 1;
            int cap = ricochet ? 2 : brawler ? (round % 2 == 1 ? 3 : 4) : (round == 3 ? 1 : 2);
            if (fighters.Count + groupSize <= cap)
            {
                for (int i = 0; i < groupSize; i++) SpawnFighter(false);
                nextFighter = elapsed + (brawler ? 2.5f : round == 3 ? 6f : 4f);
            }
        }
        if (brawler && round == 1) return;
        if (UsesSniperPatterns)
        {
            TickSniperPattern(age);
            return;
        }
        int sniperCap = brawler && round <= 2 ? round :
            (round == 1 ? 2 : 3) + (parryGod ? 2 : 0);
        if (!finalSniper && !FlowActive && elapsed >= nextSniper &&
            snipers.Count < Mathf.Min(sniperCap, windows.Count) && SpawnSniper())
        {
            finalSniper = age >= RoundDuration && ((!parryGod && round != 5) || fighters.Count == 0);
            GetSniperTiming(out _, out _, out float interval);
            nextSniper = elapsed + interval * (parryGod ? .7f : 1f);
        }
    }
}