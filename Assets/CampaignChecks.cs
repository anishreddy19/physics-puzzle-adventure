#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;

// Play Mode only. This runs against live level scripts and resets the current run.
public sealed class CampaignChecks : MonoBehaviour
{
    [MenuItem("Tools/Campaign/Run four damage checks per level", true)]
    static bool Ready() => Application.isPlaying && !FindAnyObjectByType<CampaignChecks>();

    [MenuItem("Tools/Campaign/Run four damage checks per level")]
    static void Run()
    {
        if(!EditorUtility.DisplayDialog("Test the campaign", "This replaces the current run and loads all six scenes four times. Leave the Game tab focused.", "Run checks", "Cancel"))return;
        var go=new GameObject("Campaign checks");
        DontDestroyOnLoad(go);
        go.AddComponent<CampaignChecks>();
    }

    static object Read(object obj,string name) =>
        obj.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public).GetValue(obj);

    IEnumerator Start()
    {
        Time.timeScale=1;
        int passed=0;
        for(int pass=0;pass<4;pass++)
        for(int level=1;level<=6;level++)
        {
            yield return SceneManager.LoadSceneAsync(level);
            yield return null;
            yield return null;
            MonoBehaviour game;
            Vector3 spot;
            switch(level)
            {
                case 1:
                    game=FindAnyObjectByType<Gauntlet>();
                    spot=pass%2==0?new Vector3(16,.04f,31):new Vector3(16,8.02f,113);
                    break;
                case 2:
                    game=DeliveryHatch.Run;
                    var branch=TurnRoomLayout.Routes.Find(r=>r.Number==pass+1);
                    var first=((IList)Read(branch,"rows"))[0];
                    spot=branch.transform.TransformPoint(new Vector3((float)Read(first,"x"),.04f,0));
                    break;
                case 3:
                    game=FindAnyObjectByType<Level3LaserRoom>();
                    spot=new Vector3(-4,1,-2);
                    break;
                case 4:
                    var gravityLab = FindAnyObjectByType<Level4LaserRoom>();
                    game = gravityLab;
                    gravityLab.LaunchBoard();
                    yield return new WaitForSeconds(1.5f);
                    spot=new Vector3(4,1,-2);
                    break;
                case 5:
                    game=FindAnyObjectByType<Facility>();
                    spot=((Transform[])Read(game,"rooms"))[1].TransformPoint(new Vector3(-4,.04f,-4));
                    break;
                default:
                    game=FindAnyObjectByType<Circuit>();
                    spot=pass%2==0?new Vector3(0,.04f,25):new Vector3(-8,.04f,30);
                    break;
            }
            var controller=(CharacterController)Read(game,"player");
            controller.enabled=false;
            controller.transform.position=spot;
            controller.enabled=true;
            Physics.SyncTransforms();
            float before=System.Convert.ToSingle(Read(game,"health"));
            float until=Time.realtimeSinceStartup+9;
            float after;
            do {
                yield return null;
                after=System.Convert.ToSingle(Read(game,"health"));
            } while(before-after<5 && Time.realtimeSinceStartup<until);
            string report="Pass "+(pass+1)+" level "+level+" HP "+before+" -> "+after;
            if(before-after>=5 && after>0){passed++;Debug.Log(report);}
            else Debug.LogError(report+" - verify trap at "+spot);
        }
        Debug.Log("Campaign checks: "+passed+"/24 partial damage checks passed.");
        SceneManager.LoadScene(0);
        Destroy(gameObject);
    }
}
#endif
