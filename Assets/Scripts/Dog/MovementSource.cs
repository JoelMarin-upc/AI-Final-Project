using ithappy.Animals_FREE;
using UnityEngine;

public abstract class MovementSource : MonoBehaviour
{
    public virtual void Activate(CreatureMover mover) { }

    public abstract void Tick(CreatureMover mover);

    public virtual void Deactivate(CreatureMover mover) => Stop(mover);

    protected static void Stop(CreatureMover mover)
    {
        Vector3 lookAhead = mover.transform.position + mover.transform.forward * 5f;
        mover.SetInput(Vector2.zero, lookAhead, false, false);
    }
}
