using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(NewariPlinthAndCurbBuilder))]
public class NewariPlinthAndCurbBuilderEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        NewariPlinthAndCurbBuilder builder = (NewariPlinthAndCurbBuilder)target;

        EditorGUILayout.Space(12);

        GUI.backgroundColor = new Color(0.4f, 0.85f, 0.4f);
        if (GUILayout.Button("Generate Plinth & Curbs", GUILayout.Height(35)))
        {
            builder.Build();
        }

        GUI.backgroundColor = new Color(0.95f, 0.4f, 0.4f);
        if (GUILayout.Button("Clear Generated Objects", GUILayout.Height(25)))
        {
            builder.ClearExisting();
        }
        GUI.backgroundColor = Color.white;
    }
}