using UnityEngine;

public sealed class SniperPerch : MonoBehaviour
{
    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, .22f);
    }
}
