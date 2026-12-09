using System.Collections.Generic;
using UnityEngine;

public partial class LastStandGame
{
    sealed class DeflectedShot
    {
        public Transform tracer;
        public Fighter target;
        public Vector3 from, to;
        public float start;
        public int bounces;
        public readonly List<Fighter> visited = new();
    }

    readonly List<DeflectedShot> deflectedShots = new();
    const float DeflectedFlightTime = .2f;

    void ClearDeflectedShots()
    {
        foreach (var shot in deflectedShots) if (shot.tracer) Destroy(shot.tracer.gameObject);
        deflectedShots.Clear();
    }

    void ResetSniperShot(Sniper sniper)
    {
        sniper.tracer.gameObject.SetActive(false);
        sniper.state = ShotState.Waiting;
        sniper.ready = elapsed + 1.25f;
    }

    void ResolveIncomingShot(Sniper sniper)
    {
        bool atPlayer = Vector3.Distance(transform.position, sniper.to) < 1.15f;
        bool facing = Vector3.Dot(transform.forward, (sniper.root.position - transform.position).normalized) > .15f;
        bool brawler = SelectedKit == Kit.Brawler;
        bool defending = brawler ? blockingBullets : elapsed <= guardUntil;
        if (!atPlayer || !facing || !defending)
        {
            if (atPlayer) Hurt();
            ResetSniperShot(sniper);
            return;
        }
        PlayParrySound();
        if (brawler)
        {
            ResetSniperShot(sniper);
            Signal("BLOCKED", .65f);
            return;
        }

        deflections++;
        bool aimed = SelectedKit == Kit.ParryGod &&
            (ActiveDeflectionMode == DeflectionMode.CrosshairAim || SelectedUpgrade == Upgrade.Multitasker);
        if (aimed) FireCrosshairShot(sniper);
        bool autoReturn = SelectedKit != Kit.ParryGod ||
            ActiveDeflectionMode == DeflectionMode.AutoReturn || SelectedUpgrade == Upgrade.Multitasker;
        if (autoReturn)
        {
            Launch(sniper, ShotState.Returning, transform.position + transform.forward * .4f,
                sniper.root.position, DeflectedFlightTime);
            sniper.tracer.GetComponent<Renderer>().sharedMaterial = neon;
        }
        else
        {
            ResetSniperShot(sniper);
            nextSniper = Mathf.Max(nextSniper, elapsed + sniperReinforcementDelay);
        }
        Signal(aimed ? "DEFLECTED" : "RETURNED", .65f);
        if (HasFlow && round == 5 && fighters.Count > 0 && !FlowActive)
        {
            flowParries++;
            if (flowParries >= sniperParriesForFlow) EnterFlow();
        }
    }

    Fighter CrosshairTarget()
    {
        Fighter best = null;
        float bestAlignment = Mathf.Cos(deflectionAimAssistDegrees * Mathf.Deg2Rad);
        foreach (var fighter in fighters)
        {
            Vector3 direction = FighterCenter(fighter) - transform.position;
            if (direction.magnitude > deflectionAimRange) continue;
            float alignment = Vector3.Dot(transform.forward, direction.normalized);
            if (alignment <= bestAlignment) continue;
            best = fighter;
            bestAlignment = alignment;
        }
        return best;
    }

    void FireCrosshairShot(Sniper sniper)
    {
        Fighter target = CrosshairTarget();
        Vector3 destination = target != null ? FighterCenter(target) :
            transform.position + transform.forward * deflectionAimRange;
        var shot = new DeflectedShot
        {
            tracer = Instantiate(sniper.tracer, combat),
            target = target,
            bounces = SelectedUpgrade == Upgrade.Ricochet ? 2 : 0
        };
        shot.tracer.GetComponent<Renderer>().sharedMaterial = neon;
        shot.tracer.gameObject.SetActive(true);
        LaunchDeflectedShot(shot, transform.position + transform.forward * .4f, destination);
        deflectedShots.Add(shot);
    }

    void LaunchDeflectedShot(DeflectedShot shot, Vector3 from, Vector3 to)
    {
        shot.from = from;
        shot.to = to;
        shot.start = elapsed;
        shot.tracer.position = from;
        if ((to - from).sqrMagnitude > .0001f)
            shot.tracer.rotation = Quaternion.LookRotation(to - from);
    }

    Fighter RicochetTarget(DeflectedShot shot)
    {
        Fighter best = null;
        float nearest = ricochetRadius;
        foreach (var fighter in fighters)
        {
            if (fighter.boss || shot.visited.Contains(fighter)) continue;
            float distance = Vector3.Distance(shot.to, FighterCenter(fighter));
            if (distance >= nearest) continue;
            best = fighter;
            nearest = distance;
        }
        return best;
    }

    void TickDeflectedShots()
    {
        for (int i = deflectedShots.Count - 1; i >= 0; i--)
        {
            var shot = deflectedShots[i];
            float t = Mathf.Clamp01((elapsed - shot.start) / DeflectedFlightTime);
            if (shot.target != null && fighters.Contains(shot.target)) shot.to = FighterCenter(shot.target);
            shot.tracer.position = Vector3.Lerp(shot.from, shot.to, t);
            if (t < 1) continue;
            if (shot.target != null && fighters.Contains(shot.target))
            {
                shot.visited.Add(shot.target);
                DamageFighter(shot.target, 1);
                if (page != Page.Play) return;
                if (shot.bounces > 0)
                {
                    Fighter next = RicochetTarget(shot);
                    if (next != null)
                    {
                        shot.bounces--;
                        shot.target = next;
                        LaunchDeflectedShot(shot, shot.to, FighterCenter(next));
                        continue;
                    }
                }
            }
            Destroy(shot.tracer.gameObject);
            deflectedShots.RemoveAt(i);
        }
    }
}