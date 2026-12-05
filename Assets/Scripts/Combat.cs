using UnityEngine;

public partial class LastStandGame
{
    [Header("Sniper timing (seconds)")]
    [SerializeField, Min(.01f), Tooltip("Time for the first round's ring to shrink to its minimum radius.")]
    float roundOneAimTime = 1.95f;
    [SerializeField, Min(.01f), Tooltip("Ring shrink time in round two.")]
    float roundTwoAimTime = 1.45f;
    [SerializeField, Min(0f), Tooltip("Seconds removed from the shrink time per round after round two.")]
    float aimReductionPerRound = .10f;
    [SerializeField, Min(.01f), Tooltip("Time from the shot sound and tracer launch to impact, when parry is checked.")]
    float bulletFlightTime = .18f;

    [Header("Boss Flow State")]
    [SerializeField, Min(1)] int sniperParriesForFlow = 5;
    [SerializeField, Min(.1f)] float flowDurationSeconds = 10f;
    int flowParries;
    float flowUntil;
    bool FlowActive => elapsed < flowUntil;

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
        public int hp, maxHp;
        public bool boss, winding;
        public float impact, windup, next, exposed, sweptUntil;
    }

    void SpawnSniper()
    {
        int slot = Random.Range(0,windows.Count);
        for (int i=0;i<windows.Count;i++)
        {
            if (!snipers.Exists(other=>other.root.position == windows[slot].transform.position)) break;
            slot = (slot+1)%windows.Count;
        }
        var view = Instantiate(sniperModel, windows[slot].transform.position, Quaternion.identity, combat);
        var s = new Sniper { root = view.transform, tracer = view.tracer, circle = view.circle, ready = elapsed + .45f };
        snipers.Add(s);
    }

    void TickSnipers()
    {
        Sniper candidate = null;
        foreach (var s in snipers)
            if (s.state == ShotState.Waiting && s.ready <= elapsed && (candidate == null || s.ready < candidate.ready))
                candidate = s;
        if (candidate != null && !FlowActive && elapsed >= nextAim)
        {
            candidate.state = ShotState.Aiming;
            candidate.start = elapsed;
            candidate.duration = Mathf.Max(.01f, round == 1 ? roundOneAimTime :
                roundTwoAimTime - (round - 2) * aimReductionPerRound);
            candidate.circle.sharedMaterial = sniperModel.circle.sharedMaterial;
            candidate.circle.enabled = true;
            nextAim = elapsed + (round == 1 ? 2.25f : 1.8f-round*.14f);
        }
        for (int i=snipers.Count-1;i>=0;i--)
        {
            Sniper s = snipers[i];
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
                PlayFx(sniperShot);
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
                }
                else if (Vector3.Distance(transform.position,s.to) < 1.15f && elapsed <= guardUntil &&
                    Vector3.Dot(transform.forward,(s.root.position-transform.position).normalized) > .15f)
                {
                    Launch(s,ShotState.Returning,transform.position+transform.forward*.4f,s.root.position,.20f);
                    s.tracer.GetComponent<Renderer>().sharedMaterial = neon;
                    deflections++;
                    PlayFx(parryClash);
                    Signal("RETURNED",.65f);
                    if (round == 5 && fighters.Count > 0 && !FlowActive)
                    {
                        flowParries++;
                        if (flowParries >= sniperParriesForFlow) EnterFlow();
                    }
                }
                else
                {
                    if (Vector3.Distance(transform.position,s.to)<1.15f) Hurt(8);
                    s.tracer.gameObject.SetActive(false);
                    s.state = ShotState.Waiting;
                    s.ready = elapsed+1.25f;
                }
            }
        }
    }

    void EnterFlow()
    {
        flowParries = 0;
        flowUntil = elapsed + flowDurationSeconds;
        foreach (var sniper in snipers)
        {
            if (sniper.state != ShotState.Aiming) continue;
            sniper.circle.enabled = false;
            sniper.state = ShotState.Waiting;
        }
        Signal("FLOW STATE   /   DOUBLE DAMAGE", 1.5f);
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
            if (distance>.01f) f.root.rotation = Quaternion.LookRotation(delta);
            bool open = f.exposed>elapsed;
            Material cue = open ? neon : f.winding ? amber : red;
            f.visor.GetComponent<Renderer>().sharedMaterial = cue;
            float lift = f.winding ? Mathf.Clamp01(1 - (f.impact-elapsed)/f.windup) : 0;
            float sweep = Mathf.Clamp01((f.sweptUntil-elapsed)/.25f);
            f.arm.localRotation = Quaternion.Euler(open ? 68 : 18-78*lift+55*sweep,0,
                open ? -66 : -24+78*lift-52*sweep);
            if (open) continue;
            float reach = f.boss ? 2.75f : 1.95f;
            if (!f.winding && distance>reach)
                f.root.position = Vector3.MoveTowards(f.root.position,target,Time.deltaTime*(f.boss?2.5f:2.95f));
            else if (!f.winding && elapsed >= f.next && elapsed >= nextSwing)
            {
                f.winding = true;
                f.windup = f.boss && f.hp<=7 ? .53f : .85f;
                f.impact = elapsed + f.windup;
                nextSwing = f.impact+.56f;
            }
            if (!f.winding || elapsed<f.impact) continue;
            f.winding = false;
            f.sweptUntil = elapsed+.25f;
            f.next = elapsed + 1.15f;
            if (distance>reach+.65f) continue;
            if (elapsed<=guardUntil && Vector3.Dot(transform.forward,-delta.normalized)>.12f)
            {
                f.exposed = elapsed + 1.4f;
                PlayFx(parryClash);
                Signal("GUARD BROKEN   /   STRIKE",1);
            }
            else { PlayFx(swordStrike); Hurt(f.boss?16:10); }
        }
    }

    void Strike()
    {
        PlayFx(swordStrike);
        Fighter target = null;
        float closest = float.MaxValue;
        foreach (var f in fighters)
        {
            Vector3 delta = f.root.position + Vector3.up*(f.boss?1.8f:1.3f)-transform.position;
            if (delta.magnitude<3.6f && delta.magnitude<closest && Vector3.Dot(delta.normalized,transform.forward)>.57f)
            { target = f; closest = delta.magnitude; }
        }
        if (target == null) return;
        if (target.exposed <= elapsed) { PlayFx(parryClash); Signal("PARRY TO BREAK GUARD",.8f); return; }
        target.exposed = 0;
        target.next = elapsed+.55f;
        int damage = target.boss && FlowActive ? 2 : 1;
        target.hp = Mathf.Max(0, target.hp - damage);
        Signal(target.hp == 0 ? "ENEMY DOWN" : "DIRECT HIT",.65f);
        if (target.hp > 0) return;
        Destroy(target.root.gameObject);
        fighters.Remove(target);
    }
}

