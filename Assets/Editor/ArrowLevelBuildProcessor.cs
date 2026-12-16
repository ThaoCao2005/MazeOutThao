using MazeOut;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;

// Bake references into the player so levels can stay in Assets/Levels.
public sealed class ArrowLevelBuildProcessor : IProcessSceneWithReport
{
    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null) return;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var game in root.GetComponentsInChildren<ArrowGame>(true))
                game.CollectLevels();
    }
}
