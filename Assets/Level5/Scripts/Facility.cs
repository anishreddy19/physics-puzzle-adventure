using UnityEngine;
using UnityEngine.SceneManagement;

// A single facility owns its session, including the independent chamber clocks.
public sealed partial class Facility : MonoBehaviour
{
    readonly string[] names = { "Magnet", "Optics", "Flood", "Momentum", "Reactor" };
    readonly string[] accents = { "Iris", "Apricot", "Teal", "Lime", "Amber" };
    readonly Transform[] rooms = new Transform[5];
    readonly Transform[] modules = new Transform[4];
    readonly bool[] solved = new bool[4], collected = new bool[4], installed = new bool[4];
    readonly float[] left = {120,120,120,120};
    CharacterController player;
    Camera eyes;
    float pitch, vertical, health = 100, escapeLeft = 45, nextDamage;
    int zone = -1;
    bool paused, emergency;
    string ending, hint="";
    Transform checkpointRoom;
    Vector3 checkpoint;
    Light overhead;
    AudioSource audioSource;
    AudioClip chime;
    float alarmAt;
    Vector3 Pos => player.transform.position;
    Vector3 Local(int i) => rooms[i].InverseTransformPoint(Pos);
    bool Near(Transform item,float reach=2.9f) => Vector3.Distance(Pos+Vector3.up*.8f,item.position)<reach;
    Material Palette(string name) => Resources.Load<Material>("Level5/Palette/"+name);

    Transform Part(Transform parent,string title,PrimitiveType type,Vector3 at,Vector3 size,string material,bool collides=true)
    {
        var go=GameObject.CreatePrimitive(type);
        go.name=title;
        go.transform.SetParent(parent,false);
        go.transform.localPosition=at;
        go.transform.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=Palette(material);
        go.GetComponent<Collider>().enabled=collides;
        return go.transform;
    }
    void Start()
    {
        for(int i=0;i<rooms.Length;i++) rooms[i]=GameObject.Find(names[i]).transform;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.77f,.8f,.83f);
        overhead=new GameObject("Facility lighting").AddComponent<Light>();
        overhead.type=LightType.Directional;
        overhead.intensity=1.2f;
        overhead.transform.rotation=Quaternion.Euler(52,-35,0);
        player=new GameObject("Technician").AddComponent<CharacterController>();
        player.gameObject.layer=2;
        player.height=1.8f; player.radius=.33f; player.center=Vector3.up*.9f;
        player.stepOffset=.35f;
        eyes=new GameObject("First person camera").AddComponent<Camera>();
        eyes.tag="MainCamera"; eyes.transform.SetParent(player.transform,false);
        eyes.transform.localPosition=Vector3.up*1.6f;eyes.nearClipPlane=.05f;
        eyes.gameObject.AddComponent<AudioListener>();
        audioSource=eyes.gameObject.AddComponent<AudioSource>();
        float[] samples=new float[6615];
        for(int i=0;i<samples.Length;i++)samples[i]=Mathf.Sin(i*.155f)*.12f*(1f-i/(float)samples.Length);
        chime=AudioClip.Create("Signal",samples.Length,1,22050,false);chime.SetData(samples,0);
        checkpointRoom=rooms[3];checkpoint=new Vector3(0,.1f,-8);
        Respawn();player.transform.rotation=rooms[3].rotation;
        FitCeilings();
        BuildPuzzles();
        for(int i=0;i<4;i++){
            var site=rooms[i];
            var at=new[]{new Vector3(0,1,8),new Vector3(4,1,7),new Vector3(0,3.95f,8),new Vector3(6,2.85f,2)}[i];
            modules[i]=Part(site,"Energy module",PrimitiveType.Cube,at,Vector3.one*.65f,accents[i],false);
        }
        for(int i=0;i<5;i++){
            string label=new[]{"01   MAGNETICS","02   OPTICS","03   HYDRAULICS","04   BALANCE","REACTOR"}[i];
            if(i==3) Sign(rooms[i],new Vector3(2,2.9f,4),label);
            else {
                var route=rooms[i].parent;
                Sign(route,new Vector3(0,3.05f,12.2f),label);
                Sign(rooms[i],new Vector3(0,3.7f,9),label);
            }
        }
        LockMouse(true);
    }
    void FitCeilings()
    {
        float[] widths={22,16,14,24,20},depths={24,22,22,24,28};
        for(int i=0;i<rooms.Length;i++){
            var room=rooms[i];
            float height=i==2?6.2f:5.1f;
            // Bevel the central ceiling to match the octagonal concourse.
            if(i==3){
                Part(room,"Central ceiling",PrimitiveType.Cube,Vector3.up*height,new Vector3(15,.25f,24),"Ceiling");
                for(int side=-1;side<=1;side+=2)
                    for(int n=0;n<9;n++)
                        Part(room,"Ceiling edge",PrimitiveType.Cube,new Vector3(side*(7.75f+.5f*n),height,0),new Vector3(.5f,.25f,23.5f-n),"Ceiling");
            }else{
                Part(room,"Ceiling",PrimitiveType.Cube,Vector3.up*height,new Vector3(widths[i],.25f,depths[i]),"Ceiling");
                float end=room.localPosition.z-depths[i]/2;
                Part(room.parent,"Corridor ceiling",PrimitiveType.Cube,new Vector3(0,3.75f,(12+end)/2),new Vector3(5,.25f,end-12),"Ceiling");
            }
            for(int side=-1;side<=1;side+=2)
                Part(room,"Inset light strip",PrimitiveType.Cube,new Vector3(side*widths[i]*.26f,height-.15f,0),new Vector3(.18f,.06f,depths[i]*.66f),"Porcelain",false);
        }
    }
    void Sign(Transform room,Vector3 pos,string title)
    {
        var t=new GameObject(title).AddComponent<TextMesh>();
        t.transform.SetParent(room,false);t.transform.localPosition=pos;
        t.text=title;t.fontSize=48;t.characterSize=.075f;t.anchor=TextAnchor.MiddleCenter;
        t.color=Color.white;
    }
    void LockMouse(bool value){Cursor.lockState=value?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!value;}
    void Respawn()
    {
        player.enabled=false;player.transform.position=checkpointRoom.TransformPoint(checkpoint);
        player.transform.rotation = checkpointRoom.rotation;
        pitch=0;
        eyes.transform.localRotation=Quaternion.identity;
        player.enabled=true;
        vertical=-1;
    }
    void Hurt(float amount)
    {
        if(Time.time<nextDamage)return;
        nextDamage=Time.time+.85f;health=Mathf.Max(0,health-amount);
        if(health<=0)Finish("Suit power depleted");
    }
    void Finish(string message){ending=message;LockMouse(false);}
    void Update()
    {
        if(ending!=null)
        {
            if (Input.GetKeyDown(KeyCode.R)) Restart();
            return;
        }
        if(Input.GetKeyDown(KeyCode.Escape)){paused=!paused;Time.timeScale=paused?0:1;LockMouse(!paused);}
        if(paused)return;
        player.transform.Rotate(0,Input.GetAxis("Mouse X")*2,0);
        pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*2,-85,85);
        eyes.transform.localRotation=Quaternion.Euler(pitch,0,0);
        Vector3 move=Vector3.ClampMagnitude(player.transform.right*Input.GetAxisRaw("Horizontal")+player.transform.forward*Input.GetAxisRaw("Vertical"),1);
        if(player.isGrounded&&vertical<0)vertical=-2;
        if(player.isGrounded&&Input.GetKeyDown(KeyCode.Space))vertical=7;
        vertical-=(emergency?Mathf.Lerp(6,11,(1+Mathf.Sin(Time.time))*.5f):20)*Time.deltaTime;
        var flags=player.Move((move*(Input.GetKey(KeyCode.LeftShift)?7:4.7f)+Vector3.up*vertical)*Time.deltaTime);
        if((flags&CollisionFlags.Above)!=0)vertical=Mathf.Min(vertical,0);
        if(Pos.y < -3){Hurt(12);Respawn();return;}
        zone=FindZone();
        if(zone==3){
            checkpointRoom=rooms[3];checkpoint=new Vector3(0,.1f,-8);
            if(Pos.y<-.8f){Hurt(10);Respawn();return;}
        }
        if(zone>=0&&zone<3){
            checkpointRoom=rooms[zone];checkpoint=new Vector3(0,.15f,-8);
        }
        if(zone>=0&&zone<4&&!collected[zone]){
            left[zone]-=Time.deltaTime;
            if(left[zone]<=0){Finish(names[zone]+" chamber timed out");return;}
        }
        hint="";
        TickPuzzles();
        if(ending!=null)return;
        for(int i=0;i<4;i++){
            if(collected[i])continue;
            modules[i].Rotate(Vector3.up,45*Time.deltaTime);
            if(!Near(modules[i],i==2?1.9f:2.6f))continue;
            if(!solved[i]){hint="Module locked  •  Complete this chamber";continue;}
            if(i==3&&Pos.y<1.8f){hint="Climb the green step and cross the balanced span";continue;}
            hint="E   Collect "+names[i]+" module";
            if(Input.GetKeyDown(KeyCode.E)){collected[i]=true; modules[i].gameObject.SetActive(false);audioSource.PlayOneShot(chime);}
        }
        ReactorTick();
    }
    int FindZone()
    {
        for(int i=0;i<5;i++){
            Vector3 p=Local(i);
            if(i==3){if(nearBalance())return 3;continue;}
            float d=i==0?12:i==4?14:11;
            if(Mathf.Abs(p.z)<d && Mathf.Abs(p.x)<(i==0?11:i==1?8:i==2?7:10))return i;
        }
        return -1;
    }
    bool nearBalance(){Vector3 p=Local(3);return Mathf.Abs(p.x)<7.5f&&Mathf.Abs(p.z-1)<4.5f;}
    void Restart(){Time.timeScale=1;SceneManager.LoadScene(gameObject.scene.name);}
    void OnDestroy(){Time.timeScale=1;LockMouse(false);}
    void OnGUI()
    {
        if(!player)return;
        if(ending!=null||paused){
            var rect=new Rect(Screen.width/2-165,Screen.height/2-60,330,120);
            GUI.Box(rect,paused?"Paused":ending);
            if(paused&&GUI.Button(new Rect(rect.x+25,rect.y+36,280,28),"Resume")){paused=false;Time.timeScale=1;LockMouse(true);}
            if(GUI.Button(new Rect(rect.x+25,rect.y+74,280,28),"Restart level"))Restart();
            return;
        }
        int count=System.Array.FindAll(collected,x=>x).Length;
        GUI.Box(new Rect(12,12,340,86),"QUANTUM REACTOR   /   "+(emergency?"EVACUATE":zone<0?"CONCOURSE":names[zone].ToUpperInvariant()));
        GUI.Label(new Rect(23,35,325,24),"Health "+Mathf.CeilToInt(health)+"     Modules "+count+"/4     "+(emergency?Mathf.CeilToInt(escapeLeft)+"s":zone>=0&&zone<4&&!collected[zone]?Mathf.CeilToInt(left[zone])+"s":""));
        GUI.Box(new Rect(23,64,150,12),"");var color=GUI.color;GUI.color=Color.green;
        GUI.DrawTexture(new Rect(25,66,146*health/100,8),Texture2D.whiteTexture);GUI.color=color;
        GUI.Label(new Rect(Screen.width/2-4,Screen.height/2-12,16,24),"+");
        string objective=emergency?"Cross the moving platform and jump through the teal exit":zone<0?"Follow a coloured corridor or solve Balance in the centre":new[]{"Guide the metal cube onto the violet plate  •  Q pull / R push / T reset","Turn mirrors with F to light the receiver","Operate the pump and ride a crate to the balcony","Release the ball, then balance the bridge","Bring four modules to the amber core"}[zone];
        if (zone>=0 && zone<4 && solved[zone] && !collected[zone] && hint.Length==0)
            objective="Chamber solved. Approach the floating module and press E.";
        if (!emergency && zone>=0 && zone<4 && collected[zone])
            objective = count==4 ? "All modules collected. Go to the reactor." : "Module collected. Return to the central hall.";
        GUI.Box(new Rect(10,Screen.height-78,Screen.width-20,32),hint.Length>0?hint:objective);
        GUI.Label(new Rect(18,Screen.height-42,Screen.width-30,28),"WASD move    Mouse look    Space jump    Shift sprint    E interact    Esc pause");
    }
}
