using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(AgentMovementSource))]
[RequireComponent(typeof(MovementSelector))]
[RequireComponent(typeof(BufferSensorComponent))]
public class HerdingAgent : Agent
{
    [Header("Scene (all from the same training area)")]
    [SerializeField] private BullsEyeCircle m_Inner;
    [SerializeField] private BullsEyeCircle m_Middle;
    [SerializeField] private BullsEyeCircle m_Outer;
    [SerializeField] private FlockingBehaviour m_Flock;

    [Header("Arena")]
    [SerializeField] private float m_ArenaRadius = 20f;
    [SerializeField, Range(0f, 0.9f)] private float m_DefaultSpawnDistance = 0.6f;
    [SerializeField] private float m_FlockSpawnRadius = 4f;

    private const float k_SpeedScale = 5f;

    private AgentMovementSource m_Movement;
    private MovementSelector m_Selector;
    private BufferSensorComponent m_SheepSensor;

    private float[] m_SheepHeight;
    private float m_DogHeight;
    private Vector3 m_DogLastPos, m_DogVelocity;
    private float m_LastError, m_LastDriveDistance;
    private bool m_HasDrive;

    private System.Collections.Generic.IReadOnlyList<Sheep> Flock => m_Flock.Flock;
    private Vector3 Center => m_Inner.transform.position;

    public override void Initialize()
    {
        m_Movement = GetComponent<AgentMovementSource>();
        m_Selector = GetComponent<MovementSelector>();
        m_SheepSensor = GetComponent<BufferSensorComponent>();

        m_Flock.Dog = transform;
        m_DogHeight = transform.position.y;
        Debug.Log($"Radii: inner {Radius(m_Inner)}, middle {Radius(m_Middle)}, " +
                  $"outer {Radius(m_Outer)}, arena {m_ArenaRadius}");
    }

    public override void OnEpisodeBegin()
    {
        m_Flock.EnsureSpawned();
        m_Flock.ResetWaypoints();
        if (m_SheepHeight == null)
        {
            m_SheepHeight = new float[Flock.Count];
            for (int i = 0; i < Flock.Count; i++) m_SheepHeight[i] = Flock[i].Position.y;
        }

        m_Selector.SetSource(m_Movement);
        m_Movement.Direction = Vector3.zero;
        m_Movement.Run = false;

        float spawn = Academy.Instance.EnvironmentParameters
            .GetWithDefault("spawn_distance", m_DefaultSpawnDistance);
        Vector2 dir = Random.insideUnitCircle.normalized;
        // Never start the flock already in the middle, so doing nothing earns nothing
        float startDistance = Mathf.Min(
            Mathf.Max(spawn * m_ArenaRadius, Radius(m_Middle) + 2f), m_ArenaRadius * 0.75f);
        Vector3 flock = Center + new Vector3(dir.x, 0f, dir.y) * startDistance;

        var placed = new Vector3[Flock.Count];
        for (int i = 0; i < Flock.Count; i++)
        {
            Vector3 p = flock;
            for (int attempt = 0; attempt < 30; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * m_FlockSpawnRadius;
                p = flock + new Vector3(offset.x, 0f, offset.y);
                p = Center + Vector3.ClampMagnitude(Flat(p - Center), m_ArenaRadius * 0.9f);

                bool free = true;
                for (int j = 0; j < i; j++)
                    free &= Flat(p - placed[j]).magnitude >= m_Flock.AvoidRadius;
                if (free) break;
            }

            p.y = m_SheepHeight[i];
            placed[i] = p;
            Flock[i].ResetTo(p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        }

        Vector3 dog = Center;
        for (int attempt = 0; attempt < 20; attempt++)
        {
            Vector2 r = Random.insideUnitCircle * (m_ArenaRadius * 0.8f);
            dog = Center + new Vector3(r.x, 0f, r.y);
            if (Flat(dog - flock).magnitude > m_FlockSpawnRadius + 3f) break;
        }
        dog.y = m_DogHeight;
        Teleport(transform, dog, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        m_DogLastPos = dog;
        m_DogVelocity = Vector3.zero;

        m_LastError = FlockError();
        m_HasDrive = false;
    }

    private void FixedUpdate()
    {
        if (m_Movement == null) return;

        float dt = Time.fixedDeltaTime;
        m_DogVelocity = Flat(transform.position - m_DogLastPos) / dt;
        m_DogLastPos = transform.position;
    }

    // Vector observation size: 18
    public override void CollectObservations(VectorSensor sensor)
    {
        Vector3 mean = Vector3.zero;
        foreach (var s in Flock) mean += s.Position;
        mean /= Flock.Count;

        float spread = 0f, farthestDistance = -1f;
        Vector3 farthest = Center;
        foreach (var s in Flock)
        {
            spread += Flat(s.Position - mean).magnitude;
            float d = Flat(s.Position - Center).magnitude;
            if (d > farthestDistance) { farthestDistance = d; farthest = s.Position; }
        }

        Add(sensor, (transform.position - Center) / m_ArenaRadius);
        Add(sensor, m_DogVelocity / k_SpeedScale);
        Add(sensor, transform.forward);
        Add(sensor, (mean - Center) / m_ArenaRadius);
        Add(sensor, (mean - transform.position) / m_ArenaRadius);
        sensor.AddObservation(spread / Flock.Count / m_ArenaRadius);
        Add(sensor, (farthest - Center) / m_ArenaRadius);
        Add(sensor, (farthest - transform.position) / m_ArenaRadius);

        CountZones(out int inner, out int middle, out int outer);
        sensor.AddObservation((float)inner / Flock.Count);
        sensor.AddObservation((float)middle / Flock.Count);
        sensor.AddObservation((float)outer / Flock.Count);

        // One entry of size 6 per sheep
        for (int i = 0; i < Flock.Count; i++)
        {
            Vector3 fromDog = (Flock[i].Position - transform.position) / m_ArenaRadius;
            Vector3 fromCenter = (Flock[i].Position - Center) / m_ArenaRadius;
            Vector3 v = Flock[i].Velocity / k_SpeedScale;
            m_SheepSensor.AppendObservation(new[]
                { fromDog.x, fromDog.z, fromCenter.x, fromCenter.z, v.x, v.z });
        }
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        var move = actions.ContinuousActions;
        m_Movement.Direction = Vector3.ClampMagnitude(new Vector3(move[0], 0f, move[1]), 1f);
        m_Movement.Run = actions.DiscreteActions[0] == 1;

        // 1) Main signal: sheep getting closer to the inner circle
        float error = FlockError();
        AddReward((m_LastError - error) / m_ArenaRadius * 10f);
        m_LastError = error;

        // 2) Hint: get behind the flock, on the side away from the center
        if (error > 0.5f)
        {
            float driveDistance = DistanceToDrivePoint();
            if (m_HasDrive)
                AddReward((m_LastDriveDistance - driveDistance) / m_ArenaRadius * 2f);
            m_LastDriveDistance = driveDistance;
            m_HasDrive = true;
        }
        else m_HasDrive = false;

        // 3) Holding the sheep in the center, minus a small cost for wasting time
        CountZones(out int inner, out int middle, out _);
        float held = (inner + 0.4f * middle) / Flock.Count;
        if (MaxStep > 0) AddReward((held * 3f - 1f) / MaxStep);

        var stats = Academy.Instance.StatsRecorder;
        stats.Add("Herding/FractionInner", (float)inner / Flock.Count);
        stats.Add("Herding/MeanDistance", MeanDistanceToCenter());

        // 4) Failure: dog or any sheep leaves the arena
        bool escaped = Flat(transform.position - Center).magnitude > m_ArenaRadius;
        foreach (var s in Flock)
            escaped |= Flat(s.Position - Center).magnitude > m_ArenaRadius;

        if (escaped)
        {
            AddReward(-1f);
            EndEpisode();
        }
    }

    // Manual test with WASD / arrows + Left Shift (Behavior Type = Heuristic Only)
    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var move = actionsOut.ContinuousActions;
        move[0] = Input.GetAxisRaw("Horizontal");
        move[1] = Input.GetAxisRaw("Vertical");
        var run = actionsOut.DiscreteActions;
        run[0] = Input.GetKey(KeyCode.LeftShift) ? 1 : 0;
    }

    // Distances instead of trigger counts, so teleporting on reset cannot corrupt them
    private void CountZones(out int inner, out int middle, out int outer)
    {
        inner = middle = outer = 0;
        float ri = Radius(m_Inner), rm = Radius(m_Middle), ro = Radius(m_Outer);
        foreach (var s in Flock)
        {
            float d = Flat(s.Position - Center).magnitude;
            if (d <= ri) inner++;
            else if (d <= rm) middle++;
            else if (d <= ro) outer++;
        }
    }

    // Average distance each sheep still has to travel to reach the inner circle
    private float FlockError()
    {
        float radius = Radius(m_Inner), sum = 0f;
        foreach (var s in Flock)
            sum += Mathf.Max(0f, Flat(s.Position - Center).magnitude - radius);
        return sum / Flock.Count;
    }

    private float DistanceToDrivePoint()
    {
        Vector3 mean = Vector3.zero;
        foreach (var s in Flock) mean += s.Position;
        mean /= Flock.Count;

        Vector3 point = mean + Flat(mean - Center).normalized * 5f;
        point = Center + Vector3.ClampMagnitude(Flat(point - Center), m_ArenaRadius * 0.95f);
        return Flat(transform.position - point).magnitude;
    }

    private float MeanDistanceToCenter()
    {
        float sum = 0f;
        foreach (var s in Flock) sum += Flat(s.Position - Center).magnitude;
        return sum / Flock.Count;
    }

    private static float Radius(BullsEyeCircle c) => c.GetComponent<Collider>().bounds.extents.x;

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    private static void Add(VectorSensor sensor, Vector3 v)
    {
        sensor.AddObservation(v.x);
        sensor.AddObservation(v.z);
    }

    private static void Teleport(Transform t, Vector3 position, Quaternion rotation)
    {
        var controller = t.GetComponent<CharacterController>();
        if (controller) controller.enabled = false;

        var nav = t.GetComponent<NavMeshAgent>();
        if (nav && nav.enabled && nav.isOnNavMesh) nav.Warp(position);

        t.SetPositionAndRotation(position, rotation);

        var body = t.GetComponent<Rigidbody>();
        if (body)
        {
            body.position = position;
            body.rotation = rotation;
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }

        if (controller) controller.enabled = true;
    }
}
