using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class CampaignStartup
{
    static CampaignStartup()
    {
        EditorApplication.delayCall += OpenFirstScene;
    }

    private static void OpenFirstScene()
    {
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        var scene = EditorSceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(scene.path) && !scene.isDirty)
            EditorSceneManager.OpenScene("Assets/Scenes/LevelSelect.unity");
    }
}
