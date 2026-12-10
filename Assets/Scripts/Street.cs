using System.Collections.Generic;
using UnityEngine;

public partial class LastStandGame
{
    [Header("Arena")]
    [SerializeField] Transform street;
    [SerializeField] BoxCollider movementBounds;
    [SerializeField] ArenaBounds arenaBounds;
    [SerializeField] Transform meleeSpawns, combat, blade;
    [Tooltip("Only these buildings provide sniper spawns. Copies elsewhere in the city are excluded.")]
    [SerializeField] Transform[] sniperBuildings;
    [Header("Enemy prefabs")]
    [SerializeField] SniperModel sniperModel;
    [SerializeField] DuelistModel duelistModel, bossModel;
    [Header("Combat colors")]
    [SerializeField] Material red, amber, neon, brass;
    [Header("Player sword animation")]
    [SerializeField, Range(0, 100)] float swordSwingAngle = 65f;
    [SerializeField, Min(0)] float swordSwingReach = .18f;
    [SerializeField, Min(0)] float swordSwingDrop = .06f;
    [SerializeField, Min(.05f)] float swordSwingDuration = .36f;
    readonly List<SniperPerch> windows = new();
    Vector3 startPosition, bladeRestPosition;
    Quaternion startRotation, bladeRestRotation;

    void ReadArena()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
        bladeRestRotation = blade.localRotation;
        bladeRestPosition = blade.localPosition;
        windows.Clear();
        if (sniperBuildings != null && sniperBuildings.Length > 0)
        {
            foreach (var building in sniperBuildings)
            {
                if (!building) continue;
                foreach (var perch in building.GetComponentsInChildren<SniperPerch>())
                    if (!windows.Contains(perch)) windows.Add(perch);
            }
        }
        else
        {
            street.GetComponentsInChildren(false, windows);
            Vector3 forward = Vector3.ProjectOnPlane(startRotation * Vector3.forward, Vector3.up).normalized;
            windows.RemoveAll(perch => Vector3.Dot(perch.transform.position - startPosition, forward) <= 0);
        }
    }

    Vector3 LimitMovement(Vector3 position)
    {
        if (arenaBounds) return arenaBounds.MovePosition(transform.position, position);
        Transform boundsTransform = movementBounds.transform;
        Vector3 local = boundsTransform.InverseTransformPoint(position) - movementBounds.center;
        Vector3 half = movementBounds.size * .5f;
        local.x = Mathf.Clamp(local.x, -half.x, half.x);
        local.z = Mathf.Clamp(local.z, -half.z, half.z);
        return boundsTransform.TransformPoint(local + movementBounds.center);
    }

    Transform Group(string label, Transform parent, Vector3 position)
    {
        Transform t = new GameObject(label).transform;
        t.SetParent(parent,false);
        t.localPosition = position;
        return t;
    }

    void OnDestroy() => ReleaseAudio();
}
