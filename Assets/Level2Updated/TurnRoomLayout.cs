using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-150)]
public sealed class TurnRoomLayout : MonoBehaviour
{
    public GameObject[] layouts;
    public Transform[] spawnPoints;
    public Rigidbody cube;
    public static readonly List<TurnRoomLayout> Routes = new List<TurnRoomLayout>();
    public int Number { get; private set; }
    public int Shift { get; private set; }
    public Vector3 Spawn { get; private set; }
    public readonly List<Transform> platforms = new List<Transform>();
    private Material floor, wall, accent, orangeFire, yellowFire;
    private CharacterController player;
    public string RoomEntrance { get; private set; }
    private float phase;
    private Transform lift;
    private float liftBottom, liftTravel;
    private const int Length = 104;
    public bool Low(float x) => Number == 1 || (Number == 4 && (((int)(x / 12) + Shift) % 2 == 0));

    void Awake()
    {
        Routes.Add(this);
        Number = int.Parse(name.Split(' ')[1]);
        Shift = Random.Range(0,2);
        phase = Random.value * 6f;
        floor = transform.Find("Gallery floor").GetComponent<Renderer>().sharedMaterial;
        wall = transform.Find("Gallery end wall").GetComponent<Renderer>().sharedMaterial;
        accent = cube.GetComponent<Renderer>().sharedMaterial;
        foreach (Transform child in transform)
            if (child != cube.transform && !child.name.EndsWith("Door") && !child.name.EndsWith("Start Trigger"))
                child.gameObject.SetActive(false);

        var trigger = transform.Find("Branch "+Number+" Start Trigger");
        trigger.localPosition = new Vector3(8,3,0);
        trigger.GetComponent<BoxCollider>().size = new Vector3(1,6,4);
        int room = Number == 3 ? Random.Range(58, 61) :
            Number == 1 ? Random.Range(66, 87) : Random.Range(85, 88);
        int side = Random.value < .5f ? -1 : 1;
        // Stagger the branches so each run features all three entrance types.
        int previousLevel = PlayerPrefs.GetInt("GravityRoomElevation." + Number, -2);
        int level = previousLevel == -2 ? (Number - 1) % 3 - 1 : (previousLevel + 2) % 3 - 1;
        PlayerPrefs.SetInt("GravityRoomElevation." + Number, level);
        RoomEntrance = level < 0 ? "Cube room below" : level > 0 ? "Cube room above" : "Cube room to the side";
        player = FindFirstObjectByType<CharacterController>();
        tipMesh = SpikeMesh();
        orangeFire = FireMaterial(new Color(1f, .22f, .02f));
        yellowFire = FireMaterial(new Color(1f, .79f, .08f));
        float start = 4.3f;
        if (!FireBranch)
        {
            foreach (float center in new float[] {32, 48, 64})
            {
                float x = center + Random.Range(-.3f, .3f);
                float width = Number == 2 ? Random.Range(2.1f, 2.9f) : 5.4f;
                Slab(start, x - width / 2, 0);
                start = x + width / 2;
                Box("Pit bed", x, -3.3f, 0, width, .4f, 6.4f, wall);
                for (int i = -2; i <= 2; i++)
                {
                    var spike = Box("Spike", x, -2.9f, i, .52f, 1, .52f, accent);
                    spike.GetComponent<MeshFilter>().sharedMesh = tipMesh;
                }
                if (Number == 4)
                    platforms.Add(Box("Moving platform", x, -.15f, 0, 2.1f, .3f, 2.3f, accent));
            }
        }
        Slab(start, room-3, 0);
        if (level >= 0) Slab(room-3, room+3, 0);
        Slab(room+3, Length, 0);
        BuildRows(room);
        Roof(3,room-3); if(level!=1) Roof(room-3,room+3); Roof(room+3,Length);
        foreach(int sign in new[]{-1,1})
        {
            Wall(4.3f,room-3,sign); if(sign!=side || level!=0) Wall(room-3,room+3,sign); Wall(room+3,Length,sign);
        }
        Box("End wall",Length,3,0,.3f,6,6.4f,wall);
        float y=level*6.5f;
        float inner=level==0?3.2f:-3.2f;
        float span=14-inner;
        Box("Room roof",room,y+6.25f,side*(inner+14)/2,6.4f,.5f,span,wall);
        if(level<0) { // Leave the return shaft open overhead.
            var roof=transform.GetChild(transform.childCount-1);
            roof.localPosition=new Vector3(room,y+6.25f,side*8.6f);roof.localScale=new Vector3(6.4f,.5f,10.8f);
        }
        float floorStart=level>0?3.2f:inner;
        Box("Room floor",room,y-.25f,side*(14+floorStart)/2,6.4f,.5f,14-floorStart,floor);
        foreach(int edge in new[]{-1,1})
            Box("Room side",room+edge*3.1f,y+3,side*(14+inner)/2,.25f,6.5f,span,wall);
        Box("Room end",room,y+3,side*14,6.4f,6.5f,.25f,accent);
        if(level!=0)
        {
            Box("Shaft back",room,y+3,-side*3.2f,6.4f,6.5f,.25f,wall);
            liftBottom=Mathf.Min(0,y);liftTravel=6.5f;
            lift=Box("Shaft lift",room,liftBottom,0,4,.3f,4.8f,accent);
        }
        Spawn=transform.TransformPoint(new Vector3(room,y+1,side*11));
        cube.position=Spawn;
        for(int x=8;x<Length;x+=4)
            if(Mathf.Abs(x-room)>4) Box("Gravity marker",x,2.1f,-2.84f,2,Number==4 && Low(x)?.65f:.18f,.08f,accent);
    }
    public bool FireBranch => Number == 1 || Number == 3;
    private Mesh tipMesh;
    private readonly List<TrapRow> rows = new List<TrapRow>();
    private const float Warning = .32f;
    private const float Rise = .13f;
    private const float Fall = .16f;

    private sealed class TrapRow
    {
        public float x, startTime, hold, height, extension;
        public int side;
        public bool sideways;
        public Transform bank;
        public Renderer strip;
        public BoxCollider barrier;
        public Transform[] tips;
    }

    private void BuildRows(float room)
    {
        // Local X follows the route. Each bank spans local Z.
        float[] spikeLocations = {12.5f,22,26,38,42,54,58,70,74,78};
        for (int i = 0; i < 10; i++)
        {
            float x = spikeLocations[i];
            if (FireBranch && i > 0) x = Mathf.Lerp(22, room - 6, (i - 1) / 8f);
            var row = new TrapRow
            {
                x = x + Random.Range(-.22f, .22f),
                side = Random.value < .5f ? 1 : -1,
                sideways = !FireBranch && (i + Shift) % 2 == 0,
                height = FireBranch ? 2.25f : 2.45f
            };
            var strip = Box("Warning strip", row.x, .005f, 0, .64f, .028f, 5.68f, accent);
            strip.GetComponent<Collider>().enabled = false;
            row.strip = strip.GetComponent<Renderer>();
            row.barrier = gameObject.AddComponent<BoxCollider>();
            row.barrier.enabled = false;
            row.bank = new GameObject(FireBranch ? "Flame curtain" :
                row.sideways ? "Side spike wall" : "Floor spike wall").transform;
            row.bank.SetParent(transform, false);
            row.bank.localPosition = new Vector3(row.x, 0, row.sideways ? -row.side * 2.86f : 0);
            if (row.sideways) row.bank.localRotation = Quaternion.Euler(row.side * 90, 0, 0);
            int count = FireBranch ? 19 : row.sideways ? 6 : 11;
            row.tips = new Transform[count];
            for (int j = 0; j < count; j++)
            {
                var tip = new GameObject(FireBranch ? "Flame" : "Spike").transform;
                tip.SetParent(row.bank, false);
                tip.gameObject.AddComponent<MeshFilter>().sharedMesh = tipMesh;
                tip.gameObject.AddComponent<MeshRenderer>().sharedMaterial =
                    FireBranch ? (j % 2 == 0 ? orangeFire : yellowFire) : wall;
                float span = row.sideways ? 2.4f : 5.65f;
                float offset = row.sideways ? -row.side * (j + .5f) * span / count :
                    ((j + .5f) / count - .5f) * span;
                float length = row.sideways ? 5.48f : row.height;
                tip.localPosition = new Vector3(0, length / 3, offset);
                tip.localScale = new Vector3(.52f, length * 2 / 3, span / count * 1.1f);
                row.tips[j] = tip;
            }
            row.bank.gameObject.SetActive(false);
            Schedule(row, Random.Range(.3f, 3.1f));
            rows.Add(row);
        }
    }

    private void Schedule(TrapRow row, float pause)
    {
        row.startTime = Time.time + pause + Warning;
        row.hold = Number == 3 ? Random.Range(.26f,.44f) : Random.Range(.32f,.55f);
    }

    private void TickRows()
    {
        Vector3 local = transform.InverseTransformPoint(player.transform.position);
        foreach (TrapRow row in rows)
        {
            float time = Time.time - row.startTime;
            if (time >= Rise + row.hold + Fall)
            {
                Schedule(row, Random.Range(2.1f, 3.6f));
                time = Time.time - row.startTime;
            }
            row.strip.sharedMaterial = time < -Warning ? accent : time < 0 ? yellowFire : orangeFire;
            if (time < 0)
            {
                if (row.bank.gameObject.activeSelf) row.bank.gameObject.SetActive(false);
                row.extension = 0;
                row.barrier.enabled = false;
                continue;
            }
            row.extension = Mathf.Clamp01(Mathf.Min(time / Rise, (Rise + row.hold + Fall - time) / Fall));
            if (!row.bank.gameObject.activeSelf) row.bank.gameObject.SetActive(true);
            row.bank.localScale = new Vector3(1, row.extension, 1);
            if (FireBranch)
            {
                for (int j = 0; j < row.tips.Length; j++)
                {
                    float height = row.height * (.94f + .12f * Mathf.Sin(time * 18 + j * 2.4f));
                    var tip = row.tips[j];
                    var position = tip.localPosition;
                    position.y = height / 3;
                    tip.localPosition = position;
                    tip.localScale = new Vector3(.52f, height * 2 / 3, .45f);
                }
            }
            float width = row.sideways ? 5.48f * row.extension : 5.65f;
            float top = row.sideways ? 2.4f : row.height * row.extension;
            float center = row.sideways ? row.side * (width / 2 - 2.86f) : 0;
            row.barrier.size = new Vector3(.46f, Mathf.Max(.01f,top), Mathf.Max(.01f,width));
            row.barrier.center = new Vector3(row.x, top / 2, center);
            // Never materialize a solid collider inside the player.
            row.barrier.enabled = row.extension > .15f &&
                (row.barrier.enabled || Mathf.Abs(local.x - row.x) > .65f);
        }
    }

    public bool HitsWall(Vector3 local)
    {
        foreach (var row in rows)
        {
            if (row.extension <= 0 || Mathf.Abs(local.x - row.x) > .7f || local.y < -.45f) continue;
            if (row.sideways)
            {
                if (local.y < 2.45f && local.z * row.side + 2.86f < 5.48f * row.extension + .35f)
                    return true;
            }
            else if (local.y < row.height * row.extension + .05f && Mathf.Abs(local.z) < 3f) return true;
        }
        return false;
    }

    private Material FireMaterial(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        var material = new Material(shader ? shader : accent.shader);
        material.SetColor("_BaseColor", color);
        return material;
    }

    private static Mesh SpikeMesh()
    {
        var mesh = new Mesh();
        mesh.vertices = new[] {
            new Vector3(-.5f,-.5f,-.5f), new Vector3(.5f,-.5f,-.5f),
            new Vector3(.5f,-.5f,.5f), new Vector3(-.5f,-.5f,.5f), Vector3.up
        };
        mesh.triangles = new[] {0,4,1,1,4,2,2,4,3,3,4,0,0,1,2,0,2,3};
        mesh.RecalculateNormals();
        return mesh;
    }

    void Slab(float a,float b,float y) => Box("Floor",(a+b)/2,y-.26f,0,b-a,.5f,6.4f,floor);
    void Roof(float a,float b) => Box("Roof",(a+b)/2,6.26f,0,b-a,.5f,6.4f,wall);
    void Wall(float a,float b,int side) => Box("Wall",(a+b)/2,3,side*3,b-a,6.1f,.25f,wall);
    Transform Box(string label,float x,float y,float z,float w,float h,float d,Material material)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube); o.name=label;
        o.transform.SetParent(transform,false);o.transform.localPosition=new Vector3(x,y,z);
        o.transform.localScale=new Vector3(w,h,d);o.GetComponent<Renderer>().sharedMaterial=material;return o.transform;
    }
    void Update()
    {
        if (DeliveryHatch.Run && DeliveryHatch.Run.Finished) return;
        TickRows();
        foreach (var platform in platforms)
        {
            var position = platform.localPosition;
            position.z = Mathf.Sin(Time.time + phase + position.x) * 1.22f;
            MovePlatform(platform, position);
        }
        if (lift)
        {
            var position = lift.localPosition;
            float travel = liftTravel + .06f;
            float cycle = Mathf.PingPong(Time.time * 4f, travel + 2.8f);
            position.y = liftBottom - .16f + Mathf.Clamp(cycle - 1.4f, 0, travel);
            MovePlatform(lift, position);
        }
        if (cube.isKinematic) return;
        Vector3 local = transform.InverseTransformPoint(cube.position);
        float roomX = transform.InverseTransformPoint(Spawn).x;
        if (local.y < -9 || (local.y < -1 && Mathf.Abs(local.z)<3 && Mathf.Abs(local.x-roomX)>4))
        {
            cube.position = Spawn;
            cube.linearVelocity = Vector3.zero;
            cube.angularVelocity = Vector3.zero;
        }
    }
    private void MovePlatform(Transform platform, Vector3 destination)
    {
        Vector3 previous = platform.localPosition;
        Vector3 feet = player.bounds.center;
        feet.y = player.bounds.min.y;
        Vector3 contact = platform.InverseTransformPoint(feet);
        bool riding = Mathf.Abs(contact.x) < .52f &&
            Mathf.Abs(contact.z) < .52f && contact.y > .17f && contact.y < .85f;
        Vector3 delta = transform.TransformVector(destination - previous);
        if (riding && delta.y > 0) player.Move(delta);
        platform.localPosition = destination;
        if (!riding) return;
        Physics.SyncTransforms();
        player.Move((delta.y > 0 ? Vector3.zero : delta) + Vector3.down * .01f);
    }

    void OnDestroy()
    {
        Routes.Remove(this);
        if (tipMesh) Destroy(tipMesh);
        if (orangeFire) Destroy(orangeFire);
        if (yellowFire) Destroy(yellowFire);
    }
}
