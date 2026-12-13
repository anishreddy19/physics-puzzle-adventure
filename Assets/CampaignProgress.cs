using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class CampaignProgress : MonoBehaviour
{
    public static void Complete()
    {
        new GameObject("Campaign completion").AddComponent<CampaignProgress>();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private int Next => SceneManager.GetActiveScene().buildIndex + 1;

    private void Continue()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(Next < SceneManager.sceneCountInBuildSettings ? Next : 0);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            Continue();
    }

    private void OnGUI()
    {
        bool finalLevel = Next >= SceneManager.sceneCountInBuildSettings;
        float width = Mathf.Min(330, Screen.width - 24);
        var panel = new Rect((Screen.width - width) / 2, Screen.height * .15f, width, 74);
        GUI.depth = -100;
        GUI.Box(panel, finalLevel ? "Campaign complete" : "Level complete");
        if (GUI.Button(new Rect(panel.x + 12, panel.y + 28, width - 24, 32),
            finalLevel ? "Select level  [Enter]" : "Continue to Level " + Next + "  [Enter]"))
            Continue();
    }
}
