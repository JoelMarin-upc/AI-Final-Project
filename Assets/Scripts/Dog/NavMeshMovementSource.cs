using ithappy.Animals_FREE;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class NavMeshMovementSource : MovementSource
{
    [Header("Click")]
    [SerializeField] private LayerMask m_GroundLayers = ~0;
    [SerializeField] private KeyCode m_RunKey = KeyCode.LeftShift;
    [SerializeField] private float m_StoppingDistance = 0.3f;

    [Header("Camera (right mouse button to orbit)")]
    [SerializeField] private PlayerCamera m_Camera;

    private NavMeshAgent m_Agent;
    private bool m_IsRun;

    private void Awake()
    {
        m_Agent = GetComponent<NavMeshAgent>();
        m_Agent.enabled = false;
    }

    public override void Activate(CreatureMover mover)
    {
        m_Agent.enabled = true;
        m_Agent.updatePosition = false;
        m_Agent.updateRotation = false;
        m_Agent.stoppingDistance = m_StoppingDistance;
    }

    public override void Deactivate(CreatureMover mover)
    {
        if (m_Agent.isOnNavMesh) m_Agent.ResetPath();
        m_Agent.enabled = false;
        Stop(mover);
    }

    public override void Tick(CreatureMover mover)
    {
        UpdateCamera();

        if (!m_Agent.isOnNavMesh)
        {
            Stop(mover);
            return;
        }

        m_Agent.nextPosition = mover.transform.position;

        if (Input.GetMouseButtonDown(0)) TrySetDestination();

        Follow(mover);
    }

    private void TrySetDestination()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out var hit, 500f, m_GroundLayers, QueryTriggerInteraction.Ignore)) return;
        if (!NavMesh.SamplePosition(hit.point, out var navHit, 2f, m_Agent.areaMask)) return;

        m_Agent.SetDestination(navHit.position);
        m_IsRun = Input.GetKey(m_RunKey);
    }

    private void Follow(CreatureMover mover)
    {
        if (m_Agent.pathPending || !m_Agent.hasPath)
        {
            Stop(mover);
            return;
        }

        if (m_Agent.remainingDistance <= m_Agent.stoppingDistance)
        {
            m_Agent.ResetPath();
            Stop(mover);
            return;
        }

        Vector3 direction = m_Agent.desiredVelocity;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.01f)
        {
            Stop(mover);
            return;
        }

        Vector3 target = mover.transform.position + direction.normalized * 5f;
        mover.SetInput(Vector2.up, target, m_IsRun, false);
    }

    private void UpdateCamera()
    {
        if (m_Camera == null) return;

        Vector2 delta = Input.GetMouseButton(1) ? new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) : Vector2.zero;
        m_Camera.SetInput(in delta, Input.GetAxis("Mouse ScrollWheel"));
    }
}
