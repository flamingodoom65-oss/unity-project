using UnityEngine;
using static HouseMesh;
using static HouseMesh.Facing;

public sealed partial class Tenement
{
    void Stairs()
    {
        var well=new HouseMesh(transform,"Switchback");
        well.Box(2.45f,-.2f,28.5f,.2f,21,9,Plaster,0,true);
        well.Box(9.65f,-.2f,28.5f,.2f,21,9,Plaster,0,true);
        well.Box(6.05f,-.2f,33.1f,7,21,.2f,0x405458,0,true);
        well.Box(6.05f,-.2f,27,.21f,21,6,0x69645b,0,true);
        well.Box(6.05f,10.06f,28.5f,7,.2f,9,Plaster,0,true);
        for(int level=1;level<=4;level++)
        {
            float y=(level-3)*Rise;
            well.Box(6.05f,y+4.3f,24,7,.65f,.2f,Trim,0,true);
            well.Sign("F"+level,6.05f,y+4.3f,23.85f,.08f,South);
            if(level<4) well.Sign("UP "+(level+1),4.3f,y+4.3f,23.85f,.074f,South);
            else well.Box(4.3f,y+2,24.1f,3.5f,4,.2f,Plaster,0,true);
            if(level>1) well.Sign("DOWN "+(level-1),7.8f,y+4.3f,23.85f,.074f,South);
            else well.Box(7.8f,y+2,24.1f,3.5f,4,.2f,Plaster,0,true);
            if(level==4) break;
            well.Box(6.05f,y+2.49f,31.5f,7,.22f,3,0x837766,Tile,true);
            well.Sign(level+" - "+(level+1),6.05f,y+5,32.95f,.14f,South);
            well.Box(6.05f,y+6.53f,32.9f,2.4f,.24f,.13f,0xecc285,Glow);
            Flight(well,4.3f,y,1);
            Flight(well,7.8f,y+Rise,-1);
        }
        Finish(well);
    }

    // Treads share a continuous ramp collider so the rigidbody never hits a riser.
    void Flight(HouseMesh well,float x,float y,int direction)
    {
        const int steps=15;
        const float dz=6f/steps, dy=Rise*.5f/steps;
        for(int i=0;i<steps;i++)
        {
            float z=24+(i+.5f)*dz,top=y+direction*(i+.5f)*dy;
            well.Box(x,top-.125f,z,3.45f,.25f,dz,0x80766b);
            well.Box(x,top+.001f,z-direction*.17f,3.45f,.01f,.056f,Brass);
            if(i%3==0)well.Box(x-1.6f,top+1.26f,z,.18f,.18f,.1f,Trim);
        }
        float length=Mathf.Sqrt(36+Rise*Rise*.25f);
        float angle=-direction*Mathf.Atan2(Rise*.5f,6)*Mathf.Rad2Deg;
        var ramp=new GameObject(direction>0?"Up flight":"Return flight");
        ramp.transform.SetParent(well.Node.transform,false);
        ramp.transform.localPosition=new Vector3(x,y+direction*Rise*.25f,27);
        ramp.transform.localRotation=Quaternion.Euler(angle,0,0);
        var box=ramp.AddComponent<BoxCollider>();
        box.center=new Vector3(0,-.105f,0);
        box.size=new Vector3(3.5f,.21f,length);
        var rail=new HouseMesh(ramp.transform,"Bannister");
        rail.Box(-1.6f,1.19f,direction*.52f,.095f,.095f,length,Brass);
        // Keep the rail in the owning static batch's lifetime.
        Finish(rail);
    }
}
