using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class Gauntlet : MonoBehaviour
{
    [SerializeField] float hammerDamage = 50, wallDamage = 20;
    readonly Vector3[] checkpoints = {new Vector3(0,.08f,0), new Vector3(16,.08f,27), new Vector3(16,.08f,48)};
    readonly Renderer[] pads = new Renderer[2];
    readonly Transform[] hammers = new Transform[4];
    readonly Renderer[] warnings = new Renderer[4];
    readonly Transform[] walls = new Transform[2];
    CharacterController player;
    Level1Movement movement;
    Rigidbody ball;
    Material amber, teal, slate, red;
    int checkpoint;
    float health = 100, started, immuneUntil, ballRelease, closingStarted = -1, finishTime;
    bool ballActive, finished;
    float ballLaunched;
    static readonly Vector3 BallSpawn = new Vector3(16, 10.2f, 96);
    Vector3 Feet => player.transform.position;

    Material Paint(string name) => Resources.Load<Material>("Level1/Palette/" + name);

    Transform Shape(string title, PrimitiveType type, Vector3 position, Vector3 size, Material material, bool solid = false)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = title;
        part.transform.SetParent(transform);
        part.transform.position = position;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
        part.GetComponent<Collider>().enabled = solid;
        return part.transform;
    }

    void Start()
    {
        started = Time.time;
        amber = Paint("Amber"); teal = Paint("Teal"); slate = Paint("Slate"); red = Paint("Apricot");
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.8f,.82f,.85f);
        var sun = new GameObject("Directional lighting").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.25f;
        sun.transform.rotation = Quaternion.Euler(55,-25,0);
        var actor = new GameObject("First-person player");
        actor.SetActive(false);
        player = actor.AddComponent<CharacterController>();
        player.height = 1.8f;
        player.radius = .32f;
        player.center = Vector3.up * .9f;
        player.stepOffset = .34f;
        var view = new GameObject("Player camera").AddComponent<Camera>();
        view.transform.SetParent(actor.transform,false);
        view.transform.localPosition = Vector3.up * 1.6f;
        view.nearClipPlane = .05f;
        view.gameObject.AddComponent<AudioListener>();
        movement = actor.AddComponent<Level1Movement>();
        movement.SetView(view.transform);
        actor.transform.position = checkpoints[0];
        actor.SetActive(true);
        for (int i=0;i<pads.Length;i++)
            pads[i] = Shape("Checkpoint " + (i+1), PrimitiveType.Cube, checkpoints[i+1]-Vector3.up*.06f, new Vector3(3.5f,.04f,1.5f), amber).GetComponent<Renderer>();
        for (int i=0;i<hammers.Length;i++) BuildHammer(i);
        for (int i=0;i<walls.Length;i++)
            walls[i] = Shape("Moving wall " + (i+1), PrimitiveType.Cube, new Vector3(16+(i*2-1)*2.22f,9.45f,113), new Vector3(.5f,2.9f,27), slate);
        ball = Shape("Rolling ball", PrimitiveType.Sphere, BallSpawn, Vector3.one*2.55f, slate,true).gameObject.AddComponent<Rigidbody>();
        ball.mass = 38;
        ball.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        ball.interpolation = RigidbodyInterpolation.Interpolate;
        ball.maxAngularVelocity = 30;
        Physics.IgnoreCollision(ball.GetComponent<Collider>(), player);
        ParkBall();
        Shape("Finish stripe",PrimitiveType.Cube,new Vector3(16,8.02f,128.3f),new Vector3(3.5f,.035f,1),teal);
        var sign = new GameObject("Finish sign").AddComponent<TextMesh>();
        sign.text = "FINISH";
        sign.anchor = TextAnchor.MiddleCenter;
        sign.fontSize = 64;
        sign.characterSize = .075f;
        sign.transform.position = new Vector3(16,10.35f,129.75f);
    }

    void BuildHammer(int index)
    {
        float z = 31 + index * 4;
        var head = new GameObject("Spiked hammer " + (index+1)).transform;
        head.SetParent(transform);
        head.position = new Vector3(16,2.8f,z);
        hammers[index] = head;
        Shape("Steel head",PrimitiveType.Cube,head.position,new Vector3(3.55f,.55f,1.5f),slate).SetParent(head);
        Shape("Suspension rod",PrimitiveType.Cylinder,head.position+Vector3.up*.95f,new Vector3(.22f,1.1f,.22f),slate).SetParent(head);
        for(int x=-2;x<=2;x++)
        {
            var point = Shape("Steel spike",PrimitiveType.Capsule,head.position+new Vector3(x*.69f,-.42f,0),new Vector3(.21f,.27f,.21f),amber);
            point.SetParent(head);
            point.GetComponent<MeshFilter>().sharedMesh = SpikeMesh();
        }
        warnings[index] = Shape("Hammer warning",PrimitiveType.Cube,new Vector3(16,3.18f,z-1),new Vector3(3.5f,.12f,.18f),slate).GetComponent<Renderer>();
    }

    Mesh spike;
    Mesh SpikeMesh()
    {
        if (spike) return spike;
        spike = new Mesh { name = "Tapered steel spike" };
        spike.vertices = new[]{new Vector3(-.5f,.5f,-.5f),new Vector3(.5f,.5f,-.5f),new Vector3(.5f,.5f,.5f),new Vector3(-.5f,.5f,.5f),new Vector3(0,-1.5f,0)};
        spike.triangles = new[]{0,1,4,1,2,4,2,3,4,3,0,4,0,3,1,1,3,2};
        spike.RecalculateNormals();
        return spike;
    }

    void ParkBall()
    {
        if (!ball.isKinematic)
        {
            ball.linearVelocity = Vector3.zero;
            ball.angularVelocity = Vector3.zero;
            ball.collisionDetectionMode = CollisionDetectionMode.Discrete;
        }
        ball.isKinematic = true;
        ball.gameObject.SetActive(false);
        ballActive = false;
        ballRelease = Time.time + .65f;
    }

    void Update()
    {
        if (finished) {
            if (Input.GetKeyDown(KeyCode.R)) SceneManager.LoadScene(gameObject.scene.name);
            return;
        }
        for(int i=checkpoint;i<2;i++)
        {
            if (Feet.z < checkpoints[i+1].z-.65f || Feet.z > checkpoints[i+1].z+2.5f || Mathf.Abs(Feet.x-16)>2.1f) continue;
            checkpoint = i+1;
            pads[i].sharedMaterial = teal;
            if (checkpoint==2) ParkBall();
            break;
        }
        for(int i=0;i<hammers.Length;i++)
        {
            float phase = Mathf.Repeat(Time.time-started+i*1.15f,4.8f);
            float drop = phase < 1.05f ? 0 : phase < 1.17f ? (phase-1.05f)/.12f :
                phase < 1.7f ? 1 : Mathf.Clamp01(1-(phase-1.7f)/.5f);
            var head = hammers[i];
            head.position = new Vector3(16,Mathf.Lerp(2.8f,.72f,drop),31+i*4);
            warnings[i].sharedMaterial = phase<1.05f ? amber : drop>0 ? red : slate;
            Vector3 offset = Feet - head.position;
            bool touchesHead = Mathf.Abs(offset.z) <= 1.07f && Mathf.Abs(offset.x) <= 2.095f
                && offset.y + player.height >= -.275f && offset.y <= .275f;
            bool touchesSpikes = Mathf.Abs(offset.z) <= .425f && Mathf.Abs(offset.x) <= 1.805f
                && offset.y + player.height >= -.825f && offset.y <= -.275f;
            if (touchesHead || touchesSpikes) Hurt(hammerDamage);
        }
        if(checkpoint==2) TickBall();
        TickWalls();
        if (Feet.y < -9) Respawn();
        if (checkpoint == 2 && Feet.z >= 128.3f && Feet.y >= 7.8f && Mathf.Abs(Feet.x - 16) <= 2)
        {
            finishTime = Time.time-started;
            { finished = true; CampaignProgress.Complete(); }
            movement.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void TickBall()
    {
        if(!ballActive && Feet.z>=50.4f && Feet.z<98 && Time.time>=ballRelease)
        {
            ball.gameObject.SetActive(true);
            ball.position = BallSpawn;
            ball.rotation = Quaternion.identity;
            ball.isKinematic = false;
            ball.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Physics.IgnoreCollision(ball.GetComponent<Collider>(), player);
            ball.linearVelocity = Vector3.back * 8f;
            ball.angularVelocity = Vector3.left*(8f/1.275f);
            ball.constraints = RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezeRotationY | RigidbodyConstraints.FreezeRotationZ;
            ballActive = true;
            ballLaunched = Time.time;
        }
        if(!ballActive) return;
        Vector3 capsulePoint = Feet;
        capsulePoint.y = Mathf.Clamp(ball.position.y, Feet.y + .32f, Feet.y + 1.48f);
        if(Vector3.Distance(capsulePoint, ball.position) <= 1.605f)
        {
            Respawn();
            return;
        }
        if(ballActive && (ball.position.z<48 || ball.position.y< -7 || Time.time-ballLaunched>14)) ParkBall();
    }

    void TickWalls()
    {
        if(closingStarted<0 && Feet.z>=99.3f) closingStarted=Time.time;
        if(closingStarted<0) return;
        float phase = Mathf.Repeat(Time.time-closingStarted,3.5f);
        float closure = phase<1.6f ? phase/1.6f : phase<1.8f ? 1 : Mathf.Clamp01(1-(phase-1.8f)/.7f);
        for(int i=0;i<walls.Length;i++)
        {
            float x = 16+(i*2-1)*Mathf.Lerp(2.22f,.49f,closure);
            walls[i].position = new Vector3(x,9.45f,113);
            walls[i].GetComponent<Renderer>().sharedMaterial = closure>0 ? red : slate;
            if(closure>0 && Mathf.Abs(Feet.z-113)<13.8f &&
                ((i==0 && Feet.x<x+.57f) || (i==1 && Feet.x>x-.57f))) Hurt(wallDamage);
        }
    }

    void Hurt(float damage)
    {
        if(Time.time<immuneUntil) return;
        immuneUntil = Time.time+1;
        health -= damage;
        if(health<=0) Respawn();
    }

    void Respawn()
    {
        health = 100;
        immuneUntil = Time.time+1.5f;
        player.enabled = false;
        player.transform.SetPositionAndRotation(checkpoints[checkpoint],Quaternion.identity);
        movement.ResetFall();
        player.enabled = true;
        closingStarted = -1;
        for(int i=0;i<walls.Length;i++)
            {
            walls[i].position=new Vector3(16+(i*2-1)*2.22f,9.45f,113);
            walls[i].GetComponent<Renderer>().sharedMaterial = slate;
        }
        ParkBall();
    }

    void OnGUI()
    {
        if(!player) return;
        float elapsed = finished ? finishTime : Time.time-started;
        GUI.Box(new Rect(14,14,260,92), $"TIME   {Mathf.FloorToInt(elapsed/60):00}:{Mathf.FloorToInt(elapsed%60):00}");
        GUI.Label(new Rect(26,40,225,22), $"Health {Mathf.CeilToInt(health)}/100    Checkpoint {checkpoint}/2");
        GUI.Box(new Rect(26,68,228,16),"");
        Color old = GUI.color;
        GUI.color = new Color(.3f,.85f,.55f);
        GUI.DrawTexture(new Rect(28,70,224*health/100,12),Texture2D.whiteTexture);
        GUI.color = old;
        string hint = "Find the maze exit";
        if(checkpoint==1) hint = "Amber warns of a slam. Wait between the hammers.";
        if(checkpoint==2) hint = ballActive ? "Ball rolling downhill. Hide in a side alcove." : "Climb the ramp and use the side alcoves.";
        if(Feet.z>=98) hint = "Closing walls   /   Stay centred and keep moving.";
        if(finished) hint = "LEVEL COMPLETE   •   Press R to restart";
        if(hint.Length == 0) return;
        GUI.Box(new Rect(14,Screen.height-52,Mathf.Min(620,Screen.width-28),36),hint);
    }
}







