using UnityEditor;
using UnityEngine;
using MazeOut;

[CustomEditor(typeof(ArrowGame))]
public class ArrowGameInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var game = (ArrowGame)target;
        if (!game.level) return;
        try
        {
            int moves = game.level.ValidateSolution();
            EditorGUILayout.HelpBox($"Solvable   •   Minimum moves: {moves}", MessageType.Info);
        }
        catch (System.ArgumentException error)
        {
            EditorGUILayout.HelpBox(error.Message, MessageType.Warning);
        }
        if (!GUILayout.Button("Rebuild Board")) return;
        if (!Application.isPlaying) Undo.RegisterFullObjectHierarchyUndo(game.gameObject, "Rebuild Board");
        game.Rebuild();
        if (!Application.isPlaying)
        {
            foreach (var item in game.GetComponentsInChildren<Component>(true))
                if (PrefabUtility.IsPartOfPrefabInstance(item))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            foreach (var item in game.GetComponentsInChildren<Transform>(true))
                if (PrefabUtility.IsPartOfPrefabInstance(item.gameObject))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(item.gameObject);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        }
    }
}


