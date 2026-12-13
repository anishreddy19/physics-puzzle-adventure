using UnityEngine;

public sealed partial class Facility
{
    Rigidbody metal,ball;
    BoxCollider carrierBox, plateBox;
    Transform arc,plate,emitter,receiver,pump,water,bridge,impact,weight,fixedWeight,console,escapePlatform,escapeBeam;
    readonly Transform[] mirrors=new Transform[3],rafts=new Transform[3],sockets=new Transform[4];
    readonly LineRenderer[] rays=new LineRenderer[4];
    readonly int[] weightArms={1,2,3};
    int arm,requiredArm,waterStep;
    bool impactOn;
    float ballAt,variantPhase;
    Vector3 metalOrigin;
    Transform Cube(int room,string title,float x,float y,float z,float w,float h,float d,string mat,bool solid=true)
        => Part(rooms[room],title,PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),mat,solid);
    Rigidbody Body(Transform t,float mass)
    {
        var rb=t.gameObject.AddComponent<Rigidbody>();rb.mass=mass;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        return rb;
    }
    void BuildPuzzles()
    {
        variantPhase=Random.Range(0,3)*1.4f;
        metalOrigin=new Vector3(0,.7f,Random.Range(-7,-4));
        metal=Body(Part(rooms[0],"Magnetic carrier",PrimitiveType.Cube,metalOrigin,Vector3.one*1.1f,"Iris"),2);
        metal.constraints=RigidbodyConstraints.FreezeRotation;
        plate=rooms[0].Find("Magnetic plate");
        carrierBox=metal.GetComponent<BoxCollider>();
        plateBox=plate.GetComponent<BoxCollider>();
        // The raised lip would stop the rotation-locked carrier before it can dock.
        Physics.IgnoreCollision(carrierBox,plateBox);
        arc=Cube(0,"Travelling discharge",0,.68f,1,.48f,1.35f,.48f,"Amber",false);
        emitter=Cube(1,"Emitter",-6,1.2f,-4,.6f,.65f,.6f,"Slate");
        Vector3[] points={new Vector3(2,1.2f,-4),new Vector3(2,1.2f,1),new Vector3(5,1.2f,1)};
        for(int i=0;i<3;i++){
            mirrors[i]=Part(rooms[1],"Mirror "+(i+1),PrimitiveType.Cube,points[i],new Vector3(1.55f,1.65f,.1f),"Porcelain");
            mirrors[i].localRotation=Quaternion.Euler(0,-45+45*Random.Range(1,4),0);
            Cube(1,"Mirror base",points[i].x,.2f,points[i].z,1.1f,.4f,1.1f,"Apricot");
        }
        receiver=Cube(1,"Optical receiver",5,1.2f,6,.95f,.95f,.45f,"Lime");
        var beamMaterial=new Material(Shader.Find("Sprites/Default")??Palette("Apricot").shader);
        for(int i=0;i<rays.Length;i++){
            rays[i]=new GameObject("Beam segment").AddComponent<LineRenderer>();
            rays[i].transform.SetParent(rooms[1],false);rays[i].sharedMaterial=beamMaterial;
            rays[i].startColor=rays[i].endColor=new Color(1,.26f,.08f);
            rays[i].startWidth=rays[i].endWidth=.07f;rays[i].positionCount=2;
        }
        pump=rooms[2].Find("Pump");waterStep=Random.Range(0,2);
        water=Cube(2,"Water surface",0,-1,4,13.65f,.09f,13.8f,"Teal",false);
        Body(Cube(2,"Submerged ballast",4,1,1,.9f,.9f,.9f,"Slate"),12);
        for(int i=0;i<3;i++)rafts[i]=Cube(2,"Float "+(i+1),(i%2==0?-1:1)+Random.Range(-.3f,.3f),0,-1.7f+3.2f*i,3,.4f,2.6f,"Ceiling");
        bridge=rooms[3].Find("Balance span");impact=rooms[3].Find("Momentum switch");
        console=Cube(3,"Ball release",-7,.8f,-1,1,1.6f,.95f,"Lime");
        ball=Body(Part(rooms[3],"Test mass",PrimitiveType.Sphere,new Vector3(-5,2.6f,-1.5f),Vector3.one*.8f,"Amber"),4);
        ball.isKinematic=true;
        requiredArm=Random.Range(1,4);
        weight=Cube(3,"Sliding counterweight",2,1.85f,2,1,.85f,.9f,"Lime");
        fixedWeight=Cube(3,"Fixed load",2-requiredArm,1.85f,2,.85f,.85f,.9f,"Amber");
        var ice=new PhysicsMaterial("Polished chute"){dynamicFriction=.06f,staticFriction=.1f};
        var rubber=new PhysicsMaterial("Rubber stop"){dynamicFriction=.92f,staticFriction=1};
        rooms[3].Find("Ball ramp").GetComponent<Collider>().sharedMaterial=ice;
        impact.GetComponent<Collider>().sharedMaterial=rubber;
        for(int i=0;i<4;i++)sockets[i]=Cube(4,"Module socket "+(i+1),-2.4f+i*1.6f,.7f,-8,.9f,1.4f,.85f,"Ceiling");
        escapePlatform=Cube(4,"Transfer platform",0,.15f,5.1f,2.8f,.4f,2.7f,"Amber");
        escapeBeam=Cube(4,"Security beam",0,.87f,.5f,19.6f,.11f,.11f,"Apricot",false);
        escapeBeam.gameObject.SetActive(false);
    }
    void TickPuzzles()
    {
        arc.localPosition=new Vector3(Mathf.Sin(Time.time*1.35f+variantPhase)*5,.68f,1);
        if(Near(arc,1.1f))Hurt(9);
        if(!solved[0] && metal.position.y< -2)ResetMetal();
        if(zone==0 && !solved[0] && Input.GetKeyDown(KeyCode.T)) ResetMetal();
        LaserTick();FloodTick();BalanceTick();
    }
    void ResetMetal(){
        metal.linearVelocity=Vector3.zero;metal.angularVelocity=Vector3.zero;
        metal.position=rooms[0].TransformPoint(metalOrigin);
    }
    void FixedUpdate()
    {
        if(!metal||solved[0]||ending!=null)return;
        Bounds pad=plateBox.bounds, cube=carrierBox.bounds;
        // Both boxes are axis-aligned. Require the whole footprint on the pad.
        if(cube.min.x>=pad.min.x && cube.max.x<=pad.max.x &&
           cube.min.z>=pad.min.z && cube.max.z<=pad.max.z &&
           cube.min.y>=pad.min.y-.05f && cube.min.y<=pad.max.y+.05f){
            metal.linearVelocity=Vector3.zero;
            metal.isKinematic=true;
            metal.position+=Vector3.up*(pad.max.y-cube.min.y);
            solved[0]=true;
            audioSource.PlayOneShot(chime);
            return;
        }
        if(zone!=0)return;
        Vector3 offset=Pos-metal.position;
        if(offset.magnitude>10)return;
        float polarity=(Input.GetKey(KeyCode.Q)?1:0)-(Input.GetKey(KeyCode.R)?1:0);
        // Guide coils constrain the carrier to the narrow rail crossing the pit.
        Vector3 local=rooms[0].InverseTransformPoint(metal.position);
        Vector3 speed=rooms[0].InverseTransformDirection(metal.linearVelocity);
        float along=Vector3.Dot(offset,rooms[0].forward);
        float alternatingField=Mathf.Abs(local.z)<2?Mathf.Sin(Time.fixedTime*1.4f)*2:0;
        metal.AddForce(rooms[0].forward*(Mathf.Sign(along)*polarity*19+alternatingField-speed.z*3)
            +rooms[0].right*(-local.x*20-speed.x*6),ForceMode.Acceleration);
    }
    void LaserTick()
    {
        Transform closest=null;float distance=3;
        foreach(var m in mirrors){
            float d=Vector3.Distance(Pos+Vector3.up,m.position);
            if(d<distance){closest=m;distance=d;}
        }
        if(closest && !solved[1]){
            hint="F   Rotate "+closest.name;
            if(Input.GetKeyDown(KeyCode.F))closest.Rotate(Vector3.up,45,Space.Self);
        }
        Physics.SyncTransforms();
        Vector3 direction=rooms[1].right, start=emitter.position+direction*.4f;
        bool tracing=true;
        foreach(var line in rays){
            line.enabled=tracing;if(!tracing)continue;
            bool hit=Physics.Raycast(start,direction,out RaycastHit contact,32,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            Vector3 end=hit?contact.point:start+direction*32;
            line.SetPosition(0,start);line.SetPosition(1,end);
            Vector3 chest=Pos+Vector3.up*Mathf.Clamp(start.y-Pos.y,.33f,1.47f);
            var closestPoint=start+direction*Mathf.Clamp(Vector3.Dot(chest-start,direction),0,Vector3.Distance(start,end));
            if(!solved[1] && Vector3.Distance(chest,closestPoint)<.37f)Hurt(8);
            if(hit && contact.transform==receiver && !solved[1])
            {
                solved[1]=true;
                foreach(var segment in rays) segment.startColor=segment.endColor=Color.green;
                audioSource.PlayOneShot(chime);
            }
            tracing=hit&&System.Array.IndexOf(mirrors,contact.transform)>=0;
            if(tracing){direction=Vector3.Reflect(direction,contact.normal).normalized;start=end+direction*.02f;}
        }
    }
    void FloodTick()
    {
        Transform riding=null;
        foreach(var raft in rafts)if(OnPlatform(raft))riding=raft;
        if(Near(pump)||riding){
            hint="E   Cycle pump   •   Water setting "+(waterStep+1)+"/3";
            if(Input.GetKeyDown(KeyCode.E))waterStep=(waterStep+1)%3;
        }
        float height=Mathf.MoveTowards(water.localPosition.y,new[]{-.7f,.65f,2.35f}[waterStep],Time.deltaTime*.95f);
        water.localPosition=new Vector3(0,height,4);
        for(int i=0;i<rafts.Length;i++){
            var r=rafts[i];Vector3 before=r.position,p=r.localPosition;
            p.y=height+.18f+.04f*Mathf.Sin(Time.time*1.8f+i);
            r.localPosition=p;
            if(r==riding)
            {
                Vector3 delta = r.position - before;
                Physics.SyncTransforms();
                player.Move(delta + Vector3.down * .01f);
            }
        }
        Vector3 lp=Local(2);
        if(zone==2&&lp.z> -3&&lp.y<height-.45f){Hurt(8);Respawn();}
        if(zone==2&&lp.y>=3&&lp.z>5.5f)solved[2]=true;
    }
    bool OnPlatform(Transform t){
        Vector3 p=t.InverseTransformPoint(Pos);
        return Mathf.Abs(p.x)<.57f&&Mathf.Abs(p.z)<.57f&&Mathf.Abs((p.y-.5f)*t.lossyScale.y)<.22f&&vertical<=0;
    }
    void BalanceTick()
    {
        if(!impactOn&&Near(console,3)){
            hint="E   Release ball from upper ramp   •   F   Try lower ramp";
            if(Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.F)){
                bool high=Input.GetKeyDown(KeyCode.E);ball.isKinematic=false;
                float z=high?-1.5f:3.4f;
                ball.position=rooms[3].TransformPoint(new Vector3(-5,high?2.37f:.88f,z));
                ball.linearVelocity=rooms[3].forward*.3f;ball.angularVelocity=Vector3.zero;ball.WakeUp();ballAt=Time.time;
            }
        }
        if(!impactOn&&!ball.isKinematic){
            var p=rooms[3].InverseTransformPoint(ball.position);
            if(p.z>4.15f&&Mathf.Abs(p.x+5)<1&&ball.mass*ball.linearVelocity.magnitude>10){
                impactOn=true;impact.GetComponent<Renderer>().sharedMaterial=Palette("Teal");
            }else if(Time.time-ballAt>6){
                ball.isKinematic=true;ball.position=rooms[3].TransformPoint(new Vector3(-5,2.6f,-1.5f));
            }
        }
        if(!solved[3] && impactOn && Near(bridge,5)){
            hint="E   Move green weight one notch   •   Match the amber load's distance from the pivot";
            if(Input.GetKeyDown(KeyCode.E)){arm=arm%weightArms.Length+1;solved[3]=arm==requiredArm;}
        }
        float angle=(requiredArm-arm)*5;
        bridge.localRotation=Quaternion.Euler(0,0,angle);
        weight.localPosition=bridge.localPosition+bridge.localRotation*new Vector3(arm,.57f,0);
        fixedWeight.localPosition=bridge.localPosition+bridge.localRotation*new Vector3(-requiredArm,.57f,0);
    }
    void ReactorTick()
    {
        if(!emergency&&zone==4){
            for(int i=0;i<4;i++){
                if(!collected[i]||installed[i]||!Near(sockets[i],4))continue;
                hint="E   Install "+names[i]+" module";
                if(Input.GetKeyDown(KeyCode.E)){installed[i]=true;sockets[i].GetComponent<Renderer>().sharedMaterial=Palette(accents[i]);audioSource.PlayOneShot(chime);}
                break;
            }
            if(System.Array.TrueForAll(installed,x=>x)){
                emergency=true;checkpointRoom=rooms[4];checkpoint=new Vector3(0,.1f,-8);
                overhead.color=new Color(1,.34f,.25f);
            }
        }
        if(!emergency)return;
        escapeLeft-=Time.deltaTime;
        if(escapeLeft<=0){Finish("Reactor evacuation timed out");return;}
        if(Time.time>alarmAt){audioSource.PlayOneShot(chime,.7f);alarmAt=Time.time+1;}
        bool ride=OnPlatform(escapePlatform);
        Vector3 before=escapePlatform.position;
        escapePlatform.localPosition=new Vector3(Mathf.Sin(Time.time*1.1f+variantPhase)*2,.35f,5.1f);
        if(ride)
        {
            Physics.SyncTransforms();
            player.Move(escapePlatform.position-before + Vector3.down*.01f);
        }
        bool pulse=Mathf.Repeat(Time.time+variantPhase,2.4f)<1.2f;
        escapeBeam.gameObject.SetActive(pulse);
        Vector3 p=Local(4);
        if(pulse && zone==4 && Mathf.Abs(p.z-.5f)<.39f && p.y<.93f) Hurt(12);
        if(ending!=null)return;
        if(zone==4&&Mathf.Abs(p.x)<1.65f&&p.z>11.8f&&p.y>=.8f){ Finish("Level 5 complete"); CampaignProgress.Complete(); }
    }
}
