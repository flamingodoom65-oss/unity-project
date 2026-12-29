using UnityEngine;
using static HouseMesh;
using static HouseMesh.Facing;

public sealed partial class Tenement
{
    GameObject shroud, refuge, shadow, scarlet;
    int scarfOwner=-1;
    double nextShuffle;

    // Visuals are built once on first use. These silhouettes carry no interaction or
    // physics components, so they cannot impersonate an actual witness or trap a player.
    void UpdateApparitions(RunState run)
    {
        if(!visitor) return;
        var h=run.Home.Horror;
        var p=transform.InverseTransformPoint(visitor.transform.position);
        h.AtHome=p.x<2.28f && p.x>-9 && p.y>0 && p.y<4.6f && p.z>-2.5f && p.z<14.7f;

        if(h.Patrol && !shroud) BuildPatrol();
        if(shroud && shroud.activeSelf!=h.Patrol)
        {
            shroud.SetActive(h.Patrol);
            refuge.SetActive(h.Patrol);
        }

        bool watching=h.Current==Omen.TheShadow && h.Warned && h.AtHome;
        if(watching && !shadow)
        {
            var figure=new HouseMesh(transform,"At the foot of the bed",.51f,0,3.54f);
            figure.Box(0,1.56f,0,.87f,3.12f,.18f,0x151218,0,false,.53f);
            figure.Box(-.082f,3.28f,0,.39f,.66f,.22f,0x151218,0,false,.74f);
            Finish(figure);
            shadow=figure.Node;
        }
        if(watching && !run.Paused && Mathf.Abs(p.x-.51f)<1.9f && Mathf.Abs(p.z-3.54f)<1.95f)
        {
            h.Finish("The shape scattered at your approach.");
            watching=false;
        }
        if(shadow && shadow.activeSelf!=watching) shadow.SetActive(watching);

        var home=run.Home;
        int target=home.Cards.RedDay==run.Clock.Day ? home.Case.Assignment : CaseFile.Outside;
        if(scarfOwner==target) return;
        scarfOwner=target;
        if(target<0) { if(scarlet) scarlet.SetActive(false); return; }
        var host=hosts.Find(t=>(int)t.who==target);
        if(host==null) return;
        if(!scarlet)
        {
            var band=new HouseMesh(host.body,"Red wool");
            band.Box(0,2.44f,0,.86f,.18f,1.02f,0xaa3025);
            band.Box(-.465f,2.19f,.32f,.082f,.61f,.195f,0x963024);
            Finish(band);
            scarlet=band.Node;
        }
        scarlet.transform.SetParent(host.body,false);
        scarlet.SetActive(true);
    }

    void BuildPatrol()
    {
        var figure=new HouseMesh(transform,"Bandages",0,0,(float)ApartmentPatrol.Lane);
        figure.Box(0,1.66f,0,.72f,3.29f,1.18f,0x332929,0,false,.74f);
        for(int i=0;i<18;i++)
        {
            float s=i<3?.69f:i<12?.58f:i<15?.83f:.38f;
            figure.Box(-.03f*(i%3),.25f+i*.21f,0,s+.19f,.198f,s*1.6f,
                i%4==0?0x766450:i%3==0?0xa38e66:0x958565,Grain,false,.93f);
        }
        for(int side=-1;side<=1;side+=2)
        {
            figure.Box(-.16f,2.13f,.64f*side,.33f,1.68f,.27f,0x746446,Grain,false,1.26f);
            figure.Box(-.4f,1.46f,.64f*side,.24f,.72f,.195f,0x34262a);
        }
        figure.Box(-.36f,3.64f,0,.085f,.13f,.55f,Ink);
        figure.Box(-.405f,3.64f,.076f,.025f,.03f,.116f,0xf0af6c,Glow);
        Finish(figure);
        shroud=figure.Node;
        var safe=new HouseMesh(transform,"Refuge",(float)ApartmentPatrol.RefugeX,0,(float)ApartmentPatrol.RefugeZ);
        safe.Box(0,.026f,0,2.04f,.04f,1.88f,0x345553,Grain);
        for(int side=-1;side<=1;side+=2)
        {
            safe.Box(side,.05f,0,.05f,.02f,1.88f,0x9fe5ba,Glow);
            safe.Box(0,.05f,.91f*side,2,.02f,.06f,0x9fe5ba,Glow);
        }
        safe.Box(-2.14f,3.49f,0,.07f,.71f,2.23f,0x27483e);
        safe.Sign("REFUGE",-2.08f,3.5f,0,.052f,East,0xffefb4);
        Finish(safe);
        refuge=safe.Node;
    }

    internal void TrackPatrol(ApartmentPatrol patrol)
    {
        if(!shroud) BuildPatrol();
        shroud.transform.localPosition=new Vector3((float)patrol.X,0,(float)ApartmentPatrol.Lane);
        shroud.transform.localRotation=Quaternion.Euler(0,patrol.Direction<0?0:180,0);
        double now=GameSession.Current.Run.Clock.ActiveSeconds;
        if(now>=nextShuffle)
        {
            nextShuffle=now+(patrol.Listening || patrol.Seen ? .45 : .9);
            PlayFeedback(cloth);
        }
    }
}
