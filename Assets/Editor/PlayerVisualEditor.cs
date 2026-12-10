using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(PlayerController))]
public class PlayerVisualEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        if (GUILayout.Button("Build Robot Visuals"))
        {
            var player = (PlayerController)target;
            player.BuildRobot();
            EditorUtility.SetDirty(player);
            Debug.Log("Robot visuals built for " + player.name);
        }
    }
}