using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public sealed class LevelExit : MonoBehaviour
{
    [SerializeField] private CharacterController player;
    [SerializeField] private GameObject door;

    private bool completed;
    private float elapsed;

    private void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
        Rigidbody body = GetComponent<Rigidbody>();
        body.useGravity = false;
        body.isKinematic = true;
    }

    private void Update()
    {
        if (!completed)
            elapsed += Time.deltaTime;

        if (Input.GetKeyDown(KeyCode.R))
            Restart();
    }

    private void OnTriggerStay(Collider other)
    {
        if (completed || player == null || other != player ||
            door == null || door.activeInHierarchy)
            return;

        completed = true;
        if (player.TryGetComponent(out FirstPersonMovement movement))
            movement.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnGUI()
    {
        int seconds = Mathf.FloorToInt(elapsed);
        string time = $"{seconds / 60:00}:{seconds % 60:00}";

        if (completed)
        {
            Rect panel = new Rect((Screen.width - 320) / 2f, (Screen.height - 142) / 2f, 320, 142);
            GUILayout.BeginArea(panel, GUI.skin.box);
            GUILayout.Space(10);
            GUILayout.Label("Training Room Complete");
            GUILayout.Label("Time  " + time);
            GUILayout.Space(8);
            if (GUILayout.Button("Restart Level", GUILayout.Height(34)))
                Restart();
            GUILayout.EndArea();
            return;
        }

        string objective = door != null && !door.activeInHierarchy
            ? "Door open. Walk through to the exit."
            : "Drop the cube onto the pressure plate.";

        GUILayout.BeginArea(new Rect(16, 16, 320, 112), GUI.skin.box);
        GUILayout.Label("Training Room   " + time);
        GUILayout.Label(objective);
        GUILayout.Label("WASD to move   E to grab or drop   R to restart");
        GUILayout.EndArea();

        if (Cursor.lockState == CursorLockMode.Locked)
            GUI.Label(new Rect(Screen.width / 2f - 4, Screen.height / 2f - 9, 12, 18), "+");
    }

    private static void Restart()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.buildIndex < 0)
        {
            Debug.LogError("Add the active scene to the Build Profiles Scene List to enable restart.");
            return;
        }

        SceneManager.LoadScene(scene.buildIndex);
    }
}
