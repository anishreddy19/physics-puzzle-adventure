using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TrainingRoomBuilder
{
    [MenuItem("Tools/Physics Puzzle/Build Training Room")]
    private static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Training Room")
            {
                Selection.activeGameObject = root;
                return;
            }
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Build Training Room");

        GameObject room = new GameObject("Training Room");
        Undo.RegisterCreatedObjectUndo(room, "Create Training Room");
        // Reuse the floor if the player has already followed the setup steps.
        GameObject floor = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Floor" && root.TryGetComponent(out BoxCollider collider)
                && collider.enabled && !collider.isTrigger && root.activeSelf)
            {
                floor = root;
                break;
            }
        }

        if (floor == null)
            AddCube(room.transform, "Floor", new Vector3(0, -0.25f, 0), new Vector3(12, 0.5f, 12));
        else
            Undo.SetTransformParent(floor.transform, room.transform, "Group Floor");

        AddCube(room.transform, "North Wall", new Vector3(0, 1.5f, 6), new Vector3(12, 3, 0.25f));
        AddCube(room.transform, "South Wall", new Vector3(0, 1.5f, -6), new Vector3(12, 3, 0.25f));
        AddCube(room.transform, "East Wall", new Vector3(6, 1.5f, 0), new Vector3(0.25f, 3, 12));
        AddCube(room.transform, "West Wall", new Vector3(-6, 1.5f, 0), new Vector3(0.25f, 3, 12));
        AddCube(room.transform, "Practice Block", new Vector3(2, 0.5f, 1), new Vector3(2, 1, 1));

        Selection.activeGameObject = room;
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
    }

    private static void AddCube(Transform parent, string name, Vector3 position, Vector3 scale)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = position;
        cube.transform.localScale = scale;
        Undo.RegisterCreatedObjectUndo(cube, "Create " + name);
    }
}
