using System.Collections.Generic;
using UnityEngine;

public class FlockingBehaviour : MonoBehaviour
{
    [Header("Flock Units")]
    public int unitCount = 10;
    public GameObject unitPrefab = null;
    public float SpawnRadius = 8f;
    public LayerMask GroundLayers = ~0;

    [Header("Detection")]
    public float AvoidRadius = 1.5f;
    public float NeighbourRadius = 5f;
    public float ObstacleDetectionDistance = 3f;
    public float WaypointReachedDistance = 1.5f;

    [Header("Speeds")]
    public float WalkSpeed = 1.2f;
    public float TravelSpeed = 2.5f;
    public float MaxSpeed = 4.5f;

    [Header("Flocking Weights")]
    public float SeparationWeight = 2f;
    public float CohesionWeight = 1f;
    public float AlignmentWeight = 1f;
    public float FollowLeaderWeight = 0.5f;
    public float FollowWaypointWeight = 1f;
    public float EvadeWeight = 1.5f;
    public float SideSteeringWeight = 1f;

    [Header("Environment")]
    public List<Collider> Waypoints = new();
    public List<Collider> Obstacles = new();

    [Header("Dog")]
    public Transform Dog;
    public float DogDetectionDistance = 7f;
    public float DogAvoidanceWeight = 3f;

    int nextWaypointIndex = 0;
    Collider NextWaypoint => Waypoints.Count == 0 ? null : Waypoints[nextWaypointIndex];

    readonly List<Sheep> flock = new();
    Sheep leader;

    static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

    public IReadOnlyList<Sheep> Flock => flock;
    bool spawned;

    void Start() => EnsureSpawned();

    public void ResetWaypoints() => nextWaypointIndex = 0;

    public void EnsureSpawned()
    {
        if (spawned) return;
        spawned = true;

        for (int i = 0; i < unitCount; i++)
        {
            if (!TryFindSpawn(out var position))
            {
                Debug.LogWarning($"Could not find a valid spawn position for unit {i}.");
                continue;
            }

            var rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            GameObject unit = Instantiate(unitPrefab, position, rotation, transform);

            if (!unit.TryGetComponent<Sheep>(out var sheep))
            {
                Debug.LogError("The unit prefab must have a Sheep component.", unit);
                Destroy(unit);
                continue;
            }

            flock.Add(sheep);
        }
    }

    bool TryFindSpawn(out Vector3 position)
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle * SpawnRadius;
            position = transform.position + new Vector3(offset.x, 0f, offset.y);

            if (Physics.Raycast(position + Vector3.up * 20f, Vector3.down, out var hit, 50f, GroundLayers, QueryTriggerInteraction.Ignore))
                position.y = hit.point.y + 0.05f;

            bool free = true;
            foreach (var other in flock)
            {
                if (Flat(position - other.Position).magnitude < AvoidRadius)
                {
                    free = false;
                    break;
                }
            }

            if (free) return true;
        }

        position = default;
        return false;
    }

    void FixedUpdate()
    {
        flock.RemoveAll(s => s == null);
        SetLeader();
        CheckWaypointReached();

        foreach (var sheep in flock) Steer(sheep);
    }

    void CheckWaypointReached()
    {
        if (NextWaypoint == null) return;

        foreach (var sheep in flock)
        {
            Vector3 toWaypoint = Flat(NextWaypoint.ClosestPoint(sheep.Position) - sheep.Position);
            if (toWaypoint.magnitude <= WaypointReachedDistance)
            {
                nextWaypointIndex = (nextWaypointIndex + 1) % Waypoints.Count;
                return;
            }
        }
    }

    void SetLeader()
    {
        leader = null;
        if (NextWaypoint == null) return;

        float closest = float.MaxValue;
        foreach (var sheep in flock)
        {
            float distance = Flat(NextWaypoint.ClosestPoint(sheep.Position) - sheep.Position).magnitude;
            if (distance < closest)
            {
                closest = distance;
                leader = sheep;
            }
        }
    }

    void Steer(Sheep sheep)
    {
        Vector3 separation = ApplySeparation(sheep);
        Vector3 evade = ApplyEvadeObstacle(sheep) * EvadeWeight
                      + ApplyEvadeDog(sheep) * DogAvoidanceWeight;

        Vector3 cohesion = Vector3.zero, alignment = Vector3.zero, center = sheep.Position;
        int neighbours = 0;
        Vector3 positions = Vector3.zero, velocities = Vector3.zero;

        foreach (var other in flock)
        {
            if (other == sheep) continue;
            if (Flat(other.Position - sheep.Position).magnitude >= NeighbourRadius) continue;

            positions += other.Position;
            velocities += other.Velocity;
            neighbours++;
        }

        if (neighbours > 0)
        {
            center = positions / neighbours;
            cohesion = Flat(center - sheep.Position).normalized;
            alignment = Flat(velocities).normalized;
        }

        var group = separation * SeparationWeight
                  + cohesion * CohesionWeight
                  + alignment * AlignmentWeight;

        if (leader != null && sheep != leader) group += Flat(leader.Position - sheep.Position).normalized * FollowLeaderWeight;

        if (NextWaypoint != null) group += Flat(NextWaypoint.ClosestPoint(sheep.Position) - sheep.Position).normalized * FollowWaypointWeight;

        float urgency = Mathf.Clamp01(evade.magnitude);
        Vector3 direction = group * (1f - urgency) + evade;

        float catchUp = Mathf.InverseLerp(NeighbourRadius * 0.4f, NeighbourRadius * 0.9f, Flat(center - sheep.Position).magnitude);

        float speed = 0f;
        bool allowBackwards = false;

        if (NextWaypoint != null || urgency > 0.15f) speed = Mathf.Lerp(TravelSpeed, MaxSpeed, Mathf.Max(catchUp, urgency));
        else if (catchUp > 0.3f) speed = WalkSpeed;
        else if (separation.magnitude > 0.25f)
        {
            direction = separation;
            speed = WalkSpeed;
            allowBackwards = true;
        }

        sheep.SetIntent(direction, speed, allowBackwards);
    }

    Vector3 ApplySeparation(Sheep sheep)
    {
        var separation = Vector3.zero;

        foreach (var other in flock)
        {
            if (other == sheep) continue;

            Vector3 offset = Flat(sheep.Position - other.Position);
            float distance = offset.magnitude;
            if (distance >= AvoidRadius) continue;

            Vector3 dir = distance > 0.001f ? offset / distance : -sheep.transform.forward;
            separation += dir * (1f - distance / AvoidRadius);
        }

        return Vector3.ClampMagnitude(separation, 1f);
    }

    Vector3 ApplyEvadeDog(Sheep sheep)
    {
        if (Dog == null) return Vector3.zero;

        Vector3 away = Flat(sheep.Position - Dog.position);
        float distance = away.magnitude;
        if (distance >= DogDetectionDistance) return Vector3.zero;

        Vector3 dir = distance > 0.001f ? away / distance : sheep.transform.forward;
        return dir * (1f - distance / DogDetectionDistance);
    }

    Vector3 ApplyEvadeObstacle(Sheep sheep)
    {
        Vector3 push = Vector3.zero;
        Vector3 sample = sheep.Center;

        foreach (var obstacle in Obstacles)
        {
            if (obstacle == null) continue;

            Vector3 away = Flat(sample - obstacle.ClosestPoint(sample));
            float distance = away.magnitude;
            if (distance >= ObstacleDetectionDistance) continue;

            if (distance < 0.001f) away = Flat(sample - obstacle.bounds.center);
            away.Normalize();

            Vector3 force = away;
            Vector3 slide = Vector3.ProjectOnPlane(sheep.Velocity, away);
            if (slide.sqrMagnitude > 0.01f) force += slide.normalized * SideSteeringWeight;

            push += force * (1f - distance / ObstacleDetectionDistance);
        }

        return Flat(push);
    }
}