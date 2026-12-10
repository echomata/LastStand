using UnityEngine;
using UnityEngine.Rendering;

public sealed class LightningOrb : MonoBehaviour
{
    [SerializeField] Material arcMaterial;
    [SerializeField] float radius = .2f;
    readonly LineRenderer[] arcs = new LineRenderer[7];
    float nextFlicker;

    void Awake()
    {
        for (int i = 0; i < arcs.Length; i++)
        {
            var child = new GameObject("Spark" + (i == 0 ? "" : " (" + i + ")"));
            child.transform.SetParent(transform, false);
            var line = arcs[i] = child.AddComponent<LineRenderer>();
            line.sharedMaterial = arcMaterial;
            line.useWorldSpace = false;
            line.positionCount = 12;
            line.startWidth = .004f;
            line.endWidth = .002f;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
        }
        Flicker();
    }

    void Update()
    {
        if (Time.time >= nextFlicker) Flicker();
    }

    void Flicker()
    {
        nextFlicker = Time.time + .055f;
        for (int i = 0; i < arcs.Length; i++)
        {
            Quaternion plane = Quaternion.Euler(i * 38 + Time.time * 35, i * 57, i * 23);
            for (int p = 0; p < 12; p++)
            {
                float angle = p / 11f * Mathf.PI * 2;
                float r = radius * Random.Range(.85f, 1.18f);
                arcs[i].SetPosition(p, plane * new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, Random.Range(-.025f, .025f)));
            }
        }
    }
}