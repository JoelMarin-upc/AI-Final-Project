using UnityEngine;

[RequireComponent(typeof(Collider))]
public class FenceManager : MonoBehaviour
{
    public int InsideFenceCount => insideFenceCount;
    public LayerMask SheepLayers = ~0;

    int insideFenceCount = 0;

    void OnTriggerEnter(Collider other) { if ((SheepLayers & (1 << other.gameObject.layer)) != 0) insideFenceCount++; }
    void OnTriggerExit(Collider other) { if ((SheepLayers & (1 << other.gameObject.layer)) != 0) insideFenceCount--; }
}
