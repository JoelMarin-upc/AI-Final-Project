using UnityEditor;

[CustomEditor(typeof(FenceManager))]
public class FenceManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var manager = (FenceManager)target;
        EditorGUILayout.LabelField("Counts", EditorStyles.boldLabel);

        using (new EditorGUI.DisabledScope(true)) EditorGUILayout.IntField("Inside", manager.InsideFenceCount);

        EditorGUILayout.Space();
        DrawDefaultInspector();
    }

    // Refresh the values continuously in Play mode
    public override bool RequiresConstantRepaint() => EditorApplication.isPlaying;
}
