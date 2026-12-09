using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public sealed class ArenaBounds : MonoBehaviour
{
    [SerializeField] Transform leftBarrier, rightBarrier, frontBarrier;
    [SerializeField, Min(0f)] float playerRadius = .32f;
    [SerializeField] float backLimit = -2.2f;
    [SerializeField, Min(.1f)] float frontOriginalWidth = 20f;
    [Header("Boss Arena")]
    [SerializeField] Renderer bossSidewalk;
    [SerializeField] Transform[] bossBarrierSections;
    [SerializeField] GameObject bossRubble;
    [SerializeField] bool previewBossArena;
    bool bossArenaOpen;
    public bool BossArenaOpen => Application.isPlaying ? bossArenaOpen : previewBossArena;
    readonly List<Collider> colliders = new();
    readonly RaycastHit[] movementHits = new RaycastHit[32];

    public Vector3 MovePosition(Vector3 from, Vector3 desired)
    {
        Vector3 position = from;
        Vector3 remaining = ClampPosition(desired) - from;
        const float skin = .02f;
        for (int slide = 0; slide < 4 && remaining.sqrMagnitude > .000001f; slide++)
        {
            float distance = remaining.magnitude;
            Vector3 direction = remaining / distance;
            int count = Physics.CapsuleCastNonAlloc(position - Vector3.up * 1.05f,
                position - Vector3.up * .05f, playerRadius, direction, movementHits,
                distance + skin, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            Vector3 normal = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                var hit = movementHits[i];
                if (Vector3.Dot(direction, hit.normal) >= -.0001f || hit.distance >= nearest) continue;
                nearest = hit.distance;
                normal = hit.normal;
            }
            if (float.IsPositiveInfinity(nearest)) { position += remaining; break; }
            float travel = Mathf.Clamp(nearest - skin, 0, distance);
            position += direction * travel;
            remaining = Vector3.ProjectOnPlane(remaining - direction * travel, normal);
        }
        return ClampPosition(position);
    }

    Bounds BarrierBounds(Transform barrier)
    {
        barrier.GetComponentsInChildren(false, colliders);
        var bounds = new Bounds(barrier.position, Vector3.zero);
        bool first = true;
        foreach (var collider in colliders)
        {
            if (!collider.enabled || collider.isTrigger) continue;
            if (first) { bounds = collider.bounds; first = false; }
            else bounds.Encapsulate(collider.bounds);
        }
        return bounds;
    }

    void Update()
    {
        ApplyBossOpening();
        if (!leftBarrier || !rightBarrier || !frontBarrier) return;
        Bounds left = BarrierBounds(leftBarrier), right = BarrierBounds(rightBarrier);
        Vector3 position = frontBarrier.position;
        position.x = (left.center.x + right.center.x) * .5f;
        if (frontBarrier.position != position) frontBarrier.position = position;
        Vector3 scale = frontBarrier.localScale;
        scale.x = Mathf.Max(.1f, right.center.x - left.center.x) / frontOriginalWidth;
        if (frontBarrier.localScale != scale) frontBarrier.localScale = scale;
    }

    public void SetBossArenaOpen(bool open)
    {
        bossArenaOpen = open;
        ApplyBossOpening();
    }

    void ApplyBossOpening()
    {
        bool open = BossArenaOpen;
        if (bossBarrierSections != null)
            foreach (var section in bossBarrierSections)
                if (section && section.gameObject.activeSelf == open) section.gameObject.SetActive(!open);
        if (bossRubble && bossRubble.activeSelf != open) bossRubble.SetActive(open);
    }

    Vector3 ClampStreet(Vector3 position)
    {
        if (!leftBarrier || !rightBarrier || !frontBarrier) return position;
        Bounds left = BarrierBounds(leftBarrier), right = BarrierBounds(rightBarrier);
        Bounds front = BarrierBounds(frontBarrier);
        float minX = left.max.x + playerRadius, maxX = right.min.x - playerRadius;
        float maxZ = front.min.z - playerRadius;
        position.x = Mathf.Clamp(position.x, Mathf.Min(minX,maxX), Mathf.Max(minX,maxX));
        position.z = Mathf.Clamp(position.z, Mathf.Min(backLimit,maxZ), Mathf.Max(backLimit,maxZ));
        return position;
    }

    public Vector3 ClampPosition(Vector3 position)
    {
        Vector3 streetPosition = ClampStreet(position);
        if (!BossArenaOpen || !bossSidewalk) return streetPosition;
        Bounds sidewalk = bossSidewalk.bounds;
        Vector3 sidewalkPosition = position;
        sidewalkPosition.x = Mathf.Clamp(position.x, sidewalk.min.x + playerRadius, sidewalk.max.x - playerRadius);
        sidewalkPosition.z = Mathf.Clamp(position.z, sidewalk.min.z + playerRadius, sidewalk.max.z - playerRadius);
        return (sidewalkPosition - position).sqrMagnitude < (streetPosition - position).sqrMagnitude
            ? sidewalkPosition : streetPosition;
    }

    public Vector3 EnemyApproachPoint(Vector3 position, Vector3 target)
    {
        if (!frontBarrier) return target;
        Bounds front = BarrierBounds(frontBarrier);
        float inside = front.min.z - .8f;
        if (position.z > inside && target.z <= front.max.z)
            return new Vector3(frontBarrier.position.x, position.y, inside - .2f);
        if (BossArenaOpen && bossSidewalk)
        {
            Vector3 fromStreet = ClampStreet(position), targetStreet = ClampStreet(target);
            bool outside = Mathf.Abs(position.x - fromStreet.x) > .01f;
            bool targetOutside = Mathf.Abs(target.x - targetStreet.x) > .01f;
            float sidewalkEdge = bossSidewalk.bounds.max.z - playerRadius;
            float entryZ = sidewalkEdge - .4f;
            bool enteringStreet = outside && !targetOutside && target.z > sidewalkEdge;
            bool enteringSidewalk = targetOutside && position.z > sidewalkEdge + .01f;
            if (enteringStreet || enteringSidewalk)
                return new Vector3(Mathf.Clamp(outside ? position.x : target.x,
                    ClampStreet(new Vector3(-10000,0,0)).x + .5f,
                    ClampStreet(new Vector3(10000,0,0)).x - .5f), position.y, entryZ);
        }
        return target;
    }

    void OnDrawGizmosSelected()
    {
        if (!leftBarrier || !rightBarrier || !frontBarrier) return;
        Vector3 min = ClampStreet(new Vector3(-10000,0,-10000));
        Vector3 max = ClampStreet(new Vector3(10000,0,10000));
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube((min+max)*.5f,new Vector3(max.x-min.x,.05f,max.z-min.z));
        if (BossArenaOpen && bossSidewalk)
        {
            Bounds sidewalk = bossSidewalk.bounds;
            Gizmos.DrawWireCube(sidewalk.center,new Vector3(sidewalk.size.x-playerRadius*2,.05f,sidewalk.size.z-playerRadius*2));
        }
    }
}