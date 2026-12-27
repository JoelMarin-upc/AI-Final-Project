using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static UnityEditor.Experimental.GraphView.GraphView;

[RequireComponent(typeof(Collider))]
public class BullsEyeCircle : MonoBehaviour
{
    public CircleType Type;
    public LayerMask SheepLayers = ~0;

    [HideInInspector] public UnityEvent<CircleType> OnEnter;
    [HideInInspector] public UnityEvent<CircleType> OnLeave;
    
    void OnTriggerEnter(Collider other) { if ((SheepLayers & (1 << other.gameObject.layer)) != 0) OnEnter.Invoke(Type); }
    void OnTriggerExit(Collider other) { if ((SheepLayers & (1 << other.gameObject.layer)) != 0) OnLeave.Invoke(Type); } 
}
