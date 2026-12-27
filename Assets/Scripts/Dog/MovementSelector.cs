using ithappy.Animals_FREE;
using UnityEngine;

[RequireComponent(typeof(CreatureMover))]
public class MovementSelector : MonoBehaviour
{
    [SerializeField] private MovementSource[] m_Sources;
    [SerializeField] private KeyCode m_SwitchKey = KeyCode.Tab;

    private CreatureMover m_Mover;
    private int m_Index;

    public MovementSource Active { get; private set; }

    private void Awake() => m_Mover = GetComponent<CreatureMover>();

    private void Start() { if (m_Sources.Length > 0) SetSource(m_Sources[0]); }

    private void Update()
    {
        if (Input.GetKeyDown(m_SwitchKey) && m_Sources.Length > 1)
        {
            m_Index = (m_Index + 1) % m_Sources.Length;
            SetSource(m_Sources[m_Index]);
        }

        if (Active != null) Active.Tick(m_Mover);
    }

    public void SetSource(MovementSource source)
    {
        if (source == Active) return;

        if (Active != null) Active.Deactivate(m_Mover);
        Active = source;
        if (Active != null) Active.Activate(m_Mover);

        int index = System.Array.IndexOf(m_Sources, source);
        if (index >= 0) m_Index = index;
    }
}
