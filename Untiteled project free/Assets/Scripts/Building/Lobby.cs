using UnityEngine;
using static HouseMesh;
using static HouseMesh.Facing;

public sealed partial class Tenement
{
    void Lobby(Transform floor)
    {
        var mail=Point(floor,Station.Mail,Resident.Nadia,2.92f,1.03f,2.7f,.63f,2.2f,4.5f);
        mail.Box(0,1.1f,0,.62f,2.2f,4.48f,Ink);
        for(int i=0;i<12;i++)
        {
            float y=.39f+.71f*(i/4),z=-1.65f+1.1f*(i%4);
            mail.Box(.32f,y,z,.06f,.66f,1.04f,i==5?Brass:0x566162);
            mail.Box(.37f,y+.12f,z,.05f,.075f,.81f,Ink);
            mail.Box(.38f,y-.14f,z+.31f,.066f,.1f,.1f,Brass);
            mail.Box(.37f,y-.15f,z-.16f,.06f,.18f,.37f,Cream);
        }
        mail.Sign("POST",.36f,2.55f,0,.1f,East);
        Finish(mail);
        var board=Point(floor,Station.Board,Resident.Nadia,2.76f,1.12f,11.3f,.24f,2.35f,4.25f);
        board.Box(0,1.18f,0,.21f,2.35f,4.25f,Trim);
        board.Box(.12f,1.18f,0,.04f,2.16f,4.07f,0x89593e,Grain);
        for(int i=0;i<5;i++)
        {
            float y=.89f+.33f*(i%2),z=(i-2)*.77f;
            board.Box(.15f,y,z,.028f,1.17f,.68f,i==1?0xcc985a:Cream);
            board.Box(.18f,y+.51f,z,.05f,.08f,.08f,0x922c20);
            for(int j=0;j<4;j++)board.Box(.17f,y+.24f-.16f*j,z,.018f,.035f,.46f,Wood);
        }
        board.Sign("NOTICES",.14f,2.69f,0,.1f,East);
        Finish(board);
        var gate=Point(floor,Station.Exit,Resident.Nadia,6.05f,0,-11.85f,3.3f,3.9f,.23f);
        gate.Box(0,1.9f,0,3.3f,3.8f,.2f,Trim);
        for(int j=-1;j<=1;j+=2)
        {
            gate.Box(j*.81f,2.47f,.11f,1.4f,2.17f,.06f,0x41586b,Glow);
            gate.Box(j*.81f,1.59f,.23f,1.54f,.09f,.12f,Brass);
        }
        gate.Sign("EXIT",0,3.19f,.17f,.093f,North);
        Finish(gate);
    }
}
