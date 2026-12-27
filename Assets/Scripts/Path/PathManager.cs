using System.Collections.Generic;
using UnityEngine;

public class PathManager : MonoBehaviour
{
    [Tooltip("Including the finish line")]
    public List<Checkpoint> Checkpoints = new();

    readonly Dictionary<int, int> sheepCheckpoint = new();

    void Start() => Checkpoints.ForEach(checkpoint => checkpoint.OnCheckpointReached.AddListener(OnCheckpointReached));

    void OnCheckpointReached(int entityId, int checkpointIndex)
    {
        if (!sheepCheckpoint.TryGetValue(entityId, out int current) || current < checkpointIndex)
            sheepCheckpoint[entityId] = checkpointIndex;
    }

    public int GetSheepOnCheckpoint(int checkpointIndex)
    {
        if (checkpointIndex < 0 || checkpointIndex >= Checkpoints.Count) return 0;
        int count = 0;
        foreach (var c in sheepCheckpoint)
            if (c.Value == checkpointIndex) count++;
        return count;
    }
}
