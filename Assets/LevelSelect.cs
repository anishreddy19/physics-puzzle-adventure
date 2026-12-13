using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class LevelSelect : MonoBehaviour
{
    readonly string[] titles = {
        "The Gauntlet", "Gravity Branches", "Laser Laboratory",
        "Gravity and Lasers", "Quantum Reactor", "Break the Circuit"
    };
    readonly Color[] accents = {
        new Color(.98f,.53f,.25f), new Color(.68f,.88f,.29f), new Color(.1f,.84f,.78f),
        new Color(.72f,.56f,1), new Color(1,.72f,.23f), new Color(.38f,.76f,1)
    };
    bool menu;
    bool loading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        var host = new GameObject("Level selector");
        DontDestroyOnLoad(host);
        host.AddComponent<LevelSelect>();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += Loaded;
        Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }
    void OnDisable() => SceneManager.sceneLoaded -= Loaded;

    void Loaded(Scene scene, LoadSceneMode mode)
    {
        loading = false;
        menu = scene.name == "LevelSelect";
        if (!menu) return;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        var camera = new GameObject("Menu camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.055f,.10f,.14f);
    }

    void Load(int index)
    {
        if (loading) return;
        loading = true;
        Time.timeScale = 1;
        SceneManager.LoadScene(index);
    }

    void Update()
    {
        if (!menu && Input.GetKeyDown(KeyCode.L)) Load(0);
        if (!menu) return;
        for (int i=1; i<=6; i++)
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+i))) Load(i);
    }

    void OnGUI()
    {
        GUI.depth = -500;
        if (!menu)
        {
            GUI.Label(new Rect(Screen.width-111,50,110,25),"L   Levels");
            return;
        }
        float scale = Mathf.Min(Screen.width/840f, Screen.height/510f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-840*scale)/2,(Screen.height-510*scale)/2,0),
            Quaternion.identity,Vector3.one*scale);
        var label = new GUIStyle(GUI.skin.label) { fontSize=34, fontStyle=FontStyle.Bold };
        GUI.Label(new Rect(40,35,770,55),"Physics Puzzle Adventure",label);
        label.fontSize=16;
        label.fontStyle=FontStyle.Normal;
        GUI.Label(new Rect(42,94,770,34),"Choose a level or press 1–6.   L returns here and resets the current run.",label);
        for(int i=0;i<6;i++)
        {
            var rect=new Rect(40+390*(i%2),145+104*(i/2),370,88);
            GUI.color=rect.Contains(Event.current.mousePosition) ? new Color(.19f,.32f,.4f) : new Color(.11f,.19f,.25f);
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=accents[i];
            GUI.DrawTexture(new Rect(rect.x,rect.y,5,88),Texture2D.whiteTexture);
            label.fontSize=15;
            GUI.Label(new Rect(rect.x+20,rect.y+11,300,26),"LEVEL 0"+(i+1),label);
            GUI.color=Color.white;
            label.fontSize=23;
            GUI.Label(new Rect(rect.x+20,rect.y+37,340,42),titles[i],label);
            if(GUI.Button(rect,GUIContent.none,GUIStyle.none)) Load(i+1);
        }
        GUI.matrix=Matrix4x4.identity;
    }
}
