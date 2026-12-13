using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public sealed class DeliveryHatch : MonoBehaviour
{
    public DeliverySlot[] slots;
    public Transform hatch;
    public static DeliveryHatch Run {get; private set;}
    public float Gravity {get;private set;}=16;
    public float Jump {get;private set;}=2;
    public float Speed {get;private set;}=1;
    public bool Finished => result != null;
    private CharacterController player;
    private Vector3 openPosition;
    private int currentBranch;
    private readonly Vector3[] safe = new Vector3[4];
    private float health = 100f;
    private readonly float[] branchHealth = { 100f, 100f, 100f, 100f };
    private readonly float[] nextBranchHit = new float[4];
    private string result,zone="Hub";
    private bool unlocked;
    void Awake(){Run=this;player=FindFirstObjectByType<CharacterController>();openPosition=hatch.position+new Vector3(3.4f,.55f,0);for(int i=0;i<safe.Length;i++) safe[i]=player.transform.position;}
    public void Timeout(){if(!Finished)result="Time expired";}
    private void EnterBranch(int number)
    {
        if (number == currentBranch) return;
        currentBranch = number;
        if (number == 0) return;
        int index = number - 1;
        branchHealth[index] = 100f;
        nextBranchHit[index] = 0f;
    }
    void Update()
    {
        if(Finished)
        {
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            if(Input.GetKeyDown(KeyCode.R)) Restart();
            return;
        }
        bool inBranch = false;
        Gravity=16;Jump=unlocked?9:2;Speed=1;zone="Hub";
        Vector3 pos=player.transform.position;
        foreach(var route in TurnRoomLayout.Routes)
        {
            var p=route.transform.InverseTransformPoint(pos);
            if(p.x<5 || Mathf.Abs(p.z)>15 || Mathf.Abs(p.z)>p.x*.65f)continue;
            inBranch = true;
            EnterBranch(route.Number);
            int branch = currentBranch - 1;
            health = branchHealth[branch];
            bool low=route.Low(p.x);
            Gravity=low?7:route.Number==3?34:route.Number==2?25:16;
            Jump=route.Number==1?3f:low?4.2f:route.Number==3?1.15f:route.Number==2?1.45f:2.2f;
            zone="Branch "+route.Number+"  |  "+(low?"Low gravity":route.Number==3?"Extreme gravity":route.Number==2?"High gravity":"Normal gravity");
            if(route.Number==3){Speed=.62f;health-=Time.deltaTime*.45f;}
            float roomX=route.transform.InverseTransformPoint(route.Spawn).x;
            if (Mathf.Abs(p.x - roomX) < 7f)
                zone = route.RoomEntrance + "  |  Branch " + route.Number;
            if (Time.time >= nextBranchHit[branch] && route.HitsWall(p))
            {
                health -= route.FireBranch ? 9 : 12;
                nextBranchHit[branch] = Time.time + .65f;
            }
            if(p.y < -1.4f && Mathf.Abs(p.x-roomX)>4)
            {
                health -= 15;
                player.enabled = false;
                player.transform.position = safe[branch] + Vector3.up * .12f;
                player.enabled = true;
                if(player.TryGetComponent(out FirstPersonMovement movement)) movement.ResetFall();
                nextBranchHit[branch] = Time.time + 1f;
            }
            else if(player.isGrounded && p.y>=-.15f && Mathf.Abs(p.z)<2.6f && Mathf.Abs(p.x-roomX)>4)
            {
                Vector3 groundProbe = pos + Vector3.up * .4f;
                if (Physics.Raycast(groundProbe, Vector3.down, out RaycastHit hit, 1f)
                    && hit.collider.name == "Floor" && hit.transform.parent == route.transform
                    && !route.HitsWall(p))
                {
                    var floor = hit.transform;
                    Vector3 local = floor.InverseTransformPoint(hit.point);
                    float limit = Mathf.Max(0, .5f - .65f / floor.lossyScale.x);
                    local.x = Mathf.Clamp(local.x, -limit, limit);
                    safe[branch] = floor.TransformPoint(local);
                }
            }
            branchHealth[branch] = Mathf.Max(0f, health);
            break;
        }
        if(!inBranch) EnterBranch(0);
        if(health<=0){health=0;result="Health depleted";return;}
        if(!unlocked){unlocked=true;foreach(var slot in slots)unlocked &= slot.IsDelivered;}
        if(unlocked){hatch.position=Vector3.MoveTowards(hatch.position,openPosition,3*Time.deltaTime);
            if(pos.y>6.6f && Mathf.Abs(pos.x)<1.6f && Mathf.Abs(pos.z)<1.6f){ result="Level 2 complete"; CampaignProgress.Complete(); }}
    }
    void Restart()=>SceneManager.LoadScene(gameObject.scene.name);
    void OnGUI()
    {
        GUI.Box(new Rect(20,98,240,26),zone);
        if (currentBranch == 0)
        {
            for(int i=0; i<branchHealth.Length; i++)
            {
                float y = 130 + i * 26;
                GUI.Box(new Rect(20, y, 240, 24), "");
                GUI.color = new Color(.15f,.72f,.54f);
                GUI.DrawTexture(new Rect(23,y+3,234*branchHealth[i]/100,18),Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(30,y,200,24), $"Branch {i+1}    {Mathf.CeilToInt(branchHealth[i])} HP");
            }
        }
        else
        {
            GUI.Box(new Rect(20,130,240,26),"");
            GUI.color = new Color(.15f,.72f,.54f);
            GUI.DrawTexture(new Rect(23,133,234*health/100,20),Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(30,131,205,24), $"Branch {currentBranch}    {Mathf.CeilToInt(health)} HP");
        }
        if(unlocked)GUI.Box(new Rect(20,currentBranch==0?238:162,290,28),"Hatch open — jump through the hub ceiling");
        if(Finished){var rect=new Rect(Screen.width/2-130,Screen.height/2-40,260,80);GUI.Box(rect,result);
            if(GUI.Button(new Rect(rect.x+50,rect.y+35,160,32),"Restart level (R)"))Restart();}
    }
    void OnDestroy(){if(Run==this)Run=null;}
}

