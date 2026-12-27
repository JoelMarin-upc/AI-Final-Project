using UnityEditor;

[CustomEditor(typeof(BullsEyeManager))]
public class BullsEyeManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var manager = (BullsEyeManager)target;
        EditorGUILayout.LabelField("Counts", EditorStyles.boldLabel);

        using (new EditorGUI.DisabledScope(true))
        {
            EditorGUILayout.IntField("Inner", manager.OnInnerCircleCount);
            EditorGUILayout.IntField("Middle", manager.OnMiddleCircleCount);
            EditorGUILayout.IntField("Outer", manager.OnOuterCircleCount);
        }

        EditorGUILayout.Space();
        DrawDefaultInspector();
    }

    // Refresh the values continuously in Play mode
    public override bool RequiresConstantRepaint() => EditorApplication.isPlaying;
}
