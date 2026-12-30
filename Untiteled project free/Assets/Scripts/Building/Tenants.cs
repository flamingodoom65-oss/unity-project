using UnityEngine;
using static HouseMesh;

public sealed partial class Tenement
{
    internal Texture2D PortraitOf(Resident who) => hosts.Find(actor => actor.who == who)?.portrait;

    // This encounter has no figure in the scene. Keep his eyes in the shadow of the brim.
    Texture2D liftPortrait;
    internal Texture2D ManByLift()
    {
        if(liftPortrait) return liftPortrait;
        var man=new HouseMesh(transform,"Man by the lift");
        man.Box(0,2.26f,0,.68f,.55f,1.14f,0x28232a,0,false,.81f);
        man.Box(0,2.56f,0,.35f,.48f,.36f,0x47312a);
        man.Box(-.05f,2.83f,0,.52f,.64f,.43f,0x976f54,0,false,1.18f);
        man.Box(.18f,2.87f,0,.33f,.53f,.62f,Ink);
        man.Box(-.08f,2.99f,0,.58f,.33f,.60f,0x211c20);
        man.Box(-.37f,2.78f,0,.12f,.18f,.09f,0x795442,0,false,.52f);
        man.Box(-.33f,2.63f,0,.05f,.036f,.16f,Ink);
        man.Box(-.05f,3.10f,0,1.02f,.065f,1.01f,0x17151a);
        man.Box(0,3.24f,0,.73f,.29f,.71f,0x30292b,0,false,.78f);
        man.Box(0,3.16f,0,.72f,.06f,.70f,0x76513a);
        for(int side=-1;side<=1;side+=2)
            man.Box(0,2.50f,side*.33f,.67f,.42f,.20f,0x3e3535,0,false,.63f);
        liftPortrait=Headshot.Make("Man by the lift",man);
        Destroy(man.Node);
        return liftPortrait;
    }

    void Portrait(Transform room,Resident who,int coat)
    {
        bool old=who==Resident.Victor, iris=who==Resident.Iris, dealer=who==Resident.Darius;
        var body=Point(transform,Station.Host,who,0,0,0,.77f,3.04f,1.05f);
        var actor=new Tenant { who=who, body=body.Node.transform, centre=room.localPosition.z,
            room=room, bounds=body.Node.GetComponent<BoxCollider>() };
        if (who==Resident.Luca)
        {
            actor.body.localScale=Vector3.one*.64f;
            body.Box(.36f,1.98f,0,.42f,1.02f,.82f,0x23666a);
            body.Box(.56f,1.85f,0,.17f,.44f,.67f,0xb86532);
            body.Box(-.13f,3.16f,0,.91f,.17f,.75f,0xa54a32);
            body.Box(.03f,3.28f,0,.67f,.23f,.65f,0xb15536,0,false,.77f);
        }
        const int boots=0x2d2525;
        int skin=who==Resident.Alex || who==Resident.Nadia ? 0xb47c59 : 0xd7a079;
        int hair=old?0xbbb2a4:who==Resident.Mara?0x743c26:Ink;
        float width=dealer?1.06f:.9f;
        body.Box(0,.034f,0,.92f,.01f,1.08f,0x382d2a);
        var arm=new HouseMesh(body.Node.transform,"Sleeve",0,2.38f,width*.58f);
        arm.Box(0,-.46f,0,.33f,.92f,.26f,coat,0,false,1.19f);
        arm.Box(-.08f,-1,0,.27f,.32f,.2f,skin,0,false,.86f);
        if(iris || who==Resident.Mara || who==Resident.Nadia)
            arm.Box(-.23f,-.89f,0,.045f,.46f,.34f,Cream);
        if(dealer)arm.Box(-.24f,-.96f,0,.17f,.17f,.17f,Cream);
        Finish(arm);
        for(int side=-1;side<=1;side+=2)
        {
            float s=side*.22f;
            var leg=new HouseMesh(actor.body,"Leg",0,1.49f,s);
            leg.Box(-.09f,-1.385f,0,.62f,.21f,.31f,boots);
            leg.Box(0,-.65f,0,.38f,1.36f,.3f,0x35323b,0,false,1.34f);
            Finish(leg);
            if(side<0)actor.left=leg.Node.transform;
            else actor.right=leg.Node.transform;
            if(side>0) continue;
            body.Box(0,1.92f,side*width*.58f,.33f,.92f,.26f,coat,0,false,1.19f);
            body.Box(-.08f,1.38f,side*width*.58f,.27f,.32f,.2f,skin,0,false,.86f);
        }
        body.Box(0,1.94f,0,.62f,1.08f,width*.88f,coat,0,false,1.22f);
        body.Box(0,2.52f,0,.35f,.35f,.35f,skin);
        body.Box(-.055f,2.84f,0,.52f,.61f,.48f,skin,0,false,1.16f);
        body.Box(.01f,3.141f,0,.68f,.19f,.63f,hair,0,false,.78f);
        body.Box(.205f,2.91f,0,.27f,.44f,.61f,hair);
        body.Box(-.356f,2.78f,0,.112f,.15f,.093f,skin,0,false,.54f);
        body.Box(-.338f,2.66f,0,.032f,.037f,.17f,0x793f36);
        for(int i=-1;i<=1;i+=2)
        {
            body.Box(-.35f,2.88f,i*.124f,.033f,.052f,.103f,Ink);
            body.Box(-.353f,2.96f,i*.124f,.03f,.031f,.136f,hair);
            if(old)body.Box(-.37f,2.86f,i*.124f,.03f,.11f,.17f,0x70747c);
        }
        if(iris || who==Resident.Mara || who==Resident.Elena)
        {
            body.Box(.26f,2.62f,0,.31f,.85f,.74f,hair,0,false,.79f);
            body.Box(0,1.07f,0,.87f,iris?1.7f:1.04f,1.21f,coat,0,false,.71f);
            body.Box(-.39f,2.23f,0,.045f,.22f,.13f,Brass);
        }
        if(who==Resident.Nadia)
        {
            body.Box(-.384f,1.73f,0,.073f,1.28f,.83f,Plaster,0,false,.75f);
            body.Box(-.425f,1.49f,0,.03f,.32f,.54f,Wood);
            body.Box(.27f,3.15f,0,.34f,.31f,.38f,hair);
        }
        if(iris)
        {
            for(int i=-1;i<=1;i+=2)
            {
                body.Box(-.04f,2.75f,.334f*i,.58f,1.03f,.16f,Ink,0,false,.74f);
                body.Box(-.34f,2.67f,.33f*i,.061f,.19f,.062f,Brass);
            }
            body.Box(.03f,3.257f,0,.68f,.18f,.76f,0x431d39,0,false,.69f);
            body.Box(-.347f,3.10f,0,.04f,.086f,.63f,Brass);
        }
        if(dealer)
        {
            body.Box(-.3f,2.56f,0,.28f,.21f,.54f,Ink,0,false,1.13f);
            body.Box(-.369f,2.73f,0,.069f,.05f,.31f,Ink);
            body.Box(.045f,3.256f,0,.54f,.16f,.56f,Ink,0,false,.63f);
            for(int j=0;j<4;j++)body.Box(-.386f,1.71f+.17f*j,0,.04f,.061f,.9f,Brass);
        }
        if(who==Resident.Alex)body.Box(-.387f,2,0,.053f,.84f,.105f,Ink);
        if(old)body.Box(-.281f,2.56f,0,.18f,.24f,.41f,hair,0,false,1.24f);
        var source=body.Node.AddComponent<AudioSource>();
        source.playOnAwake=false; source.spatialBlend=1; source.rolloffMode=AudioRolloffMode.Linear;
        source.minDistance=1;source.maxDistance=5.1f;
        source.pitch=.84f+.053f*(int)who;
        actor.sound=source;
        actor.sleeve=arm.Node.transform;
        actor.carry=Belongings(actor.sleeve,who);
        if(who==Resident.Elena)parentActor=actor;
        actor.portrait=Headshot.Make(who.ToString(),body,arm);
        hosts.Add(actor);
        Finish(body);
    }
}
