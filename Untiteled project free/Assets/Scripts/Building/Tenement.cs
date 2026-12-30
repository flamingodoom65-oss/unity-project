using System.Collections.Generic;
using UnityEngine;
using static HouseMesh;
using static HouseMesh.Facing;

public sealed partial class Tenement : MonoBehaviour
{
    [SerializeField] Shader finish;
    [SerializeField] internal AudioClip doorKnock, latch;
    [SerializeField] AudioClip paper, parcel, glass, click, cloth, hum;
    const float Rise=5.2f, Height=4.65f;
    const int Plaster=0xb1a78c, Trim=0x433434;
    readonly List<Mesh> batches = new();
    readonly List<Tenant> hosts = new();
    CapsuleCollider visitor;
    [SerializeField] AudioClip hallStep, indoorStep;
    GameObject radioDial, hotPlate;
    Transform steam;
    Tenant parentActor;
    readonly List<GameObject> candles = new();
    Material material;
    AudioSource feedback;
    Transform receiptTape;
    float printTime;
    int previous=-1;
    double nextSound;
    int beat;

    void Awake()
    {
        var stats=FindFirstObjectByType<SurvivalStats>();
        if (stats) visitor=stats.GetComponent<CapsuleCollider>();
        material = new Material(finish) { name="Landing paint" };
        feedback=gameObject.AddComponent<AudioSource>();
        feedback.playOnAwake=false;
        feedback.ignoreListenerPause=true;
        for(int level=1;level<=4;level++) Landing(level);
        Stairs();
    }

    void Finish(HouseMesh part) => batches.Add(part.Bake(material));

    void OnDestroy()
    {
        foreach(var actor in hosts) if(actor.portrait) Destroy(actor.portrait);
        if(liftPortrait) Destroy(liftPortrait);
        foreach(var mesh in batches) if(mesh) Destroy(mesh);
        if(material) Destroy(material);
    }

    HouseMesh Point(Transform parent,Station kind,Resident who,float x,float y,float z,float w,float h,float d)
    {
        var part=new HouseMesh(parent,kind+" / "+who,x,y,z);
        var point=part.Node.AddComponent<LandingPoint>();
        point.Person=who; point.Kind=kind; point.Building=this;
        part.Bounds(0,h/2,0,w,h,d);
        return part;
    }

    public void SetVolume(float volume) => feedback.volume=volume;

    internal void SoftKnock() => PlayFeedback(doorKnock);

    public void PlayVisit(LandingPoint point)
    {
        if (point.Door) point.Door.Knock();
        else if (point.Kind == Station.Counter) PlayFeedback(latch);
        else Play(point.Kind, point.Person);
    }

    public void Play(Station kind,Resident who)
    {
        if(kind==Station.Counter && receiptTape) printTime=.48f;
        var sound=kind switch
        {
            Station.Tank => glass,
            Station.Exit or Station.Mail => latch,
            Station.Counter or Station.Phone => click,
            Station.Mop or Station.Spill => cloth,
            Station.Parcel or Station.Dice => parcel,
            Station.Host => Accent(who),
            _ => paper
        };
        PlayFeedback(sound);
    }

    void PlayFeedback(AudioClip sound)
    {
        if(sound) feedback.PlayOneShot(sound,.45f);
    }

    AudioClip Accent(Resident who) => who switch
    {
        Resident.Nadia or Resident.Alex => glass,
        Resident.Darius => parcel,
        Resident.Elena => cloth,
        Resident.Victor => click,
        _ => paper
    };

    void Update()
    {
        if(printTime>0 && receiptTape)
        {
            printTime=Mathf.Max(0,printTime-Time.unscaledDeltaTime);
            receiptTape.localPosition=new Vector3(-.25f,2.1f+.34f*Mathf.Sin(printTime*6.545f),1.34f);
        }
        if(!GameSession.Current) return;
        var run=GameSession.Current.Run;
        UpdateApparitions(run);
        UpdateRoom(run,GameSession.Current.Collection);
        if(run.Paused) return;
        UpdateTasks(run);
        int now=BuildingLife.Watch(run.Clock);
        if(now!=previous)
        {
            previous=now;
            foreach(var flame in candles) flame.SetActive(now>=8);
            material.SetFloat("_Night",now>=8 ? 1:0);
            radioDial.SetActive(now>=3 && now<8);
            hotPlate.SetActive(now>=5 && now<8);
            steam.gameObject.SetActive(hotPlate.activeSelf);
        }
        float time=(float)run.Clock.WorldSeconds;
        if (steam && steam.gameObject.activeInHierarchy)
        {
            float drift=Mathf.Sin(time*3f);
            steam.localPosition=new Vector3(4.41f+drift*.045f,2.4f+drift*.12f,3.75f);
            steam.localScale=Vector3.one*(.84f+.16f*drift);
        }
        float fraction=(float)(12*run.Clock.SecondsToday/run.Clock.DayLength-now);
        foreach(var host in hosts)
            Position(host,now,fraction,(float)run.Clock.WorldSeconds*1.35f+(int)host.who);
        if(run.Clock.ActiveSeconds<nextSound) return;
        nextSound=run.Clock.ActiveSeconds+3.4;
        beat++;
        foreach(var host in hosts)
        {
            if(!host.body.gameObject.activeInHierarchy || (beat+(int)host.who)%3!=0) continue;
            var clip=Accent(host.who);
            if(clip) host.sound.PlayOneShot(clip,.12f);
        }
    }

    void Landing(int level)
    {
        int band=level switch { 1=>0x476953, 2=>0x924e3b, 3=>0x416367, _=>0x64415a };
        var hall=new HouseMesh(transform,"Floor "+level,0,(level-3)*Rise,0);
        var parent=hall.Node.transform;
        hall.Box(6.05f,-.1f,6,7.02f,.2f,36,0x948b79,Tile,true);
        hall.Box(6.05f,Height+.11f,6,7,.22f,36,Plaster,0,true);
        hall.Box(6.05f,2.32f,-12.1f,7,4.7f,.2f,band,0,true);
        hall.Box(3.2f,4.41f,6,.1f,.1f,36,Brass);
        hall.Box(3.41f,4.41f,6,.15f,.15f,36,Trim);
        void Wall(float x,float low,float high,float direction)
        {
            float z=(low+high)*.5f,length=high-low;
            hall.Box(x,2.32f,z,.18f,4.68f,length,Plaster,0,true);
            hall.Box(x+direction*.10f,.83f,z,.06f,1.66f,length,band);
            hall.Box(x+direction*.13f,1.66f,z,.09f,.09f,length,Brass);
            hall.Box(x+direction*.12f,.1f,z,.08f,.2f,length,Trim);
        }
        if(level==3)
        {
            Wall(2.46f,-12,5.4f,1); Wall(2.46f,6.94f,24,1);
            hall.Box(2.46f,4,6.17f,.18f,1.3f,1.54f,Plaster);
            hall.Sign("HOME",2.63f,3.8f,6.17f,.065f,East);
            hall.Box(3.4f,.014f,6.18f,1.64f,.025f,2,0x643a2b,Grain);
        }
        else Wall(2.46f,-12,24,1);
        for(int i=0;i<4;i++)
        {
            float z=-7.5f+i*9;
            hall.Box(6.05f,4.56f,z,.55f,.15f,2.8f,Ink);
            for(int j=-1;j<=1;j+=2) hall.Box(6.05f+.13f*j,4.46f,z,.12f,.08f,2.63f,0xeedfb0,Glow);
            if(level!=3 && i!=2)
            {
                Wall(9.64f,z-4.5f,z+4.5f,-1);
                Window(hall,9.5f,z);
                continue;
            }
            bool flat=level==3;
            Resident who=flat ? (Resident)((int)Resident.Mara+i) :
                level==1 ? Resident.Nadia : level==2 ? Resident.Darius : Resident.Iris;
            float half=flat ? 1.03f : 1.65f;
            Wall(9.64f,z-4.5f,z-half,-1); Wall(9.64f,z+half,z+4.5f,-1);
            hall.Box(9.64f,4.17f,z,.21f,1,half*2,band,0,true);
            for(int side=-1;side<=1;side+=2)
                hall.Box(9.62f,1.85f,z+side*half,.32f,3.7f,.11f,Trim);
            string title=flat ? new[]{"MARA","ELENA  LUCA","VICTOR","ALEX"}[i] :
                level==1 ? "GROCERIES" : level==2 ? "DICE ROOM" : "TAROT";
            hall.Sign(title,9.5f,4.05f,z,.072f);
            hall.Box(8.76f,.015f,z,1.52f,.026f,2.68f,band,Grain);
            if(flat) FlatDoor(parent,who,z);
            Room(parent,who,z,band);
        }
        var guide=Point(parent,Station.Directory,Resident.Nadia,2.72f,1.26f,20.8f,.16f,2.35f,4.1f);
        guide.Node.GetComponent<LandingPoint>().Floor=level;
        guide.Box(0,1.18f,0,.14f,2.36f,4.1f,Trim);
        string[] labels={"1 SHOP MAIL","2 DICE","3 HOME","4 TAROT"};
        for(int i=0;i<4;i++)guide.Sign(labels[i],.1f,.42f+.5f*i,0,.071f,East,i+1==level?0xff963a:Cream);
        Finish(guide);
        if(level!=1) hall.Sign("F"+level,6.05f,3.36f,-11.96f,.21f,North);
        if(level==3)
        {
            // The unfashionable fern that keeps turning up in Mara's drawings.
            hall.Box(3.21f,.54f,-9.6f,.87f,1.08f,.87f,0x964a34,Grain,true,1.24f);
            hall.Box(3.21f,1.05f,-9.6f,1.14f,.15f,1.14f,0xb17444);
            for (int j=-2;j<=2;j++)
            {
                float h=1.27f-.27f*Mathf.Abs(j);
                hall.Box(3.21f,1.11f+h/2,-9.6f+j*.225f,.39f,h,.26f,0x637441,Grain,false,.27f);
                hall.Box(3.47f,1.04f+h/2,-9.6f+j*.225f,.23f,h*.77f,.21f,0x3f582b,Grain,false,.19f);
            }
        }
        if(level==1) Lobby(parent);
        Fixtures(parent,level);
        Finish(hall);
    }

    void FlatDoor(Transform floor, Resident who, float z)
    {
        // The root sits at the hinge. Both faces and the collider swing together.
        const float hinge = .83f;
        var door = Point(floor,Station.Door,who,9.64f,0,z+hinge,.16f,3.60f,1.88f);
        door.Node.GetComponent<BoxCollider>().center = new Vector3(0,1.83f,-hinge);
        door.Box(0,1.83f,-hinge,.16f,3.60f,1.88f,Wood,Grain);
        for(int side=-1;side<=1;side+=2)
        {
            for(int j=0;j<2;j++)
                door.Box(side*.081f,.94f+j*1.78f,-hinge,.03f,1.52f,1.60f,0x50342b,Grain);
            door.Box(side*.145f,1.55f,-hinge-.68f,.15f,.11f,.27f,Brass);
            door.Box(side*.11f,2.54f,-hinge,.06f,.09f,.09f,Brass);
        }
        var point = door.Node.GetComponent<LandingPoint>();
        point.Door = door.Node.AddComponent<NeighbourDoor>();
        Finish(door);
    }

    static void Window(HouseMesh room,float x,float z)
    {
        room.Box(x,2.86f,z,.07f,2.27f,3.96f,0x282e37);
        for(int j=-1;j<=1;j++)
        {
            room.Box(x-.04f,2.86f,z+1.25f*j,.036f,2.08f,1.17f,0x445667,Glow);
            for(int k=0;k<4;k++)room.Box(x-.066f,2.17f+.47f*k,z+1.25f*j,.04f,.04f,1.18f,0x262432);
        }
        room.Box(x-.13f,1.68f,z,.33f,.1f,4.14f,Cream);
    }
}
