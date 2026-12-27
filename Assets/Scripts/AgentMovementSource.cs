using ithappy.Animals_FREE;
using UnityEngine;

// Lets the ML agent drive the dog through your existing MovementSelector.
public class AgentMovementSource : MovementSource
{
    public Vector3 Direction { get; set; }   // world space, on the XZ plane
    public bool Run { get; set; }

    public override void Tick(CreatureMover mover)
    {
        if (Direction.sqrMagnitude < 0.04f)
        {
            Stop(mover);
            return;
        }

        Vector3 target = mover.transform.position + Direction.normalized * 5f;
        mover.SetInput(Vector2.up, target, Run, false);
    }
}
