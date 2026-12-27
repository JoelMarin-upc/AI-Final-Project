using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("The index of this checkpoint in the path, starting from 0")]
    public int CheckpointIndex;
    public LayerMask SheepLayers = ~0;

    [HideInInspector] public UnityEvent<int, int> OnCheckpointReached;

    void OnTriggerEnter(Collider other) 
    { 
        if ((SheepLayers & (1 << other.gameObject.layer)) != 0) 
            OnCheckpointReached.Invoke(other.gameObject.GetEntityId(), CheckpointIndex); 
    }
}
