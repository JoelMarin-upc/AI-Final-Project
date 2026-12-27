using UnityEditor;

[CustomEditor(typeof(PathManager))]
public class PathManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var manager = (PathManager)target;
        EditorGUILayout.LabelField("Counts", EditorStyles.boldLabel);

        using (new EditorGUI.DisabledScope(true))
        {
            for (int i = 0; i < manager.Checkpoints.Count - 1; i++) 
                EditorGUILayout.IntField($"Checkpoint {i + 1}", manager.GetSheepOnCheckpoint(i));

            EditorGUILayout.IntField($"Finished", manager.GetSheepOnCheckpoint(manager.Checkpoints.Count - 1));
        }

        EditorGUILayout.Space();
        DrawDefaultInspector();
    }

    // Refresh the values continuously in Play mode
    public override bool RequiresConstantRepaint() => EditorApplication.isPlaying;
}
