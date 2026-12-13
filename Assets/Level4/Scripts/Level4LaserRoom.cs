using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class Level4LaserRoom : MonoBehaviour
{
    class Mirror
    {
        public Transform panel;
        public Vector3 center;
        public int angle;
        public bool sliding, lockRequested;
        public Transform mark;
    }
    class Circuit
    {
        public Transform source, target;
        public Vector3 direction;
        public string color;
        public bool complete;
        public List<Mirror> mirrors = new List<Mirror>();
        public List<Transform> rays = new List<Transform>();
    }
    class Scanner
    {
        public Transform bar;
        public float z, phase;
        public bool rotating;
    }

    readonly List<Circuit> circuits = new List<Circuit>();
    readonly List<Scanner> scanners = new List<Scanner>();
    readonly Transform[] platforms = new Transform[3];
    readonly GameObject[] gates = new GameObject[8];
    readonly GameObject[] medicine = new GameObject[8];
    readonly string[] names = {"Sideways pull","Corner lift","Drop relay","Sliding relay",
        "Twin signals","Low gravity shaft","Upper gallery","Emergency override"};
    CharacterController player;
    Level4Movement movement;
    Transform eye, equipment;
    int room, health=100, checkpoint, deaths;
    bool open, finished;
    float elapsed, immuneUntil, messageUntil, escapeEnd;
    string message="", prompt="";
    float Origin => room * 36f;

    static Material Paint(string color) => Resources.Load<Material>("Level4/Palette/"+color);
    static void Colorize(Transform item,string color)
    {
        item.GetComponent<Renderer>().sharedMaterial=Paint(color);
    }
    Transform Block(string label, Vector3 position, Vector3 size, string color, bool solid=false)
    {
        var item=GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name=label;
        item.transform.SetParent(equipment,false);
        item.transform.position=position;
        item.transform.localScale=size;
        item.GetComponent<Collider>().enabled=solid;
        Colorize(item.transform,color);
        return item.transform;
    }

    void Start()
    {
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=Color.white*.78f;
        var sun=new GameObject("Soft light").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(55,-32,0);
        sun.intensity=1.1f;
        var actor=new GameObject("Player");
        actor.SetActive(false);
        actor.layer=2;
        player=actor.AddComponent<CharacterController>();
        player.height=1.8f;
        player.radius=.32f;
        player.stepOffset=.38f;
        eye=new GameObject("Main Camera").transform;
        eye.SetParent(actor.transform,false);
        eye.localPosition=Vector3.up*.62f;
        eye.tag="MainCamera";
        eye.gameObject.AddComponent<Camera>().nearClipPlane=.04f;
        eye.gameObject.AddComponent<AudioListener>();
        movement=actor.AddComponent<Level4Movement>();
        movement.SetCamera(eye);
        actor.transform.position=new Vector3(0,1,-8.8f);
        actor.SetActive(true);
        for(int i=0;i<8;i++)
        {
            gates[i]=GameObject.Find("Gate "+i);
            if(i%2==1) medicine[i]=GameObject.Find("Med "+i);
        }
        for(int i=0;i<3;i++) platforms[i]=GameObject.Find("Shuttle "+i).transform;
        Enter(0);
    }

    Vector3 Point(float x,float z,float height=1) => new Vector3(x,height,Origin+z);
    // The first and last points are the source and receiver. Each bend is a mirror.
    void Route(string color, bool movingLast, params Vector3[] points)
    {
        var circuit=new Circuit();
        circuits.Add(circuit);
        circuit.color=color;
        circuit.direction=(points[1]-points[0]).normalized;
        circuit.source=Block("Emitter",points[0],new Vector3(.44f,.58f,.58f),color,true);
        circuit.target=Block("Receiver",points[points.Length-1],Vector3.one*.9f,
            circuits.Count==1 && room<4?"Amber":color,true);
        Block("Receiver base",circuit.target.position-Vector3.up*.74f,new Vector3(1,.52f,1),"Slate");
        for(int i=1;i<points.Length-1;i++)
        {
            var mirror=new Mirror();
            circuit.mirrors.Add(mirror);
            mirror.center=points[i];
            mirror.panel=Block("Mirror "+i,points[i],new Vector3(1.6f,1.6f,.08f),"Teal",true);
            mirror.sliding=movingLast && i==points.Length-2;
            if(mirror.sliding)
            {
                Physics.IgnoreCollision(player, mirror.panel.GetComponent<Collider>());
                Block("Travel rail",points[i]-Vector3.up*.94f,new Vector3(4,.1f,.36f),"Iris");
                mirror.mark=Block("Lock mark",points[i]+Vector3.up*1.12f,new Vector3(.55f,.3f,.55f),"Lime",true);
                Physics.IgnoreCollision(player, mirror.mark.GetComponent<Collider>());
            }
            else Block("Pivot",points[i]-Vector3.up*.91f,new Vector3(1,.18f,1),"Ceiling");
            mirror.angle=room==0?0:Random.Range(0,12)*15;
            // Start away from the solution, including reflected routes from the right.
            if(mirror.angle==45 || mirror.angle==135 || mirror.angle==30 ||
               mirror.angle==120 || mirror.angle==150) mirror.angle=0;
            Rotate(mirror);
        }
        for(int i=1;i<points.Length;i++)
            circuit.rays.Add(Block("Beam",points[0],Vector3.one*.05f,color));
    }
    static void Rotate(Mirror mirror)
    {
        mirror.panel.rotation=Quaternion.Euler(0,-mirror.angle,0);
    }
    void Enter(int index)
    {
        if(equipment!=null)
        {
            equipment.gameObject.SetActive(false);
            Destroy(equipment.gameObject);
        }
        equipment=new GameObject("Active chamber equipment").transform;
        circuits.Clear();
        scanners.Clear();
        room=index;
        open=false;
        escapeEnd=0;
        if(room%2==0 || room==7)
        {
            checkpoint=room;
            Say("Checkpoint saved   /   "+names[room]);
        }
        BuildBoard();
        switch(room)
        {
            case 0: Route("Apricot",false,Point(7,-2),Point(0,-2),Point(0,5)); break;
            case 1: Route("Apricot",false,Point(-7,-4),Point(-3,-4),Point(1.04145f,3),Point(6,3)); break;
            case 2: Route("Apricot",false,Point(7,-4),Point(2,-4),Point(2,3),Point(-4,3),Point(-4,-2)); break;
            case 3: Route("Apricot",true,Point(7,-3),Point(2,-3),Point(-1.4641f,3),Point(-6,3)); break;
            case 5: AddScanner(0,true); break;
            case 4:
                Route("Amber",false,Point(-7,-7),Point(-3,-7),Point(-3,-2),Point(4,-2));
                Route("Iris",false,Point(7,2),Point(3,2),Point(.11325f,7),Point(-4,7));
                break;
            case 6:
                Route("Amber",false,Point(-7,-7),Point(-3,-7),Point(-3,-2),Point(4,-2));
                Route("Iris",false,Point(7,2,3.4f),Point(2,2,3.4f),Point(4.88675f,7,3.4f),Point(-4,7,3.4f));
                break;
            case 7:
                Route("Amber",false,Point(-7,-7),Point(-5.6f,-7),Point(-2.71325f,-2),Point(4,-2));
                Route("Iris",true,Point(7,2,3.4f),Point(3,2,3.4f),Point(.11325f,7,3.4f),Point(-5,7,3.4f));
                break;
        }
        for(int i=0;i<2+room/3;i++) AddScanner(14.8f+i*2.35f,false);
        Physics.SyncTransforms();
    }

    void AddScanner(float offset,bool rotating)
    {
        var trap=new Scanner{z=Origin+offset,phase=offset,rotating=rotating};
        trap.bar=Block("Scanner",Point(0,offset),new Vector3(rotating?12:4.9f,.09f,.09f),"Apricot");
        scanners.Add(trap);
    }

    void Interact()
    {
        prompt="";
        if(Cursor.lockState!=CursorLockMode.Locked || open) return;
        // Keep a thin mirror selectable when the player sees its edge.
        if (!Physics.SphereCast(eye.position, .13f, eye.forward, out var hit, 4.5f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
        foreach(var circuit in circuits)
        {
            if(circuit.complete)continue;
            foreach(var mirror in circuit.mirrors)
            {
                if(hit.transform!=mirror.panel && hit.transform!=mirror.mark)continue;
                if(mirror.sliding)
                {
                    if(Input.GetKeyDown(KeyCode.E)) mirror.lockRequested=true;
                    prompt=mirror.lockRequested?"Lock armed. Waiting for centre.":"E   Lock mirror on next pass";
                    return;
                }
                int turn=Input.GetKeyDown(KeyCode.E)?15:Input.GetKeyDown(KeyCode.Q)?-15:0;
                if(turn!=0)
                {
                    mirror.angle=(mirror.angle+turn+180)%180;
                    Rotate(mirror);
                }
                prompt=mirror.panel.name+"    "+mirror.angle+" degrees     E  +15     Q  -15";
                return;
            }
        }
    }
    // Test the whole beam against the player, including boots and head.
    bool Touching(Vector3 from,Vector3 to)
    {
        Vector3 delta=to-from;
        float amount=Mathf.Clamp01(Vector3.Dot(player.transform.position-from,delta)/Mathf.Max(.0001f,delta.sqrMagnitude));
        Vector3 point = from + amount * delta;
        Vector3 axis = player.bounds.center;
        axis.y = Mathf.Clamp(point.y,player.bounds.min.y+player.radius,player.bounds.max.y-player.radius);
        float reach = player.radius + .045f;
        return (point-axis).sqrMagnitude <= reach*reach;
    }
    bool Trace(Circuit circuit)
    {
        Vector3 direction=circuit.direction;
        Vector3 start=circuit.source.position+direction*.26f;
        bool touched=false;
        foreach(var ray in circuit.rays)ray.gameObject.SetActive(false);
        for(int i=0;i<circuit.rays.Count;i++)
        {
            if(!Physics.Raycast(start,direction,out var hit,40,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))break;
            var ray=circuit.rays[i];
            ray.gameObject.SetActive(true);
            ray.position=(start+hit.point)/2;
            ray.rotation=Quaternion.LookRotation(direction);
            ray.localScale=new Vector3(.075f,.075f,hit.distance);
            touched|=Touching(start,hit.point);
            if(i==circuit.mirrors.Count)
            {
                if(hit.transform!=circuit.target)break;
                circuit.complete=true;
                Colorize(circuit.target,"Lime");
                foreach(var segment in circuit.rays)Colorize(segment,"Lime");
                Say("Connected   /   Green beams are safe");
                return false;
            }
            var mirror=circuit.mirrors[i];
            if(hit.transform!=mirror.panel || mirror.sliding)break;
            direction=Vector3.Reflect(direction,hit.normal);
            start=hit.point+direction*.01f;
        }
        return touched;
    }
    void Say(string value)
    {
        message=value;
        messageUntil=Time.time+1.8f;
    }
    void MovePlatforms()
    {
        foreach(var platform in platforms)
        {
            Vector3 previous=platform.position;
            Vector3 local=player.transform.position-previous;
            bool riding=Mathf.Abs(local.x)<1.65f && Mathf.Abs(local.z)<1.28f &&
                Mathf.Abs(local.y-1.06f)<.15f && player.isGrounded;
            var next=previous;
            next.x=1.45f*Mathf.Sin(elapsed*1.1f+previous.z*.45f);
            platform.position=next;
            if(riding)
            {
                Physics.SyncTransforms();
                player.Move(next-previous+Vector3.down*.01f);
            }
        }
    }
    bool Scan()
    {
        bool touched=false;
        foreach(var trap in scanners)
        {
            var bar=trap.bar;
            float height=trap.rotating?.48f:1.22f+1.08f*Mathf.Sin(elapsed*2+trap.phase);
            bar.position=new Vector3(0,height,trap.z);
            if(trap.rotating)bar.rotation=Quaternion.Euler(0,elapsed*55,0);
            Vector3 half=bar.right*bar.localScale.x*.5f;
            touched|=Touching(bar.position-half,bar.position+half);
        }
        return touched;
    }
    void Respawn(string reason)
    {
        deaths++;
        health=100;
        immuneUntil=Time.time+2;
        for(int i=checkpoint;i<8;i++)
        {
            gates[i].SetActive(true);
            if (medicine[i]) medicine[i].SetActive(true);
        }
        player.enabled=false;
        player.transform.SetPositionAndRotation(new Vector3(0,1,36*checkpoint-8.8f),Quaternion.identity);
        movement.ResetMotion();
        player.enabled=true;
        Enter(checkpoint);
        Say(reason+"   /   Back at chamber "+(checkpoint+1));
    }
    void LateUpdate()
    {
        if(Input.GetKeyDown(KeyCode.R)){SceneManager.LoadScene(gameObject.scene.name);return;}
        if(finished)return;
        elapsed+=Time.deltaTime;
        if(room==5 && boardPowered) MovePlatforms();
        float offset=1.65f*Mathf.Sin(elapsed*1.35f);
        foreach(var circuit in circuits)
            foreach(var mirror in circuit.mirrors)
                if(mirror.sliding)
                {
                    float previous=mirror.panel.position.x-mirror.center.x;
                    // A slow frame can skip the entire alignment window.
                    if(mirror.lockRequested && (Mathf.Abs(offset)<.58f || previous*offset<=0))
                    {
                        mirror.sliding=false;
                        mirror.panel.position=mirror.center;
                        Say("Locked. Rotate with E or Q.");
                    }
                    else mirror.panel.position=mirror.center+Vector3.right*offset;
                }
        Physics.SyncTransforms();
        if (boardPowered) Interact();
        else HandleBoard();
        Physics.SyncTransforms();
        bool damage=Scan();
        float z=player.transform.position.z-Origin;
        if(!open && boardPowered)
        {
            bool ready=room!=5 || z>6 && player.isGrounded;
            foreach(var circuit in circuits)
            {
                if(!circuit.complete)damage|=Trace(circuit);
                ready&=circuit.complete;
            }
            if(ready)
            {
                gates[room].SetActive(false);
                open=true;
                prompt="";
                Say("Gate open   /   Follow the green stripe");
            }
        }
        if(player.transform.position.y<-.8f)
        {
            Respawn("Fell into the shaft");
            return;
        }
        if(damage && Time.time>=immuneUntil)
        {
            health-=25;
            Say("Beam hit   /   -25 HP");
            immuneUntil=Time.time+1.25f;
            if(health<=0){Respawn("Health depleted");return;}
        }
        if(!open)return;
        var pad=medicine[room];
        if(pad!=null && pad.activeSelf && health<100 &&
            Vector3.Distance(pad.transform.position,player.transform.position)<1.45f)
        {
            health=100;
            pad.SetActive(false);
            Say("Health restored");
        }
        if(room==7)
        {
            if(escapeEnd==0 && z>10)escapeEnd=elapsed+10;
            if(escapeEnd>0 && elapsed>=escapeEnd){Respawn("Escape time expired");return;}
            if(z>=24)
            {
                { finished=true; CampaignProgress.Complete(); }
                movement.enabled=false;
                Cursor.lockState=CursorLockMode.None;
                Cursor.visible=true;
            }
        }
        else if(z>26.6f)
        {
            gates[room].SetActive(true);
            Enter(room+1);
        }
    }

    string MirrorHint(Circuit route)
    {
        Vector3 incoming=route.direction;
        for(int i=0;i<route.mirrors.Count;i++)
        {
            var mirror=route.mirrors[i];
            if(mirror.sliding)return mirror.lockRequested?"Lock armed. Waiting for centre.":"Aim at the green mark and tap E once.";
            Vector3 next=i+1<route.mirrors.Count ? route.mirrors[i+1].center : route.target.position;
            Vector3 outgoing=(next-mirror.center).normalized;
            Vector3 tangent=incoming+outgoing;
            int angle=(Mathf.RoundToInt(Mathf.Atan2(tangent.z,tangent.x)*Mathf.Rad2Deg)+180)%180;
            if(angle!=mirror.angle)return route.color+" beam   /   Mirror "+(i+1)+"   /   Set to "+angle+" degrees";
            incoming=outgoing;
        }
        return "Check the path to the receiver.";
    }

    string Objective()
    {
        if(open)
        {
            if(room==7)return escapeEnd>0?"Reach the green finish strip!":"Cross the gate to start the 10-second escape";
            return "Jump low beams or walk under high ones. Continue to the next room.";
        }
        if(!boardPowered) return "Stand on the violet pad to your right and face the gravity board.";
        if(room==5)return "Low gravity! Jump across all three violet platforms. Avoid the rotating beam.";
        foreach(var circuit in circuits)
            foreach(var mirror in circuit.mirrors)
                if(mirror.sliding)return mirror.lockRequested?"Lock armed. Waiting for centre.":"Aim at the green mark or sliding mirror and tap E once.";
        if(room>=4)return "Connect amber and violet to matching blocks."+(room>=6?" Climb the stairs for violet.":"");
        return "Follow the beam from mirror to mirror until it reaches the gold block.";
    }
    void OnGUI()
    {
        float w=Screen.width,h=Screen.height;
        GUI.Box(new Rect(12,12,326,76),"04    GRAVITY + LASERS      /      "+(room+1)+" of 8");
        GUI.Label(new Rect(25,34,306,22),names[room]+"     |     "+elapsed.ToString("0.0")+" s     |     HP "+health);
        GUI.color=Time.time<immuneUntil?Color.red:new Color(.22f,.84f,.7f);
        GUI.DrawTexture(new Rect(25,63,3*health,8),Texture2D.whiteTexture);
        GUI.color=Color.white;
        if(finished)
        {
            GUI.Box(new Rect(w/2-160,h/2-44,320,88),"LABORATORY CLEARED\n"+elapsed.ToString("0.0")+" seconds    /    "+deaths+" restarts\nR   Play again");
            return;
        }
        if(escapeEnd>0)GUI.Box(new Rect(w-174,14,160,36),"ESCAPE    "+(escapeEnd-elapsed).ToString("0.0")+" s");
        if(Time.time<immuneUntil && health<100)
        {
            GUI.color=new Color(1,.24f,.1f,.75f);
            GUI.DrawTexture(new Rect(0,0,w,6),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0,h-6,w,6),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        GUI.Label(new Rect(w/2-4,h/2-11,22,22),"+");
        string hint=Objective();
        if(Time.time<messageUntil)hint=message;
        if(prompt.Length>0 && Time.time>=messageUntil)hint=prompt;
        if (!open && circuits.Count>0 && boardPowered)
        {
            int connected=circuits[0].complete ? 1 : 0;
            if(circuits.Count>1 && circuits[1].complete)connected++;
            GUI.Box(new Rect(12,94,210,28),"Circuits   "+connected+" / "+circuits.Count+"     H   Hint");
            if (Input.GetKey(KeyCode.H))
            {
                var route=circuits.Find(c=>!c.complete);
                if(route!=null)hint=MirrorHint(route);
            }
        }
        if(!boardPowered && AtBoard()) DrawBoardControls();
        GUI.Box(new Rect(6,h-60,w-12,54),hint+"\nWASD   Move     Space   Jump     E / Q   Rotate     R   Restart     Esc   Mouse");
    }
    // Each grid starts at the bottom left. Indices increase rightwards, then upwards.
    static readonly int[] Goals = {4,24,8,9,23,23,24,19};
    static readonly int[][] Stops = {
        new int[] {},
        new int[] {5},
        new int[] {24,3,1},
        new int[] {2,4,19,16},
        new int[] {2,11,22,12,21},
        new int[] {10,14,22,4,13,8},
        new int[] {5,2,17,16,19,21},
        new int[] {20,15,18,17,10,13,6,14}
    };
    static readonly int[] Deltas = {1,5,-1,-5};
    static readonly string[] Directions = {"RIGHT","UP","LEFT","DOWN"};
    Rigidbody cell;
    Transform socket;
    bool boardPowered, inMotion;
    int square, destination, direction;
    Vector3 pull;
    float blockedUntil;

    Vector3 GridPosition(int index)
    {
        return Point(8.04f,-5.54f-.88f*(index%5),.84f+.88f*(index/5));
    }

    void BuildBoard()
    {
        movement.GravityScale=1;
        boardPowered=false;
        inMotion=false;
        blockedUntil=0;
        direction=0;
        square=0;
        for(int i=0;i<25;i++)
        {
            Vector3 center=GridPosition(i);
            if(System.Array.IndexOf(Stops[room],i)>=0)
                Block("Stop",center,new Vector3(.68f,.83f,.83f),"Porcelain");
            else
            {
                bool goal=i==Goals[room];
                Transform tile=Block(goal?"Socket":"Tile",center+Vector3.right*.36f,
                    new Vector3(.06f,.81f,.81f),goal?"Lime":"Ceiling");
                if(goal)socket=tile;
            }
        }
        cell=Block("Gravity cube",GridPosition(0),Vector3.one*.64f,"Amber",true).gameObject.AddComponent<Rigidbody>();
        cell.useGravity=false;
        cell.isKinematic=true;
        cell.GetComponent<BoxCollider>().isTrigger=true;
        cell.constraints=RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionX;
    }

    bool AtBoard()
    {
        Vector3 pos=player.transform.position;
        return Mathf.Abs(pos.x-5.3f)<1.35f && Mathf.Abs(pos.z-Origin+7.3f)<1.35f;
    }

    int Slide(int start,int delta)
    {
        int end=start;
        while(true)
        {
            int next=end+delta;
            if(next<0 || next>=25 || (delta==1 && end%5==4) || (delta==-1 && end%5==0))
                return end;
            if(System.Array.IndexOf(Stops[room],next)>=0)return end;
            end=next;
        }
    }

    void HandleBoard()
    {
        prompt="";
        if(!AtBoard() || Cursor.lockState!=CursorLockMode.Locked)return;
        if(eye.forward.x<.55f)
        {
            prompt="Turn toward the amber cube on the wall";
            return;
        }
        prompt="Slide the amber cube until it stops on green. White blocks stop it.";
        if(inMotion)return;
        if(Input.GetKeyDown(KeyCode.F))
        {
            cell.position=GridPosition(0);
            square=direction=0;
            blockedUntil=0;
            return;
        }
        if(Input.GetKeyDown(KeyCode.Q))
        {
            direction=(direction+1)%4;
            blockedUntil=0;
        }
        if(!Input.GetKeyDown(KeyCode.E))return;
        LaunchBoard();
    }

    internal void LaunchBoard()
    {
        if (boardPowered || inMotion) return;
        destination=Slide(square,Deltas[direction]);
        if(square==destination)
        {
            blockedUntil=Time.time+1.2f;
            return;
        }
        pull=(GridPosition(destination)-cell.position).normalized;
        cell.isKinematic=false;
        cell.WakeUp();
        inMotion=true;
    }

    void FixedUpdate()
    {
        if(!inMotion)return;
        const float acceleration=9.81f;
        float dt=Time.fixedDeltaTime;
        Vector3 target=GridPosition(destination);
        float step=(Vector3.Dot(cell.linearVelocity,pull)+acceleration*dt)*dt;
        if(Vector3.Dot(target-cell.position,pull)>step)
        {
            cell.AddForce(pull*acceleration,ForceMode.Acceleration);
            return;
        }
        cell.linearVelocity=Vector3.zero;
        cell.isKinematic=true;
        cell.position=target;
        square=destination;
        inMotion=false;
        if(square!=Goals[room])return;
        boardPowered=true;
        prompt="";
        Colorize(cell.transform,"Lime");
        Colorize(socket,"Teal");
        if(room==5)
        {
            movement.GravityScale=.76f;
            Say("Low gravity online. Jump across the violet platforms.");
        }
        else Say("Power online. Turn the teal mirrors with E and Q.");
    }

    string NextSlide()
    {
        var queue=new Queue<int>();
        int[] first=new int[25];
        System.Array.Fill(first,-1);
        first[square]=4;
        queue.Enqueue(square);
        while(queue.Count>0)
        {
            int from=queue.Dequeue();
            for(int i=0;i<Deltas.Length;i++)
            {
                int to=Slide(from,Deltas[i]);
                if(first[to]>=0)continue;
                first[to]=from==square?i:first[from];
                if(to==Goals[room])return Directions[first[to]];
                queue.Enqueue(to);
            }
        }
        return "Reset with F";
    }

    void DrawBoardControls()
    {
        string status=Time.time<blockedUntil?"Blocked. Change direction.":"Gravity   "+Directions[direction];
        if(inMotion) status="Sliding "+Directions[direction];
        else if(Input.GetKey(KeyCode.H))status="Try "+NextSlide();
        GUI.Box(new Rect(Screen.width/2-177,96,354,52),status+"\nQ   Direction      E   Launch      F   Reset     H   Hint");
    }
}

