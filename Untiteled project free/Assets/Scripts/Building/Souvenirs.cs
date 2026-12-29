using UnityEngine;
using static HouseMesh;

// Hand-cut silhouettes shared by the inspection screen and the apartment's shadow boxes.
// Dots are empty. The other three marks are brass, enamel and ivory.
internal static class Souvenirs
{
    static readonly string[] Patterns={
        "..++...++../..+o+.+o+../..+o+.+o+../...+++++.../..+++++++../..+#+++#+../...++o++.../..o+ooo+o../...+++++.../..++...++..",
        ".......##../......#..#./###########/#+#o#+#o#+#/###########/#o#+#o#+#o#/###########/#+#ooooo#+#/###########",
        "..#######../..#++++o#../..#######../..#ooooo#../..#######../..#.++..#../..#+..+.#../..#.++..#../..#....o#../..#######..",
        "....ooo..../...o+++o.../...o#o#o.../....ooo..../..##o+o##../.#.ooooo.#./.+..###..+./....o.o..../...o...o.../..##...##..",
        "..#######../..#ooo++#../..#+ooo+#../..#+oooo#../..#######../..#oo+oo#../..#+oooo#../..#+o++o#../..#ooooo#../..#######..",
        ".........++/........++./.......++../......++.../..#..++..../...#++...../...o#....../..o..#...../.o........./#..........",
        "...+++++.../...+.+.+.../...+++++.../....+.+..../.#+++++++#./.+.++#++.+./.+..+++..+./....#+#..../...+.+.+.../..++...++..",
        "...+++++.../..o#####o../..ooooooo../..ooo++oo../..oo+oooo../..ooo++oo../..oooo+oo../..oo++ooo../..ooooooo../...+++++...",
        "...oo#oo.../.o#oo#oo#o./.oo#o#o#oo./ooo#o#o#ooo/ooo#o#o#ooo/###########/ooo#o#o#ooo/ooo#o#o#ooo/.oo#o#o#oo./.o#oo#oo#o./...oo#oo...",
        ".....+...../....o+...../....o+o..../....oo...../.###.###.../.++#.#o#.../....####.../...##++##../...#+####../...#+####../...######..",
        "....ooo..../...o+++o.../...o+.+o.../...ooooo.../....###..../.ooo#+#ooo./o+++###+++o/o+.+o.o+.+o/o+++o.o+++o/.ooo...ooo.",
        ".....#...../..o..+..o../..o..+..o../..#..+..#../..#..+..#../..#..+..#../..##.+.##../...o#+#o.../....###..../....+.+....",
        "....###..../..##+++##../.#+oo+oo+#./.#ooo+ooo#./#+ooo+ooo+#/#+ooo++oo+#/#+ooooo+o+#/.#ooooooo#./.#+oo+oo+#./..##+++##../....###....",
        ".+........+/..+...#..+./...+.#o#.../.###oooo##./..ooooooo../.##ooooo##./...oo#oo.../...o###o.../..##...##../..o....o...",
        ".....#...../..##.#.##../...#####.../.ooo###ooo./oo++ooooooo/oo+oooooooo/ooooooooooo/ooooooooooo/.ooooooooo./..ooooooo..",
        "....ooo..../..o+++++o../.o++ooo++o./.o+oo++o+o./.o+o++oo+o./.o++ooo++o./..o+++++o../....ooo..../.....+...../.....+...../.....+.....",
        "..#.....#../...#...#.../....o+o..../.#.ooooo.#./..#oo#oo#../...oo#oo.../.##oo#oo##./...oo#oo.../..#oo#oo#../.#..ooo..#.",
        ".#........./.#+++....../.#++oo+ooo#/.#o+oo+ooo#/.#ooo+oo+o#/..########./..#......#.",
        ".....#...../..#.#+#.#../..##ooo##../..#ooooo#../..#ooooo#../..#ooooo#../.#ooooooo#./.#+++++++#./..#######../..#.....#..",
        ".........+./........+../.........+./........+../.........../##++++++oo#/##++++++oo#",
        "..#######../.#########./.##.....##./....ooo..../...o+++o.../..o+#o#+o../..o+ooo+o../.ooo+++ooo./.ooooooooo./.#########.",
        "..#######../..#ooooo#../..#o+++o#../..#o+#+o#../..#o+++o#../..#ooooo#../..#######../..#++.++#../..#######../..#.....#..",
        "..#######../..#ooooo#../..#o+o+o#../..#ooooo#../..#+ooo+#../..#o+++o#../..#oooo+#../..#ooooo#../..#ooooo#../..#######..",
        ".######..../.#+ooo#..../.#+ooo#..../.######..../....#######/...#++++++#/....#####../.....###.../....#####..",
        "....+++..../...+###+.../...+###+.../....###..../..#######../..#+####+../...#+###.../...#+###.../..#######../.+++++++++.",
        "....ooo..../...o+o+o.../...ooooo##./..oo+++o.../.ooooooo.../oo+ooooo.../.oo+ooo..../..oooo...../..#.#....../.#########.",
        "....###..../...#+++#.../...#+++#.../..#+++++#../..ooooooo../.#########./+++++++++++/..#######..",
        ".#...+...#./..#.#+#.#../..##+o+##../..#o+++o#../..#oo+oo#../..#ooooo#../.##+++++##./.#ooooooo#./..#######../..##...##.."
    };
    static readonly int[] Enamel={
        0xd9897c,0x68c9ba,0x849498,0x934740,0x997362,0x944225,0xb5ab94,0x9b3024,
        0xdf7334,0xe4481b,0x499a99,0xca735a,0x7d4834,0xc3576d,0xc83127,0xd55985,
        0x94563b,0xcd7898,0x824957,0xc87424,0x812d24,0x554063,0x7e5439,0xc69843,
        0xc49951,0x728a6c,0x9e4523,0x593669
    };

    internal static void Draw(int id,System.Action<int,int,int,int> block)
    {
        string[] rows=Patterns[id].Split('/');
        for(int row=0;row<rows.Length;row++)
        {
            string line=rows[row];
            for(int i=0;i<line.Length;i++)
            {
                char c=line[i];
                if(c=='.') continue;
                int start=i;
                while(i+1<line.Length && line[i+1]==c) i++;
                block(start,rows.Length/2-row,i-start+1,c=='+'?0xffe6bc:c=='#'?0xb3854b:Enamel[id]);
            }
        }
    }
}

public sealed partial class Tenement
{
    GameObject tank;
    Transform snakeHead;
    readonly GameObject[] pieces=new GameObject[CollectionBook.Count];
    readonly int[] mounted=new int[3];

    void UpdateRoom(RunState run,CollectionBook book)
    {
        if(book==null) return;
        if(run.Home.Stock.Snake && !tank) BuildTank();
        if(tank && !run.Paused)
        {
            float t=(float)run.Clock.ActiveSeconds;
            snakeHead.localPosition=new Vector3(.27f+.055f*Mathf.Sin(t*1.6f),.51f+.034f*Mathf.Sin(t*2.7f),-.08f);
        }
        // Unmount first. Moving an item between two occupied slots must not hide it.
        for(int i=0;i<3;i++)
            if(mounted[i]!=0 && mounted[i]!=book.Slots[i])
            {
                pieces[mounted[i]-1].SetActive(false);
                mounted[i]=0;
            }
        for(int i=0;i<3;i++)
        {
            if(mounted[i]==book.Slots[i]) continue;
            int id=book.Slots[i]-1;
            if(!pieces[id])
            {
                var casework=new HouseMesh(transform,CollectionBook.Names[id]);
                casework.Box(0,0,0,1.42f,1.55f,.08f,Brass,Grain);
                casework.Box(0,0,.05f,1.31f,1.44f,.055f,Ink);
                casework.Box(0,0,.09f,1.19f,1.32f,.039f,0x42322a);
                Souvenirs.Draw(id,(x,y,width,color)=>
                    casework.Box((5-x-(width-1)*.5f)*.093f,y*.093f,.135f,width*.093f,.093f,.074f,color,Grain));
                Finish(casework);
                pieces[id]=casework.Node;
            }
            pieces[id].transform.localPosition=new Vector3(-5.36f+2.06f*i,3.15f,-2.31f);
            pieces[id].SetActive(true);
            mounted[i]=id+1;
        }
    }

    void BuildTank()
    {
        var cage=Point(transform,Station.Tank,Resident.Nadia,-2.23f,0,3.14f,2.1f,2.59f,1.02f);
        cage.Box(0,.69f,0,1.93f,1.38f,.94f,0x563928,Grain);
        cage.Box(0,1.43f,0,2.14f,.13f,1.13f,0x2d2822);
        cage.Box(0,1.98f,.48f,2.07f,1,.08f,0x293f36,Grain);
        cage.Box(0,2.56f,0,2.14f,.12f,1.13f,0x383931);
        cage.Box(0,2.48f,0,1.66f,.05f,.24f,0xe5b46d,Glow);
        for(int i=-1;i<=1;i+=2)
            for(int j=-1;j<=1;j+=2) cage.Box(i,1.97f,.49f*j,.092f,1.17f,.08f,Brass);
        for(int i=0;i<15;i++) cage.Box(-.89f+.127f*i,1.57f,0,.13f,.13f+(i%3)*.035f,.92f,0x685239,Grain);
        for(int i=0;i<12;i++)
            cage.Box(-.63f+.083f*i,1.71f+.012f*i,.21f*Mathf.Sin(i*.64f),.17f,.13f,.16f,i%3==0?0xcaaa6e:0x68845b);
        cage.Box(.29f,1.91f,-.076f,.14f,.4f,.16f,0x68845b);
        cage.Sign("RIBBON",0,1.12f,-.515f,.041f,Facing.South);
        Finish(cage);
        tank=cage.Node;
        var head=new HouseMesh(tank.transform,"Ribbon");
        head.Box(0,1.57f,0,.27f,.17f,.29f,0x89985d);
        head.Box(0,1.52f,-.03f,.25f,.07f,.27f,0xdcc389);
        for(int i=-1;i<=1;i+=2) head.Box(.089f*i,1.59f,-.14f,.056f,.054f,.055f,Ink);
        Finish(head);
        snakeHead=head.Node.transform;
    }
}
