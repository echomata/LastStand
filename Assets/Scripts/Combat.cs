using UnityEngine;

public partial class LastStandGame
{
    [Header("Sniper timing")]
    [SerializeField, Min(.01f), Tooltip("Time for the first round's ring to shrink to its minimum radius.")]
    float roundOneAimTime = 1.95f;
    [SerializeField, Min(.01f), InspectorName("Round One Second Half Aim Time"), Tooltip("Ring shrink time after the halfway point in round one. Also supplies the original baseline for rounds three onward.")]
    float roundTwoAimTime = 1.45f;
    [SerializeField, Min(.01f), Tooltip("Faster ring shrink time throughout round two.")]
    float fasterRoundTwoAimTime = 1.15f;
    [SerializeField, Min(0f), Tooltip("Seconds removed from the shrink time per round after round two.")]
    float aimReductionPerRound = .10f;
    [SerializeField, Min(.01f), Tooltip("Time from the shot sound and tracer launch to impact, when parry is checked.")]
    float bulletFlightTime = .18f;
    [SerializeField, Min(.1f), Tooltip("Brawler's minimum time between sniper spawns and aim starts. Also sets the rest between boss sniper patterns.")]
    float brawlerSniperInterval = 5f;

    [Header("Sniper patterns")]
    [SerializeField, Min(.01f), Tooltip("Extra time between staggered shots after the player's parry cooldown. Default spacing is 0.60 seconds.")]
    float staggerRecoveryMargin = .06f;
    [SerializeField, Min(0f), Tooltip("Breathing room after a complete line of shots.")]
    float patternRestSeconds = .8f;
    [SerializeField, Min(0f), InspectorName("Leap Boss Sniper Rest"), Tooltip("Quiet time after each boss sniper set when Balanced has the Leap upgrade. Flow uses normal sniper pacing.")]
    float balancedBossSniperRest = 10f;
    [SerializeField, Min(.1f), Tooltip("Delay before reinforcements after an aimed deflection leaves its sniper alive.")]
    float sniperReinforcementDelay = 3f;
    int sniperPatternNumber;
    int sniperSinglesRemaining;
    bool staggeredSniperPattern, singleSniperPattern;
    float nextSniperPattern;

    [Header("Boss Flow State")]
    [SerializeField, Min(1)] int sniperParriesForFlow = 5;
    [SerializeField, Min(.1f)] float flowDurationSeconds = 10f;
    int flowParries;
    float flowUntil;
    bool FlowActive => HasFlow && elapsed < flowUntil;

    bool UsesSniperPatterns => round == 5 ||
        (SelectedKit == Kit.Balanced && (round == 2 || round == 4)) ||
        (SelectedKit == Kit.ParryGod && round >= 2);

    void GetSniperTiming(out float aimTime, out float aimInterval, out float spawnInterval)
    {
        if (round == 1)
        {
            bool opening = elapsed - roundStart < RoundDuration * .5f;
            aimTime = opening ? roundOneAimTime : roundTwoAimTime;
            aimInterval = opening ? 2.25f : 1.52f;
            spawnInterval = opening ? 4.5f : 3.2f;
        }
        else if (round == 2)
        {
            aimTime = fasterRoundTwoAimTime;
            aimInterval = 1.24f;
            spawnInterval = 2.6f;
        }
        else
        {
            aimTime = roundTwoAimTime - (round - 2) * aimReductionPerRound;
            aimInterval = 1.8f - round * .14f;
            spawnInterval = 3.2f;
        }
        aimTime = Mathf.Max(.01f, aimTime);
        if (SelectedKit == Kit.Brawler)
        {
            aimInterval = Mathf.Max(aimInterval, brawlerSniperInterval);
            spawnInterval = Mathf.Max(spawnInterval, brawlerSniperInterval);
        }
    }

    enum ShotState { Waiting, Aiming, Flying, Returning }
    sealed class Sniper
    {
        public Transform root, tracer;
        public LineRenderer circle;
        public ShotState state;
        public float ready, start, duration;
        public Vector3 from, to;
    }

    sealed class Fighter
    {
        public Transform root, arm, visor;
        public Quaternion armRestRotation;
        public int hp, maxHp;
        public bool boss, winding;
        public bool sweeping;
        public int attackNumber;
        public float impact, windup, next, exposed, sweptUntil;
    }

    bool SpawnSniper(int slot = -1)
    {
        if (windows.Count == 0) return false;
        if (slot < 0)
        {
            slot = Random.Range(0,windows.Count);
            for (int i=0;i<windows.Count;i++)
            {
                if (!snipers.Exists(other=>other.root.position == windows[slot].transform.position)) break;
                slot = (slot+1)%windows.Count;
            }
        }
        if (snipers.Exists(other => other.root.position == windows[slot].transform.position)) return false;
        var view = Instantiate(sniperModel, windows[slot].transform.position, Quaternion.identity, combat);
        var s = new Sniper { root = view.transform, tracer = view.tracer, circle = view.circle, ready = elapsed + .45f };
        snipers.Add(s);
        return true;
    }

    void BeginSniperAim(Sniper sniper, float duration)
    {
        sniper.state = ShotState.Aiming;
        sniper.start = elapsed;
        sniper.duration = Mathf.Max(.01f, duration);
        sniper.circle.sharedMaterial = sniperModel.circle.sharedMaterial;
        sniper.circle.enabled = true;
    }

    void SpawnSniperLine(int maximumCount, bool reverse)
    {
        if (windows.Count == 0) return;
        float floor = windows[Random.Range(0, windows.Count)].transform.position.y;
        var row = windows.FindAll(w => Mathf.Abs(w.transform.position.y - floor) < .25f);
        row.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
        int count = Mathf.Min(maximumCount, row.Count);
        int first = Random.Range(0, row.Count - count + 1);
        for (int i = 0; i < count; i++)
        {
            int column = reverse ? first + count - 1 - i : first + i;
            SpawnSniper(windows.IndexOf(row[column]));
        }
    }

    void FillSniperFormation(int cap)
    {
        if (snipers.Count == 0) { SpawnSniperLine(cap, false); return; }
        float floor = snipers[0].root.position.y;
        for (int i = 0; i < windows.Count && snipers.Count < cap; i++)
            if (Mathf.Abs(windows[i].transform.position.y - floor) < .25f) SpawnSniper(i);
    }

    void TickSniperPattern(float age)
    {
        bool brawler = SelectedKit == Kit.Brawler;
        bool parryGod = SelectedKit == Kit.ParryGod;
        bool needsBullets = parryGod && fighters.Count > 0;
        if (round != 5 && age >= RoundDuration && !needsBullets) finalSniper = true;
        if (FlowActive || elapsed < nextSniperPattern ||
            snipers.Exists(s => s.state != ShotState.Waiting)) return;

        // Surviving snipers keep their windows. Only refill vacant positions after the delay.
        if (!finalSniper && elapsed >= nextSniper)
        {
            FillSniperFormation(parryGod ? 5 : 3);
            nextSniper = elapsed + sniperReinforcementDelay;
        }
        if (snipers.Count == 0) return;
        snipers.Sort((a, b) => a.root.position.x.CompareTo(b.root.position.x));
        singleSniperPattern = sniperSinglesRemaining > 0;
        if (singleSniperPattern)
        {
            sniperSinglesRemaining--;
            staggeredSniperPattern = false;
        }
        else
        {
            staggeredSniperPattern = sniperPatternNumber % 2 == 1;
            sniperPatternNumber++;
            sniperSinglesRemaining = Random.Range(1, 3);
        }
        GetSniperTiming(out float aimTime, out _, out _);
        float spacing = staggeredSniperPattern ? ParryCooldown + Mathf.Max(.01f, staggerRecoveryMargin) : 0f;
        int shotCount = singleSniperPattern ? Mathf.Min(parryGod ? 2 : 1, snipers.Count) : snipers.Count;
        int first = singleSniperPattern ? Random.Range(0, snipers.Count) : 0;
        for (int i = 0; i < shotCount; i++)
        {
            int index = singleSniperPattern ? (first + i) % snipers.Count :
                sniperPatternNumber % 4 == 0 ? shotCount - 1 - i : i;
            BeginSniperAim(snipers[index], aimTime + i * spacing);
        }
        float rest = brawler ? Mathf.Max(patternRestSeconds, brawlerSniperInterval) : patternRestSeconds;
        if (round == 5 && HasLeap)
            rest = Mathf.Max(rest, balancedBossSniperRest);
        nextSniperPattern = elapsed + aimTime +
            (shotCount - 1) * spacing + bulletFlightTime + .2f + rest;
    }

    void TickSnipers()
    {
        Sniper candidate = null;
        foreach (var s in snipers)
            if (s.state == ShotState.Waiting && s.ready <= elapsed && (candidate == null || s.ready < candidate.ready))
                candidate = s;
        if (!UsesSniperPatterns && candidate != null && !FlowActive && elapsed >= nextAim)
        {
            GetSniperTiming(out float aimTime, out float aimInterval, out _);
            BeginSniperAim(candidate, aimTime);
            nextAim = elapsed + aimInterval;
        }
        for (int i=snipers.Count-1;i>=0;i--)
        {
            Sniper s = snipers[i];
            if (FlowActive && s.state != ShotState.Returning)
            {
                CancelSniperAttack(s);
                continue;
            }
            float t = Mathf.Clamp01((elapsed-s.start)/Mathf.Max(.01f,s.duration));
            if (s.state == ShotState.Aiming)
            {
                float radius = Mathf.Lerp(1.45f,.12f,t);
                for (int j=0;j<48;j++)
                {
                    float a = j*Mathf.PI/24;
                    s.circle.SetPosition(j,new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,-.1f));
                }
                if (t < 1f) continue;
                s.circle.sharedMaterial = amber;
                s.tracer.gameObject.SetActive(true);
                s.tracer.GetComponent<Renderer>().sharedMaterial = amber;
                Launch(s,ShotState.Flying,s.root.position,transform.position,bulletFlightTime);
                PlayShotSound();
            }
            else if (s.state == ShotState.Flying || s.state == ShotState.Returning)
            {
                s.tracer.position = Vector3.Lerp(s.from,s.to,t);
                if (t<1) continue;
                s.circle.enabled = false;
                if (s.state == ShotState.Returning)
                {
                    Destroy(s.root.gameObject);
                    snipers.RemoveAt(i);
                    if (SelectedKit == Kit.ParryGod && round == 5 && fighters.Count > 0)
                        nextSniper = Mathf.Max(nextSniper, elapsed + parryGodRespawnDelay);
                }
                else ResolveIncomingShot(s);
            }
        }
    }

    void EnterFlow()
    {
        if (!HasFlow || round != 5) return;
        flowParries = 0;
        flowUntil = elapsed + flowDurationSeconds;
        foreach (var sniper in snipers) CancelSniperAttack(sniper);
        Signal("FLOW STATE   /   DOUBLE DAMAGE", 1.5f);
    }

    void CancelSniperAttack(Sniper sniper)
    {
        if (sniper.state != ShotState.Aiming && sniper.state != ShotState.Flying) return;
        sniper.circle.enabled = false;
        ResetSniperShot(sniper);
    }

    void Launch(Sniper s,ShotState state,Vector3 from,Vector3 to,float duration)
    {
        s.state = state;
        s.from = from;
        s.to = to;
        s.start = elapsed;
        s.duration = duration;
        s.tracer.SetPositionAndRotation(from,Quaternion.LookRotation(to-from));
    }

    void SpawnFighter(bool boss)
    {
        var f = new Fighter { boss = boss, hp = boss ? 14 : 1 };
        f.maxHp = f.hp;
        Transform entry = meleeSpawns.GetChild(sequence++ % meleeSpawns.childCount);
        var view = Instantiate(boss ? bossModel : duelistModel, entry.position, entry.rotation, combat);
        f.root = view.transform;
        f.arm = view.swordArm;
        f.armRestRotation = f.arm.localRotation;
        f.visor = view.visor.transform;
        fighters.Add(f);
    }

    void TickFighters()
    {
        foreach (var f in fighters)
        {
            Vector3 target = transform.position;
            target.y = 0;
            Vector3 delta = target-f.root.position;
            float distance = delta.magnitude;
            Vector3 approach = arenaBounds ? arenaBounds.EnemyApproachPoint(f.root.position, target) : target;
            Vector3 movement = approach - f.root.position;
            if (movement.sqrMagnitude > .0001f) f.root.rotation = Quaternion.LookRotation(movement);
            bool open = f.exposed>elapsed;
            Material cue = open ? neon : f.winding ? amber : red;
            f.visor.GetComponent<Renderer>().sharedMaterial = cue;
            float lift = f.winding ? Mathf.Clamp01(1 - (f.impact-elapsed)/f.windup) : 0;
            float sweep = Mathf.Clamp01((f.sweptUntil-elapsed)/.25f);
            bool activeSweep = f.sweeping && (f.winding || sweep > 0);
            Quaternion motion = Quaternion.Euler(open ? 68 : 18-78*lift+55*sweep,0,
                open ? -66 : (activeSweep ? -70 : -24)+78*lift-52*sweep);
            f.arm.localRotation = f.armRestRotation * Quaternion.Inverse(Quaternion.Euler(18,0,-24)) * motion;
            if (open) continue;
            float reach = f.boss ? 2.75f : 1.95f;
            if (!f.winding && distance>reach)
                f.root.position = Vector3.MoveTowards(f.root.position,approach,Time.deltaTime*(f.boss?2.5f:2.95f));
            else if (!f.winding && elapsed >= f.next && elapsed >= nextSwing)
            {
                f.winding = true;
                f.windup = f.boss && f.hp<=7 ? .53f : .85f;
                f.sweeping = f.attackNumber++ % 2 == 1;
                f.impact = elapsed + f.windup;
                nextSwing = f.impact+.56f;
            }
            if (!f.winding || elapsed<f.impact) continue;
            f.winding = false;
            f.sweptUntil = elapsed+.25f;
            f.next = elapsed + 1.15f;
            if (distance>reach+.65f) continue;
            float attackHeight = f.sweeping ? .6f : f.boss ? 2.4f : 1.6f;
            if (jumpOffset > attackHeight) continue;
            if (elapsed<=guardUntil && Vector3.Dot(transform.forward,-delta.normalized)>.12f)
            {
                BreakGuard(f);
            }
            else { PlaySwordSound(); Hurt(); }
        }
    }

    void Strike()
    {
        if (HasLightningPower) { LightningAttack(); return; }
        if (SelectedKit == Kit.ParryGod) return;
        PlaySwordSound();
        if (SelectedKit == Kit.Brawler)
        {
            bool canBreak = elapsed >= brawlerGuardBreakReadyAt;
            bool brokeGuard = false;
            bool blocked = false;
            for (int i = fighters.Count - 1; i >= 0; i--)
            {
                var enemy = fighters[i];
                if (!InSwordReach(enemy)) continue;
                if (enemy.exposed > elapsed) LandSwordHit(enemy);
                else if (canBreak)
                {
                    BreakGuard(enemy);
                    brokeGuard = true;
                }
                else blocked = true;
                if (page != Page.Play) return;
            }
            if (brokeGuard) brawlerGuardBreakReadyAt = elapsed + brawlerGuardBreakCooldown;
            else if (blocked) { PlayParrySound(); Signal("PARRY TO BREAK GUARD",.8f); }
            return;
        }
        Fighter target = null;
        float closest = float.MaxValue;
        foreach (var f in fighters)
        {
            Vector3 delta = f.root.position + Vector3.up*(f.boss?1.8f:1.3f)-transform.position;
            if (delta.magnitude<3.6f && delta.magnitude<closest && Vector3.Dot(delta.normalized,transform.forward)>.57f)
            { target = f; closest = delta.magnitude; }
        }
        if (target == null) return;
        if (target.exposed <= elapsed) { PlayParrySound(); Signal("PARRY TO BREAK GUARD",.8f); return; }
        LandSwordHit(target);
    }

    bool InSwordReach(Fighter fighter)
    {
        Vector3 delta = FighterCenter(fighter) - transform.position;
        return delta.magnitude < 3.6f && Vector3.Dot(delta.normalized, transform.forward) > .57f;
    }

    void BreakGuard(Fighter fighter)
    {
        fighter.exposed = elapsed + 1.4f;
        fighter.winding = false;
        fighter.sweptUntil = elapsed;
        fighter.next = fighter.exposed;
        PlayParrySound();
        Signal("GUARD BROKEN, STRIKE NOW",1.4f);
    }

    Vector3 FighterCenter(Fighter fighter) => fighter.root.position + Vector3.up * (fighter.boss ? 1.8f : 1.3f);

    void LandSwordHit(Fighter target)
    {
        int damage = target.boss && FlowActive ? 2 : 1;
        if (target.boss && SelectedKit == Kit.Brawler && SelectedUpgrade == Upgrade.EliteSlayer)
            damage = eliteSlayerBossDamage;
        DamageFighter(target, damage);
        if (SelectedKit == Kit.Brawler && SelectedUpgrade == Upgrade.Lifesteal)
            SetHealth(health + lifestealPerHit);
    }

    void DamageFighter(Fighter target, int damage)
    {
        if (!fighters.Contains(target)) return;
        target.exposed = 0;
        target.next = elapsed + .55f;
        target.hp = Mathf.Max(0, target.hp - damage);
        if (target.hp == 0) Signal("ENEMY DOWN",.65f);
        if (target.hp > 0)
        {
            if (notice == "GUARD BROKEN, STRIKE NOW") noticeUntil = elapsed;
            return;
        }
        if (target.boss)
        {
            ClearEnemies();
            FinishRound();
            return;
        }
        Destroy(target.root.gameObject);
        fighters.Remove(target);
    }
}

