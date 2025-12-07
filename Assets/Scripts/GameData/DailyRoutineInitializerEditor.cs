using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DailyRoutineInitializer))]
public class DailyRoutineInitializerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        DailyRoutineInitializer script = (DailyRoutineInitializer)target;

        GUILayout.Space(10);

        if (GUILayout.Button("Generate Daily Routine Data"))
        {
            script.GenerateRoutine();
        }
    }
}
