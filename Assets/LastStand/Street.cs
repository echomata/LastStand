using System.Collections.Generic;
using UnityEngine;

public partial class LastStandGame
{
    [Header("Arena")]
    [SerializeField] Transform street;
    [SerializeField] BoxCollider movementBounds;
    [SerializeField] Transform meleeSpawns, combat, blade;
    [Header("Enemy prefabs")]
    [SerializeField] SniperModel sniperModel;
    [SerializeField] DuelistModel duelistModel, bossModel;
    [Header("Combat colors")]
    [SerializeField] Material red, amber, neon, brass;
    readonly List<SniperPerch> windows = new();
    Vector3 startPosition;
    Quaternion startRotation, bladeRestRotation;

    void ReadArena()
    {
        street.GetComponentsInChildren(false, windows);
        startPosition = transform.position;
        startRotation = transform.rotation;
        bladeRestRotation = blade.localRotation;
    }

    Vector3 LimitMovement(Vector3 position)
    {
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
