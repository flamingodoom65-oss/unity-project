using UnityEngine;
using static HouseMesh;

public sealed partial class Tenement
{
    void Room(Transform level,Resident who,float z,int band)
    {
        var room=new HouseMesh(level,BuildingLife.Name(who),9.55f,0,z);
        var root=room.Node.transform;
        bool flat=who>=Resident.Mara && who<=Resident.Alex;
        int accent=who switch
        {
            Resident.Mara=>0x73865a, Resident.Elena=>0x995744, Resident.Victor=>0x756149,
            Resident.Alex=>0x455973, _=>band
        };
        room.Box(4.5f,-.1f,0,9,.2f,9,0x95684a,flat?Grain:Tile,true);
        room.Box(4.5f,4.76f,0,9,.22f,9,Plaster,0,true);
        room.Box(9,2.32f,0,.2f,4.68f,9,accent,0,true);
        for(int side=-1;side<=1;side+=2)
        {
            room.Box(4.5f,2.32f,side*4.45f,9,4.68f,.1f,Plaster,0,true);
            room.Box(4.5f,.14f,side*4.36f,9,.28f,.11f,Trim);
            room.Box(4.5f,2.27f,side*4.38f,9,.09f,.06f,accent);
        }
        Window(room,8.85f,0);
        room.Box(4.9f,4.29f,0,.046f,.74f,.046f,Ink);
        room.Box(4.9f,3.98f,0,1.08f,.42f,1.08f,Brass,0,false,.46f);
        room.Box(4.9f,3.76f,0,.82f,.06f,.82f,0xffdb94,Glow);
        room.Box(4.4f,.008f,0,5.3f,.014f,5.1f,accent,Grain);
        room.Box(4.4f,.018f,0,5,.014f,4.8f,Brass);
        room.Box(4.4f,.028f,0,4.89f,.014f,4.68f,accent,Grain);
        if(flat) Apartment(room,who,accent);
        else if(who==Resident.Nadia) ShopRoom(room);
        else Parlour(room,who==Resident.Darius);
        Finish(room);
        Portrait(root,who,accent);
        if(who==Resident.Elena)Portrait(root,Resident.Luca,0x427e89);
        if(flat)
        {
            bool pot=who==Resident.Alex;
            Point(root,Station.Keepsake,who,pot?4.41f:6.84f,1.38f,pot?3.75f:1.36f,
                pot?1:1.42f,who==Resident.Victor?1.12f:pot?.87f:.54f,1.31f);
        }
    }

    void Apartment(HouseMesh r,Resident who,int accent)
    {
        // Repeated plan: sleeping alcove left, galley right, sitting area at the window.
        r.Box(1.37f,1.68f,-3.22f,2.34f,3.36f,1.8f,Wood,Grain,true);
        r.Box(1.38f,1.7f,-2.31f,.054f,3.13f,.06f,Brass);
        r.Box(4.09f,1.88f,-3.26f,.19f,3.76f,2.35f,accent,0,true);
        r.Box(6.76f,.38f,-3.16f,3.71f,.76f,2,Wood,Grain,true);
        r.Box(6.76f,.83f,-3.16f,3.61f,.24f,1.96f,0xcbbe98,0,true);
        r.Box(6.25f,.99f,-3.16f,2.52f,.13f,1.94f,accent,Grain);
        r.Box(8.06f,1.04f,-3.16f,.74f,.22f,1.54f,Cream,0,false,.83f);
        r.Box(5.43f,.68f,3.79f,6.45f,1.36f,1.22f,Wood,Grain,true);
        r.Box(5.43f,1.39f,3.79f,6.53f,.12f,1.28f,Plaster,Tile);
        for(int j=0;j<5;j++)r.Box(2.91f+j*1.23f,1.13f,3.11f,.38f,.06f,.09f,Brass);
        r.Box(6.86f,.69f,1.36f,1.72f,1.38f,1.65f,Wood,Grain,true);
        switch(who)
        {
            case Resident.Mara:
                for(int i=0;i<5;i++)
                {
                    float x=3.1f+i*1.17f;
                    r.Box(x,1.67f,3.71f,.43f,.48f,.43f,0xa25434,0,false,1.3f);
                    for(int j=-1;j<=1;j++) r.Box(x+j*.2f,2.01f,3.71f,.24f,j==0?.89f:.52f,.29f,0x477046,0,false,.35f);
                }
                r.Box(6.78f,1.43f,1.33f,1.19f,.12f,.88f,Cream);
                r.Box(6.79f,1.5f,1.33f,.05f,.04f,.89f,Ink);
                for(int j=-2;j<=2;j++)
                    r.Box(6.52f,1.496f,1.29f+j*.11f,.32f-.07f*Mathf.Abs(j),.014f,.045f,0x557043);
                r.Box(7.14f,1.5f,1.33f,.037f,.045f,.74f,0xaa6731);
                break;
            case Resident.Elena:
                for(int i=0;i<3;i++)
                {
                    r.Box(5+i,2.78f,4.32f,.89f,1.13f,.03f,Cream);
                    r.Box(5+i,2.67f,4.29f,.42f,.42f,.03f,0x478374);
                    r.Box(5+i,2.99f,4.29f,.52f,.27f,.03f,accent,0,false,.1f);
                    r.Box(6.4f+.41f*i,1.57f,1.18f,.31f,.38f,.38f,i==0?Brass:i==1?accent:0x326e79);
                }
                r.Box(3.2f,1.97f,3.74f,.81f,1.05f,.76f,0xbf9168);
                r.Box(3.28f,2.58f,3.71f,.21f,.54f,.28f,0x518145);
                break;
            case Resident.Victor:
                r.Box(6.92f,1.87f,1.44f,.65f,.97f,1.36f,0x49332b,Grain);
                for(int i=0;i<7;i++) r.Box(6.57f,1.87f,1.08f+i*.12f,.05f,.68f,.057f,Brass);
                r.Box(6.53f,2.11f,1.9f,.09f,.15f,.15f,Cream);
                r.Box(6.92f,2.93f,1.83f,.022f,1.25f,.022f,Ink);
                var dial=new HouseMesh(r.Node.transform,"Weather band",6.53f,1.73f,1.92f);
                dial.Box(0,0,0,.06f,.12f,.29f,0xffbb5b,Glow);
                Finish(dial);
                radioDial=dial.Node;
                for(int i=0;i<7;i++)r.Box(4.17f+.04f*(i%3),1.48f+i*.067f,3.65f,1.26f,.06f,.76f,Plaster);
                break;
            default:
                r.Box(4.84f,1.49f,3.72f,1.95f,.09f,1.15f,Ink);
                r.Box(4.41f,1.79f,3.75f,.76f,.56f,.76f,0x738286,0,false,.93f);
                r.Box(4.41f,2.12f,3.75f,.84f,.12f,.84f,Ink);
                r.Box(4.41f,2.22f,3.75f,.24f,.1f,.19f,Wood);
                r.Box(4.41f,3.27f,4.27f,.76f,.48f,.18f,Ink);
                var timer=new HouseMesh(r.Node.transform,"Timer lamp");
                timer.Box(4.41f,3.27f,4.16f,.56f,.31f,.07f,0xffac58,Glow);
                timer.Box(4.41f,1.56f,3.75f,.91f,.048f,.91f,0xcf461b,Glow);
                Finish(timer);
                hotPlate=timer.Node;
                var wisps=new HouseMesh(r.Node.transform,"Simmer");
                for(int j=0;j<3;j++)
                    wisps.Box(.19f*(j-1),.18f*j,0,.044f,.19f,.04f,0xb7b2a1,0,false,.46f);
                Finish(wisps);
                steam=wisps.Node.transform;
                r.Box(6.83f,1.81f,1.37f,.56f,.83f,1.21f,Ink,Grain);
                r.Box(6.83f,2.26f,1.37f,.12f,.19f,.48f,Brass);
                break;
        }
    }

    void ShopRoom(HouseMesh r)
    {
        for(int side=-1;side<=1;side+=2)
        {
            r.Box(4,1.73f,side*4.23f,6.7f,3.46f,.23f,Trim);
            r.Bounds(4,1.64f,side*3.86f,6.7f,3.28f,1.04f);
            for(int row=0;row<4;row++)
            {
                float y=.43f+row*.82f;
                r.Box(4,y,side*3.86f,6.7f,.13f,1.05f,Wood);
                for(int i=0;i<12;i++)
                {
                    float x=1.03f+i*.54f;
                    int tint=side==1 ? 0x508994 : (i+row)%3==0 ? 0xb44c30 : 0xb38846;
                    r.Box(x,y+.34f,side*3.83f,.39f,.55f,.39f,tint,0,false,side==1?.69f:1);
                    r.Box(x,y+.3f,side*3.83f,.42f,.19f,.42f,Cream);
                    if(side==1)r.Box(x,y+.65f,side*3.83f,.21f,.12f,.21f,0x28425b);
                }
            }
        }
        var desk=Point(r.Node.transform,Station.Counter,Resident.Nadia,4.85f,0,0,1.4f,1.65f,4.62f);
        desk.Box(0,.78f,0,1.28f,1.56f,4.56f,Wood,Grain);
        desk.Box(0,1.6f,0,1.4f,.14f,4.62f,Cream);
        desk.Box(0,1.89f,.97f,.92f,.51f,1.15f,0x534d46,0,false,.72f);
        desk.Bounds(0,1.89f,.97f,.92f,.51f,1.15f);
        desk.Box(0,2.21f,.97f,.39f,.21f,.85f,Ink);
        desk.Box(-.2f,2.21f,.97f,.04f,.093f,.69f,0x8db880,Glow);
        desk.Box(0,2,-1.45f,.68f,.77f,.94f,0xac8153);
        desk.Sign("SHOP",-.66f,1.04f,0,.11f);
        var tape=new HouseMesh(desk.Node.transform,"Receipt roll",-.25f,2.1f,1.34f);
        tape.Box(0,0,0,.03f,.42f,.27f,Cream);
        for(int i=0;i<4;i++) tape.Box(-.021f,.06f*i,0,.015f,.018f,.21f,Ink);
        Finish(tape);
        receiptTape=tape.Node.transform;
        var fridge=desk.Node.AddComponent<AudioSource>();
        fridge.playOnAwake=false; fridge.clip=hum; fridge.loop=true;
        fridge.spatialBlend=1; fridge.volume=.054f; fridge.rolloffMode=AudioRolloffMode.Linear;
        fridge.minDistance=1; fridge.maxDistance=5;
        if(hum)fridge.Play();
        Finish(desk);
    }

    void Parlour(HouseMesh r,bool dice)
    {
        var table=Point(r.Node.transform,dice?Station.Dice:Station.Tarot,dice?Resident.Darius:Resident.Iris,
            4.5f,0,0,2.35f,1.42f,3.84f);
        table.Box(0,1.29f,0,2.35f,.2f,3.84f,Wood,Grain);
        table.Box(0,1.4f,0,2.08f,.04f,3.55f,dice?0x336344:0x492c4d);
        for(int side=-1;side<=1;side+=2)
        {
            for(int j=-1;j<=1;j+=2)table.Box(.94f*j,.64f,1.64f*side,.22f,1.28f,.22f,Trim);
            r.Box(4.55f,.54f,side*2.88f,1.13f,1.08f,1.08f,Wood,Grain,true);
            r.Box(4.55f,1.62f,side*3.34f,1.13f,1.31f,.16f,Wood,Grain,true);
            r.Box(8.13f,1.26f,side*3.25f,1.44f,2.52f,1.94f,Wood,Grain,true);
            for(int j=0;j<7;j++)r.Box(7.4f,1.88f,side*(2.53f+j*.23f),.13f,.95f,.19f,j%2==0?Brass:0x7d3831);
        }
        if(dice)
        {
            r.Sign("HOUSE DICE",8.65f,3.94f,0,.101f);
            for(int i=0;i<5;i++)
            {
                float x=2.36f+i*1.21f;
                r.Box(x,3.23f,-4.32f,.92f,1.63f,.08f,i%2==0?0x973b27:0x255050,0,false,1.19f);
                r.Box(x,3.43f,-4.25f,.53f,.52f,.062f,Brass);
            }
            for(int j=0;j<2;j++)
            {
                float x=-.34f+.52f*j,z=-.48f+.82f*j;
                table.Box(x,1.58f,z,.32f,.32f,.32f,Cream);
                for(int i=-1;i<=1;i++)table.Box(x+i*.09f,1.746f,z+i*.09f,.05f,.012f,.05f,Ink);
                table.Box(x-.163f,1.58f,z,.012f,.065f,.065f,Ink);
            }
            for(int i=0;i<12;i++) table.Box(.6f,1.44f+.042f*i,1.29f,.26f,.04f,.26f,i%2==0?Cream:0xb53628);
        }
        else
        {
            for(int side=-1;side<=1;side+=2)
            {
                r.Box(8.67f,2.94f,side*1.84f,.12f,3.04f,1.19f,0x512d44,Grain,false,.73f);
                r.Box(8.58f,2.56f,side*1.84f,.13f,.19f,1.02f,Brass);
            }
            for(int i=-3;i<=3;i++)
            {
                float drop=.6f+Mathf.Abs(i)*.21f;
                r.Box(8.44f,4.59f-drop*.5f,i*.36f,.023f,drop,.023f,Brass);
                r.Box(8.44f,4.54f-drop,i*.36f,.15f,.23f,.16f,Cream,Glow,false,.33f);
            }
            for(int i=-1;i<=1;i++)
            {
                table.Box(0,1.45f,i*.72f,.89f,.036f,.55f,Brass);
                table.Box(0,1.48f,i*.72f,.81f,.027f,.48f,0x232344);
                table.Box(0,1.5f,i*.72f,.24f,.024f,.15f,Cream);
            }
            var lights=new HouseMesh(table.Node.transform,"Evening flames");
            for(int i=0;i<4;i++)
            {
                float z=i<2?1.47f:-1.47f,x=i%2==0?.74f:-.74f;
                table.Box(x,1.76f,z,.18f,.68f,.18f,Cream);
                lights.Box(x,2.21f,z,.14f,.26f,.14f,0xffbd51,Glow,false,.08f);
            }
            Finish(lights); candles.Add(lights.Node);
        }
        Finish(table);
    }
}
