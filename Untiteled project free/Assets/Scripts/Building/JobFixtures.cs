using System.Collections.Generic;
using UnityEngine;
using static HouseMesh;
using static HouseMesh.Facing;

public sealed partial class Tenement
{
    readonly List<(GameObject node,TaskSite site)> tasks=new();
    GameObject delivery;
    int lastMailCheck=-1;

    void UpdateTasks(RunState run)
    {
        foreach(var task in tasks)
        {
            bool shown=run.Home.Jobs.Needed(task.site);
            if(task.node.activeSelf!=shown) task.node.SetActive(shown);
        }
        int second=(int)run.Clock.WorldSeconds;
        if(second==lastMailCheck) return;
        lastMailCheck=second;
        bool ready=false;
        foreach(var receipt in run.Home.Stock.Orders)
            if(receipt.Arrived(run.Clock.WorldSeconds)) { ready=true; break; }
        delivery.SetActive(ready);
    }

    void Fixtures(Transform floor,int level)
    {
        if(level==1)
        {
            var kit=Point(floor,Station.Mop,Resident.Nadia,3.04f,0,14.55f,.81f,2.77f,.81f);
            kit.Box(0,.37f,0,.81f,.72f,.81f,0x855536,0,false,1.1f);
            kit.Box(0,.71f,0,.85f,.04f,.85f,Ink);
            kit.Box(0,1.7f,0,.095f,2.46f,.095f,Wood);
            kit.Box(0,2.65f,0,.14f,.54f,.14f,0xcc8c3d);
            kit.Sign("MOP",.42f,.44f,0,.047f,East);
            Finish(kit);
            var mail=new HouseMesh(floor,"Parcel waiting",3.53f,0,2.73f);
            mail.Box(0,.34f,0,.82f,.68f,.89f,0xb28955);
            mail.Box(0,.35f,0,.85f,.7f,.13f,Cream);
            mail.Box(0,.711f,.24f,.45f,.01f,.26f,Cream);
            delivery=mail.Node;
            Finish(mail);
            for(int i=0;i<3;i++)
            {
                var dirt=Point(floor,Station.Spill,Resident.Nadia,5.8f,0,-6+i*11,2.22f,.035f,1.8f);
                dirt.Node.GetComponent<LandingPoint>().Site=(TaskSite)((int)TaskSite.SpillA+i);
                dirt.Box(0,.015f,0,1.91f,.02f,1.23f,0x432618,Grain);
                dirt.Box(.19f,.021f,0,.88f,.022f,1.78f,0x472b1e);
                for(int j=0;j<7;j++)dirt.Box(-.81f+j*.27f,.034f,(j%3-1)*.52f,.13f,.01f,.16f,0xb47c33);
                dirt.Node.SetActive(false);
                tasks.Add((dirt.Node,dirt.Node.GetComponent<LandingPoint>().Site));
                Finish(dirt);
            }
        }
        if(level==2)
        {
            var shelf=Point(floor,Station.Parcel,Resident.Darius,3.18f,0,10.5f,1,1.62f,3.4f);
            shelf.Box(0,.76f,0,.96f,1.52f,3.37f,Wood,Grain);
            shelf.Box(0,1.56f,0,1.01f,.13f,3.41f,Brass);
            shelf.Sign("PARCELS",.52f,1,0,.085f,East);
            shelf.Box(0,1.94f,1,.68f,.67f,1.12f,0x977855);
            shelf.Box(0,1.94f,1,.71f,.69f,.14f,Cream);
            Finish(shelf);
        }
        if(level==4)
        {
            var phone=Point(floor,Station.Phone,Resident.Iris,2.94f,1.26f,10.5f,.64f,1.92f,1.57f);
            phone.Box(0,.94f,0,.59f,1.89f,1.54f,0x793329);
            phone.Box(.33f,.92f,.51f,.3f,1.28f,.22f,Ink);
            for(int j=0;j<2;j++)phone.Box(.42f,.37f+1.12f*j,.35f,.34f,.3f,.42f,Ink);
            for(int i=0;i<12;i++)
                phone.Box(.31f,.42f+i/3*.22f,-.5f+i%3*.22f,.11f,.17f,.17f,Brass);
            for(int j=0;j<3;j++)
                phone.Box(.32f,1.49f,-.52f+j*.24f,.06f,.15f,.14f,j==0?0xff5945:j==1?0x4ab7f7:0xffb335,Glow);
            phone.Sign("PHONE",.26f,2.21f,0,.086f,East);
            Finish(phone);
        }
    }
}
