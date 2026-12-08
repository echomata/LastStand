using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public sealed class ArenaBounds : MonoBehaviour
{
    [SerializeField] Transform leftBarrier, rightBarrier, frontBarrier;
    [SerializeField, Min(0f)] float playerRadius = .32f;
    [SerializeField] float backLimit = -2.2f;
    [SerializeField, Min(.1f)] float frontOriginalWidth = 20f;
    readonly List<Collider> colliders = new();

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
        if (!leftBarrier || !rightBarrier || !frontBarrier) return;
        Bounds left = BarrierBounds(leftBarrier), right = BarrierBounds(rightBarrier);
        Vector3 position = frontBarrier.position;
        position.x = (left.center.x + right.center.x) * .5f;
        if (frontBarrier.position != position) frontBarrier.position = position;
        Vector3 scale = frontBarrier.localScale;
        scale.x = Mathf.Max(.1f, right.center.x - left.center.x) / frontOriginalWidth;
        if (frontBarrier.localScale != scale) frontBarrier.localScale = scale;
    }

    public Vector3 ClampPosition(Vector3 position)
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

    public Vector3 EnemyApproachPoint(Vector3 position, Vector3 target)
    {
        if (!frontBarrier) return target;
        Bounds front = BarrierBounds(frontBarrier);
        float inside = front.min.z - .8f;
        if (position.z <= inside || target.z > front.max.z) return target;
        return new Vector3(frontBarrier.position.x, position.y, inside - .2f);
    }

    void OnDrawGizmosSelected()
    {
        if (!leftBarrier || !rightBarrier || !frontBarrier) return;
        Vector3 min = ClampPosition(new Vector3(-10000,0,-10000));
        Vector3 max = ClampPosition(new Vector3(10000,0,10000));
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube((min+max)*.5f,new Vector3(max.x-min.x,.05f,max.z-min.z));
    }
}