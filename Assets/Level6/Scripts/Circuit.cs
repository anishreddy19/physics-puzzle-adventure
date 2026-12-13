using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public sealed class Circuit : MonoBehaviour
{
    [SerializeField] float bridgeHold = 5f;
    [SerializeField] float gateSafeTime = 3.6f;
    [SerializeField] float platformTravel = 2.6f;
    CharacterController player;
    Level6Movement movement;
    AudioSource sound;
    AudioClip signal;
    Material slate, trim, amber, teal, iris, green, danger, white;
    Transform liftControl, pushControl, releaseHandle;
    Transform battery, socket, supply, lockLever, bridge, rotor, cell, freightDoor;
    Transform lift, counter, crate, carriageA, carriageB, gateLamp, bridgeLamp, fan;
    Transform[] lamps = new Transform[3];
    Rigidbody cellBody, crateBody;
    bool carrying, motor, connected, seated, powered, airflow, sideways, restored, loaded, riding, raised, won;
    float powerTime, gateTime, rideTime, health = 100, nextShock, noticeUntil;
    int checkpoint;
    string prompt, notice;
    Vector3 Feet => player.transform.position;
    bool Use => Cursor.lockState == CursorLockMode.Locked && Input.GetKeyDown(KeyCode.E);
    Material Paint(string name) => Resources.Load<Material>("Level6/Palette/" + name);

    Transform Block(string title, Vector3 location, Vector3 size, Material color, bool solid = true, PrimitiveType kind = PrimitiveType.Cube)
    {
        var part = GameObject.CreatePrimitive(kind);
        part.name = title;
        part.transform.SetParent(transform);
        part.transform.position = location;
        part.transform.localScale = size;
        part.GetComponent<Collider>().enabled = solid;
        Tint(part.transform, color);
        return part.transform;
    }

    void Tint(Transform part, Material color)
    {
        part.GetComponent<Renderer>().sharedMaterial = color;
    }

    void Label(string words, Vector3 at, float yaw = 0)
    {
        var text = new GameObject(words).AddComponent<TextMesh>();
        text.transform.SetParent(transform);
        text.transform.SetPositionAndRotation(at, Quaternion.Euler(0,yaw,0));
        text.characterSize = .062f;
        text.fontSize = 54;
        text.anchor = TextAnchor.MiddleCenter;
        text.text = words;
    }

    Transform Lever(string title, float x, float z, Material paint)
    {
        Block(title + " pedestal",new Vector3(x,.51f,z),new Vector3(1,1.02f,1),trim);
        var handle = Block(title,new Vector3(x,1.34f,z),new Vector3(.19f,.74f,.19f),paint,false);
        handle.rotation = Quaternion.Euler(0,0,25);
        Label(title,new Vector3(x,2.12f,z));
        return handle;
    }

    void Start()
    {
        slate=Paint("Slate");
        trim=Paint("Ceiling");
        amber=Paint("Amber");
        teal=Paint("Teal");
        iris=Paint("Iris");
        green=Paint("Lime");
        danger=Paint("Apricot");
        white=Paint("Porcelain");
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.76f,.79f,.83f);
        var sun=new GameObject("Soft lighting").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(48,-30,0);
        sun.intensity=1.2f;
        var actor=new GameObject("Technician");
        actor.SetActive(false);
        actor.transform.position=new Vector3(0,.08f,-10);
        player=actor.AddComponent<CharacterController>();
        player.height=1.8f;
        player.center=Vector3.up*.9f;
        player.radius=.32f;
        player.stepOffset=.33f;
        var camera=new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag="MainCamera";
        camera.transform.SetParent(actor.transform,false);
        camera.transform.localPosition=Vector3.up*1.6f;
        camera.nearClipPlane=.05f;
        camera.gameObject.AddComponent<AudioListener>();
        movement=actor.AddComponent<Level6Movement>();
        movement.SetView(camera.transform);
        actor.SetActive(true);
        sound=actor.AddComponent<AudioSource>();
        float[] samples=new float[22050];
        for(int i=0;i<samples.Length;i++){
            float t=i/22050f;
            samples[i]=.12f*Mathf.Sin(2*Mathf.PI*(180*t+230*t*t))*Mathf.Sin(Mathf.PI*t);
        }
        signal=AudioClip.Create("Motor winding up",samples.Length,1,22050,false);
        signal.SetData(samples,0);
        Ceiling(0,0,14,14,4.6f);
        Ceiling(0,-10,5,6,4.6f);
        Ceiling(-10,0,6,4,4.6f);
        Ceiling(-21,0,16,16,4.6f);
        Ceiling(0,13,5,12,4.6f);
        Ceiling(0,29,20,20,4.6f);
        Ceiling(10,0,6,4,4.6f);
        Ceiling(21,0,16,16,10);
        Ceiling(40.5f,0,23,4,9);
        BuildMachines();
        BuildWing();
        ResetCell();
        ResetCrate();
    }

    void Ceiling(float x, float z, float width, float depth, float height)
    {
        Block("Ceiling",new Vector3(x,height+.1f,z),new Vector3(width,.2f,depth),trim);
        foreach (int side in new[]{-1,1})
            Block("Strip light",new Vector3(x+side*width*.28f,height-.03f,z),
                new Vector3(.2f,.06f,depth*.74f),white,false);
    }

    void BuildMachines()
    {
        Label("CONTROL HUB",new Vector3(0,2.45f,0));
        Label("SWITCHING YARD",new Vector3(-7,2.8f,0),-90);
        Label("FREIGHT SHAFT",new Vector3(7,2.8f,0),90);
        Label("TURBINE HALL",new Vector3(0,3,19));
        Label("RELAY WING",new Vector3(50,7.5f,0),90);
        for(int i=0;i<3;i++)
            lamps[i]=Block("Power indicator",new Vector3(i-1,1.23f,0),Vector3.one*.48f,slate,false,PrimitiveType.Sphere);
        battery=Block("Battery",new Vector3(-24,1.05f,-3),Vector3.one*.88f,amber,false);
        socket=Block("Battery socket",new Vector3(-21,.32f,3),new Vector3(1.45f,.64f,1.45f),slate);
        Label("LOCK SOCKET",new Vector3(-21,2.1f,3));
        supply=Lever("SUPPLY",-17,3,amber);
        lockLever=Lever("LOCK",-25,3,amber);
        bridge=Block("Retractable span",new Vector3(0,-.19f,13),new Vector3(4,.36f,12),trim);
        bridge.gameObject.SetActive(false);
        bridgeLamp=Block("Bridge status",new Vector3(0,2.9f,7),new Vector3(4,.18f,.18f),slate,false);
        gateLamp=Block("Gate status",new Vector3(0,3.6f,25),new Vector3(4.8f,.2f,.25f),slate,false);
        rotor=Block("Gate rotor",new Vector3(0,1.55f,25),new Vector3(4.7f,.26f,.34f),danger,false);
        fan=Block("Exposed impeller",new Vector3(-8,1.3f,30),new Vector3(2.5f,.25f,.4f),danger,false);
        liftControl=Lever("A   LIFT",-5,31,teal);
        pushControl=Lever("B   PUSH",3,31,teal);
        Lever("RESET",-1,31,amber);
        cell=Block("Power cell",new Vector3(-6,1.2f,35),Vector3.one*.86f,teal);
        cellBody=cell.gameObject.AddComponent<Rigidbody>();
        cellBody.constraints=RigidbodyConstraints.FreezePositionZ|RigidbodyConstraints.FreezeRotation;
        cellBody.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        freightDoor=Block("Freight shutter",new Vector3(10,2,0),new Vector3(.34f,4,4),iris);
        lift=Block("Rider platform",new Vector3(23,.09f,0),new Vector3(4,.18f,3.9f),iris);
        releaseHandle=Block("Release lever",new Vector3(24.5f,1.1f,1.45f),new Vector3(.2f,.6f,.2f),amber,false);
        releaseHandle.SetParent(lift,true);
        counter=Block("Weight plate",new Vector3(21,-.05f,3),new Vector3(2,.1f,2),iris);
        crate=Block("Counterweight",new Vector3(16,.68f,3),Vector3.one*1.25f,amber);
        crateBody=crate.gameObject.AddComponent<Rigidbody>();
        crateBody.mass=12;
        crateBody.constraints=RigidbodyConstraints.FreezeRotation|RigidbodyConstraints.FreezePositionZ;
        // The guided load slides flush over its recessed sensor.
        counter.GetComponent<Collider>().enabled=true;
        carriageA=Block("Transfer A",new Vector3(31,4.82f,0),new Vector3(3.5f,.36f,3.4f),iris);
        carriageB=Block("Transfer B",new Vector3(41.5f,4.82f,0),new Vector3(3.5f,.36f,3.4f),iris);
    }

    void Notify(string message)
    {
        notice=message;
        noticeUntil=Time.time+2;
    }

    bool Close(Transform item) => Vector3.Distance(Feet+Vector3.up,item.position)<2.35f;

    void Update()
    {
        if(won){
            if(Input.GetKeyDown(KeyCode.R)) SceneManager.LoadScene(gameObject.scene.name);
            return;
        }
        prompt="";
        if(inWing){WingTick();return;}
        if(Feet.y < -2 || (Feet.x>29 && Feet.y<3)){
            Recover();
            return;
        }
        if(Feet.z>19.6f && Feet.z<23 && Feet.y>=-.15f && checkpoint==0){
            checkpoint=1;
            Notify("Checkpoint saved • Turbine Hall");
        }
        if(Feet.z<6.7f && Feet.y>=-.15f && checkpoint==1){
            checkpoint=0;
            Notify("Checkpoint saved • Control Hub");
        }
        if(!powered) Switches();
        else Span();
        if(!Gate()) return;
        if(!restored) Duct();
        else Freight();
        Shuttle(carriageA,30.75f,34.75f,0);
        Shuttle(carriageB,41.25f,44.25f,1.5f);
        if(raised && Feet.x>52.6f && Feet.y>=4.85f && player.isGrounded)
        {
            inWing=true;
            Block("Entry seal",new Vector3(52,7.5f,0),new Vector3(.28f,5,4),trim);
            Notify("Checkpoint saved   /   Relay wing");
        }
    }

    void Switches()
    {
        if(!seated && !carrying && Close(battery)){
            prompt="E   Pick up battery";
            if(Use){carrying=true; battery.gameObject.SetActive(false);}
        }else if(carrying && Close(socket)){
            prompt="E   Insert battery into lock socket";
            if(Use){
                carrying=false;
                seated=true;
                battery.position=socket.position+Vector3.up*.78f;
                battery.gameObject.SetActive(true);
                Tint(socket,green);
            }
        }else if(Close(lockLever)){
            prompt="E   Engage lock";
            if(Use){
                connected=seated && !motor;
                if(!connected) Notify("Insert battery and select LOCK on supply first");
            }
        }else if(Close(supply)){
            prompt="E   Supply is on "+(motor?"MOTOR":"LOCK")+" • Switch circuit";
            if(Use) motor=!motor;
        }
        supply.rotation=Quaternion.Euler(0,0,motor?-25:25);
        lockLever.rotation=Quaternion.Euler(0,0,connected?-25:25);
        if(!connected || !motor)return;
        powered=true;
        powerTime=Time.time;
        Tint(lamps[0],amber);
        Notify("Bridge powered • Return to hub");
    }

    void Span()
    {
        float phase=Mathf.Repeat(Time.time-powerTime,bridgeHold+5);
        float extension=phase<2?phase/2:Mathf.Clamp01((bridgeHold+4-phase)/2);
        // Extend from the hub edge without sliding the deck through the hub floor.
        bridge.gameObject.SetActive(extension > .001f);
        if (bridge.gameObject.activeSelf)
        {
            float spanLength = 12 * extension;
            bridge.position = new Vector3(0, -.19f, 7 + spanLength / 2);
            bridge.localScale = new Vector3(4, .36f, spanLength);
        }
        Tint(bridgeLamp,phase<2?amber:phase<bridgeHold+.6f?green:danger);
    }

    bool Gate()
    {
        float cycle=gateSafeTime+4;
        float phase=Mathf.Repeat(Time.time,cycle);
        bool safe=phase<gateSafeTime;
        if(safe && phase>=gateSafeTime-1 && gateTime<gateSafeTime-1 && Feet.z>17) sound.PlayOneShot(signal);
        gateTime=phase;
        rotor.position=new Vector3(0,safe?3.12f:1.55f,25);
        rotor.rotation=Quaternion.Euler(0,0,safe?0:(phase-gateSafeTime)*360);
        Tint(gateLamp,safe?(phase<gateSafeTime-1?green:amber):danger);
        fan.Rotate(0,0,220*Time.deltaTime);
        if(!safe && Mathf.Abs(Feet.z-25)<.52f && Mathf.Abs(Feet.x)<2.5f && Time.time>=nextShock){
            health-=25;
            nextShock=Time.time+1;
            if(health<=0)Recover();
            else {player.Move(Vector3.forward*(Feet.z<25?-1.4f:1.4f));Notify("Rotor strike   -25 HP");}
            return false;
        }
        if(Vector3.Distance(Feet+Vector3.up,fan.position)<1.5f && Time.time>nextShock){
            health-=20;
            nextShock=Time.time+1.2f;
            if(health<=0){Recover();return false;}
            Notify("Impeller contact • 20 health lost");
        }
        return true;
    }

    void Duct()
    {
        Tint(liftControl,airflow?green:teal);
        Tint(pushControl,sideways?green:teal);
        if(Mathf.Abs(Feet.z-31)>2.1f)return;
        if(Mathf.Abs(Feet.x+5)<1.8f){
            prompt="E   Toggle upward airflow";
            if(Use) airflow=!airflow;
        }else if(Mathf.Abs(Feet.x-3)<1.8f){
            prompt="E   Toggle sideways airflow";
            if(Use) sideways=!sideways;
        }else if(Mathf.Abs(Feet.x+1)<1.8f){
            prompt="E   Reset cell";
            if(Use) ResetCell();
        }
    }

    void FixedUpdate()
    {
        if(restored || !cellBody)return;
        Vector3 p=cellBody.position;
        Vector3 velocity=cellBody.linearVelocity;
        if(airflow && p.x < 2 && p.x> -8)
            cellBody.AddForce(Vector3.up*(9.81f+14*(3.65f-p.y)-7*velocity.y),ForceMode.Acceleration);
        if(sideways && p.x<6.2f)
            cellBody.AddForce(Vector3.right*(Mathf.Clamp((6-p.x)*3,-4,4)-velocity.x)*6,ForceMode.Acceleration);
        if (p.y < -2 || Mathf.Abs(p.x)>10)
        {
            ResetCell();
            return;
        }
        if(airflow && sideways && Mathf.Abs(p.x-6)<.68f && p.y<1.6f && p.y>=.35f){
            restored=true;
            cellBody.isKinematic=true;
            cellBody.position=new Vector3(6,1.16f,35);
            Tint(lamps[1],teal);
            freightDoor.gameObject.SetActive(false);
            Notify("Freight powered • Cross back to the hub");
        }
    }

    void ResetCell()
    {
        airflow=sideways=false;
        cellBody.position=new Vector3(-6,1.18f,35);
        cellBody.linearVelocity=Vector3.zero;
    }

    void ResetCrate()
    {
        loaded=false;
        crateBody.isKinematic=false;
        crateBody.position=new Vector3(16,.68f,3);
        crateBody.linearVelocity=Vector3.zero;
    }

    bool Standing(Transform deck)
    {
        Vector3 local=deck.InverseTransformPoint(Feet);
        return Mathf.Abs(local.x)<.53f && Mathf.Abs(local.z)<.53f &&
            Mathf.Abs((local.y-.5f)*deck.lossyScale.y)<.16f;
    }

    void Freight()
    {
        if(raised){
            if (Feet.y<3) Recover();
            return;
        }
        if(!loaded){
            if(crate.position.x<14 || crate.position.y< -1)ResetCrate();
            if(Close(crate)){
                prompt=Feet.x<crate.position.x?"Hold E and walk forward to push":"Stand behind the crate on the hub side";
                if(Input.GetKey(KeyCode.E) && Feet.x<crate.position.x)
                    crateBody.linearVelocity=Vector3.right*2;
                else crateBody.linearVelocity=Vector3.zero;
            }
            if(crate.position.x>=20.65f){
                loaded=true;
                crateBody.isKinematic=true;
                crate.position=new Vector3(21,.625f,3);
                Tint(counter,green);
            }
            return;
        }
        if(!riding && Standing(lift)){
            prompt="E   Release lift";
            if(Use){riding=true;rideTime=Time.time;}
        }
        if(!riding)return;
        float t=Mathf.SmoothStep(0,1,(Time.time-rideTime)/3.2f);
        bool aboard=Standing(lift);
        Vector3 before=lift.position;
        Vector3 nextLift = new Vector3(23,.09f+4.82f*t,0);
        if(aboard) player.Move(nextLift-before);
        lift.position=nextLift;
        counter.position=new Vector3(21,-.05f-1.6f*t,3);
        crate.position=counter.position+Vector3.up*.675f;
        if(aboard){Physics.SyncTransforms();player.Move(Vector3.down*.01f);}
        if(t<1)return;
        if(!Standing(lift) && Feet.y<4.85f){
            riding=false;
            lift.position=new Vector3(23,.09f,0);
            counter.position=new Vector3(21,-.05f,3);
            crate.position=counter.position+Vector3.up*.675f;
            return;
        }
        raised=true;
        checkpoint=2;
        Tint(lamps[2],iris);
        Notify("Checkpoint saved • Upper walkway");
    }

    void Shuttle(Transform platform,float from,float to,float offset)
    {
        float phase=Mathf.Repeat(Time.time+offset,2*platformTravel+2.4f);
        float t=Mathf.Clamp01((Mathf.PingPong(phase,platformTravel+1.2f)-.6f)/platformTravel);
        bool aboard=Standing(platform);
        Vector3 before=platform.position;
        platform.position=new Vector3(Mathf.SmoothStep(from,to,t),4.82f,0);
        if(aboard){Physics.SyncTransforms();player.Move(platform.position-before);}
    }

    void Recover()
    {
        if(!powered){
            carrying=seated=motor=connected=false;
            battery.gameObject.SetActive(true);
            battery.position=new Vector3(-24,1.05f,-3);
            Tint(socket,slate);
        }
        if(!restored)ResetCell();
        if(!raised){
            riding=false;
            lift.position=new Vector3(23,.09f,0);
            counter.position=new Vector3(21,-.05f,3);
            Tint(counter,iris);
            ResetCrate();
        }
        health=100;
        player.enabled=false;
        player.transform.position=checkpoint==2?new Vector3(27,5.08f,0):
            checkpoint==1?new Vector3(0,.08f,21):new Vector3(0,.08f,4);
        player.transform.rotation=Quaternion.Euler(0,checkpoint==2?90:checkpoint==1&&restored?180:0,0);
        player.enabled=true;
        movement.ResetFall();
        Notify("Checkpoint restored • Health 100");
    }

    string Goal()
    {
        if(!powered){
            if(!seated)return carrying?"Carry the battery to the lock socket":"Go left to the Switching Yard • Find the amber battery";
            if(!connected)return motor?"Switch the supply back to LOCK":"Engage the lock lever";
            return "Switch the supply to MOTOR";
        }
        if(!restored){
            if(Feet.z<19)return "Cross the bridge on green";
            if(Feet.z<25)return "Cross when the rotor stops and lifts";
            return "Lift the cell over the divider, then push it toward the teal socket";
        }
        if(Feet.z>19)return "Watch the rotor, then cross the bridge on green";
        if(Feet.z>7)return "Return across the bridge • Follow the violet line";
        if(!loaded)return "Freight Shaft • Push the crate onto the violet plate";
        if(!raised)return "Ride the violet lift to the upper walkway";
        return "Cross both moving platforms and enter the relay wing";
    }

    readonly Transform[] relays = new Transform[4];
    readonly Transform[] breakers = new Transform[5];
    readonly Transform[] pulses = new Transform[12];
    readonly Transform[] bridges = new Transform[4];
    readonly Transform[] locks = new Transform[2];
    readonly bool[] lit = new bool[5];
    readonly int[] sequence = { 1, 3, 0, 2 };
    int relayCount;
    bool inWing, balanced;
    float deadline;
    float wingSave = 54;

    void BuildWing()
    {
        Block("Service ceiling",new Vector3(104,10,0),new Vector3(104,.3f,14),trim);
        Block("Relay deck",new Vector3(66,4.8f,0),new Vector3(28,.4f,14),slate);
        Block("Breaker deck",new Vector3(127,4.8f,0),new Vector3(58,.4f,14),slate);
        Block("End panel",new Vector3(156,7.5f,0),new Vector3(.3f,5,14),white);
        foreach(int side in new[]{-1,1})
        {
            Block("Service wall",new Vector3(104,7.5f,7*side),new Vector3(104,5,.3f),white);
            Block("Guide light",new Vector3(104,6.2f,6.82f*side),new Vector3(104,.12f,.1f),iris,false);
            Block("Wing entrance",new Vector3(52,7.5f,4.5f*side),new Vector3(.3f,5,5),white);
        }
        for(int i=0;i<4;i++)
        {
            float z=i%2==0?-5:5;
            relays[i]=Block("Relay "+(i+1),new Vector3(59+i*5,5.75f,z),new Vector3(1,1.5f,1),amber);
            Label((i+1).ToString(),relays[i].position+Vector3.up*1.4f,90);
            Block("Island",new Vector3(83.9f+i*4.5f,4.8f,0),new Vector3(1.2f,.4f,5),slate);
            bridges[i]=Block("Pulse bridge",new Vector3(81.65f+i*4.5f,4.85f,0),new Vector3(3.3f,.3f,3.8f),teal);
        }
        for(int i=0;i<5;i++)
        {
            breakers[i]=Block("Breaker "+(i+1),new Vector3(108,5.75f,(i-2)*2.4f),new Vector3(.8f,1.5f,.85f),amber);
            lit[i]=i==0 || i==2 || i==4;
        }
        RefreshBreakers();
        locks[0]=Block("Relay shutter",new Vector3(79,7.5f,0),new Vector3(.3f,5,14),trim);
        locks[1]=Block("Exit shutter",new Vector3(114,7.5f,0),new Vector3(.3f,5,14),trim);
        for(int i=0;i<pulses.Length;i++)
        {
            float x=i<4?57+i*5:118+(i-4)*4.5f;
            pulses[i]=Block("Shock strip",new Vector3(x,5.4f,0),new Vector3(.14f,.14f,14),danger,false);
            Block("Strip marker",new Vector3(x,5.01f,0),new Vector3(.24f,.02f,14),trim,false);
        }
        Label("EXIT",new Vector3(154,7.5f,0),90);
        Block("Evacuation pad",new Vector3(153,5.02f,0),new Vector3(3,.04f,14),green,false);
        Label("EXIT",new Vector3(155,7,0),-90);
    }

    void RefreshBreakers()
    {
        balanced=true;
        for(int i=0;i<5;i++)
        {
            Tint(breakers[i],lit[i]?green:amber);
            balanced &= lit[i];
        }
    }

    void ReturnToWing(string reason)
    {
        player.enabled=false;
        player.transform.SetPositionAndRotation(new Vector3(wingSave,5.08f,0),Quaternion.Euler(0,90,0));
        player.enabled=true;
        movement.ResetFall();
        nextShock=Time.time+1;
        deadline=0;
        if(health<=0)health=100;
        Notify(reason);
    }

    void WingTick()
    {
        if(Feet.y<3)
        {
            health-=20;
            ReturnToWing(health<=0?"Checkpoint restored":"Fall   -20 HP");
            return;
        }
        for(int i=0;i<4;i++)
        {
            float phase=Mathf.Repeat(Time.time+i*1.25f,4.2f);
            bridges[i].gameObject.SetActive(phase<3);
            Tint(bridges[i],phase<2.35f?teal:amber);
        }
        for(int i=0;i<pulses.Length;i++)
        {
            var bar=pulses[i];
            float phase=Mathf.Repeat(Time.time+i*.83f,3.4f);
            bar.gameObject.SetActive(phase<1.65f);
            if(phase<1.65f && Mathf.Abs(Feet.x-bar.position.x)<.4f && Feet.y<5.47f && Time.time>=nextShock)
            {
                health-=20;
                nextShock=Time.time+.75f;
                if(health<=0){ReturnToWing("Checkpoint restored");return;}
                Notify("Shock strip   -20 HP");
            }
        }
        if(relayCount<4)
        {
            prompt="E at each relay   /   2 - 4 - 1 - 3     Next   "+(sequence[relayCount]+1);
            if(!Use)return;
            for(int i=0;i<4;i++)
            {
                if(!Close(relays[i]))continue;
                if(i!=sequence[relayCount]){Notify("Check the relay order");return;}
                Tint(relays[i],green);
                relayCount++;
                if(relayCount==4)
                {
                    locks[0].gameObject.SetActive(false);
                    wingSave=77.8f;
                    Notify("Checkpoint saved   /   Bridge online");
                }
                return;
            }
            return;
        }
        if(deadline>0 && Time.time>=deadline){ReturnToWing("Time expired. Retry the escape.");return;}
        if (wingSave<99 && Feet.x>=99 && Feet.y>=4.9f && player.isGrounded)
        {
            wingSave=101;
            Notify("Checkpoint saved   /   Breaker deck");
        }
        if(wingSave<99){prompt="Cross on teal. Amber platforms disappear. Wait on gray islands.";return;}

        if(!balanced)
        {
            prompt="Turn all five breakers green. E flips the nearest switch and its neighbours.";
            int nearest=Mathf.Clamp(Mathf.RoundToInt(Feet.z/2.4f)+2,0,4);
            if(Use && Close(breakers[nearest]))
            {
                for(int i=0;i<5;i++)if(Mathf.Abs(nearest-i)<=1)lit[i]=!lit[i];
                RefreshBreakers();
                if(balanced)
                {
                    locks[1].gameObject.SetActive(false);
                    wingSave=112;
                    Notify("Checkpoint saved   /   Exit unlocked");
                }
            }
            return;
        }
        if(deadline==0 && Feet.x>114)deadline=Time.time+16;
        prompt=deadline==0?"Cross the shutter to begin the 16-second escape":
            "Jump the orange strips   /   "+Mathf.CeilToInt(deadline-Time.time)+" seconds";
        if(Feet.x>=152 && Feet.y>=4.9f && deadline>0 && Time.time<deadline)
        {
            won=true;
            movement.enabled=false;
            CampaignProgress.Complete();
        }
    }

    void OnGUI()
    {
        if(!player)return;
        GUI.Box(new Rect(16,16,280,76),"LEVEL 6   /   BREAK THE CIRCUIT");
        GUI.Label(new Rect(28,42,260,22),"Health "+health+"     Repairs "+(won?6:balanced?5:relayCount==4?4:raised?3:restored?2:powered?1:0)+"/6");
        GUI.color=new Color(.25f,.85f,.69f);
        GUI.DrawTexture(new Rect(28,70,2.53f*health,7),Texture2D.whiteTexture);
        GUI.color=Color.white;
        string message=Time.time<noticeUntil?notice:string.IsNullOrEmpty(prompt)?Goal():prompt;
        if(won)message="LEVEL COMPLETE    •    R to play again";
        GUI.Box(new Rect(12,Screen.height-74,Screen.width-24,30),message);
        GUI.Label(new Rect(20,Screen.height-40,Screen.width-30,25),"WASD   Move      Mouse   Look      Space   Jump      E   Interact      Esc   Release cursor");
    }
}




