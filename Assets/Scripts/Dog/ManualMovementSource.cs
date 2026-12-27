using ithappy.Animals_FREE;
using UnityEngine;

[RequireComponent(typeof(MovePlayerInput))]
public class ManualMovementSource : MovementSource
{
    private MovePlayerInput m_Input;

    private void Awake()
    {
        m_Input = GetComponent<MovePlayerInput>();
        m_Input.enabled = false;
    }

    public override void Tick(CreatureMover mover)
    {
        m_Input.GatherInput();
        m_Input.SetInput();
    }
}
