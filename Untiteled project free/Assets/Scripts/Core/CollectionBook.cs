using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;

// IDs are permanent. 0..15 are random collectibles. The rest are earned directly.
[Serializable]
public sealed class CollectionBook
{
    public const int Drops=16, Count=28;
    public static readonly string[] Names={
        "Toy bunny","Glow keyboard","Tower PC","Action figure","Rusty fridge",
        "Display katana","Skeleton","Soda can","Basketball","Gold lighter","Spinner",
        "Butterfly prop","Wall clock","Graffiti","Tomato","Lollipop",
        "Acrobat roach","Floral bed","Throne chair","Gold cigarette","Lobby phone","Tarot cabinet",
        "Friendly door","Golden toilet","Gold statue","Smiling bird","Straw hat","Royal chair"
    };
    public static readonly string[] Badges={
        "Survivor","How About Another?","I Deserve a Vacation","Hawkeye","Face the Unknown",
        "King of Cards","The Good Man","The Unshaken","Curious Neighbor","The Sneak","The Lucky","The King"
    };
    public static readonly string[] Goals={
        "Reach Day 100","Reach Day 7","Reach Day 30","Solve the pass mystery",
        "Complete the optional conversation with Him","Reveal all fifteen cards","Reach 100 social",
        "Reach Day 30 and clear a disturbance","Inspect a keepsake and ask politely about it",
        "Befriend the manager","Draw three cards without harmful effects","Finish an eligible run at 1,500"
    };
    public static readonly string[] Rarities={"Common","Rare","Epic","Legendary","Achievement"};
    public static readonly string[] Walls={"Desk","Centre","Bedside"};
    public static int Rarity(int id)=>id<5?0:id<8?1:id<11?2:id<16?3:4;
    // The draft Rare row totalled 95. Assign its remaining five points to Rare.
    static readonly int[,] Weights={
        {50,35,15,0},{45,35,20,0},{40,40,19,1},{30,40,25,5},{20,30,40,10}
    };
    public static int Odds(int tier,int rarity)=>Weights[tier,rarity];
    public static int Category(int tier,int percentile)
    {
        if((uint)tier>=5 || (uint)percentile>=100) throw new ArgumentOutOfRangeException();
        for(int i=0;i<4;i++) if((percentile-=Weights[tier,i])<0) return i;
        throw new InvalidOperationException();
    }

    public int Owned, Stamps;
    public int[] Slots=new int[3]; // one based, zero is empty
    public List<string> Completed=new List<string>();
    public List<int> Boxes=new List<int>();
    public RunReport Last;
    public double[] BestTimes=new double[ModeRules.Courses];

    void RecordCourse(RunState run,RunReport report)
    {
        if(!run.Home.Rules.Timed || !report.Eligible) return;
        report.Eligible=false;
        int course=ModeRules.Course(run.Seed);
        var h=run.Home;
        var file=h.Case;
        if(course<0 || h.Practice || h.Evicted || h.Record.Arrested || h.Record.PartialHistory ||
            file.ResolvedDay!=run.Clock.Day || !file.Both || file.DispatchDay<3 ||
            !(h.Elapsed>0) || run.Clock.ActiveSeconds<=0 || !new Checkpoint(run).Valid()) return;
        var original=new RunState(run.Seed,mode:RunMode.Speedrun).Home.Case;
        if(file.Assignment!=original.Assignment || file.Manager!=original.Manager) return;
        report.Ranked=report.Eligible=true;
        if(BestTimes[course]>0 && h.Elapsed>=BestTimes[course]) return;
        BestTimes[course]=h.Elapsed;
        report.Best=true;
    }

    public uint DrawState;
    public bool NoEchoes, Waiting;
    public bool Has(int id)=>(uint)id<Count && (Owned&(1<<id))!=0;

    public bool Remember(RunState run)
    {
        var h=run.Home;
        var r=h.Record;
        if(r.Trial || run.Stats==null) return false;
        int day=run.Clock.Day, old=Owned;
        void Award(int i,bool earned) { if(earned) Owned|=1<<(Drops+i); }
        Award(0,day>=100); Award(1,day>=7); Award(2,day>=30);
        Award(3,h.Case.Solved);
        Award(4,r.HeardHim);
        Award(5,h.Cards.Seen==(1<<Fortune.Count)-1);
        Award(6,r.AllFriends || run.Stats.Social>=100);
        Award(7,day>=30 && r.CasesEscaped>0);
        Award(8,(h.Case.Objects&h.Case.Explained)!=0);
        Award(9,r.ManagerFriendly || h.FriendlyManager);
        Award(10,r.Lucky);
        r.NewBadges|=(Owned & ~old)>>Drops;
        return old!=Owned;
    }

    // Only the first finish of a given run can add a box, even after reloading a backup.
    public RunReport Finish(RunState run,Ending outcome)
    {
        var result=RunReport.Build(run,outcome);
        if(result.Trial || Completed.Contains(result.Id))
        {
            result.Eligible=false;
            return result;
        }
        RecordCourse(run,result);
        Remember(run);
        if(result.Eligible)
        {
            Boxes.Add(result.Tier);
            if(result.Tier==4 && !Has(Count-1))
            {
                Owned|=1<<(Count-1);
                run.Home.Record.NewBadges|=1<<11;
            }
        }
        Completed.Add(result.Id);
        result.Achieved=run.Home.Record.NewBadges;
        Waiting=true;
        Last=result;
        return result;
    }

    // A separate persistent stream leaves the role, dice, visual and event streams untouched.
    public int Open()
    {
        if(Boxes.Count==0) return -1;
        var random=new RunRandom(DrawState==0?(uint)Guid.NewGuid().GetHashCode():DrawState);
        int tier=Boxes[0];
        Boxes.RemoveAt(0);
        int category=Category(tier,random.Next()%100);
        var pool=new List<int>();
        for(int i=0;i<Drops;i++) if(!Has(i) && Rarity(i)==category) pool.Add(i);
        int result=-2;
        if(pool.Count==0) Stamps++;
        else
        {
            result=pool[random.Next()%pool.Count];
            Owned|=1<<result;
        }
        DrawState=random.State;
        return result;
    }

    public bool Redeem(int id)
    {
        if((uint)id>=Drops || Has(id) || Stamps<3) return false;
        Stamps-=3;
        Owned|=1<<id;
        return true;
    }

    public bool Place(int slot,int id)
    {
        if((uint)slot>=3 || id!= -1 && !Has(id)) return false;
        for(int i=0;i<3;i++) if(Slots[i]==id+1) Slots[i]=0;
        Slots[slot]=id+1;
        return true;
    }

    public bool Valid()
    {
        if(BestTimes==null || BestTimes.Length!=ModeRules.Courses ||
            Array.Exists(BestTimes,t=>!(t>=0 && t<1e11))) return false;
        if(Last!=null && ((uint)Last.Mode>2 || !(Last.Elapsed>=0 && Last.Elapsed<1e11) ||
            Last.Mode==RunMode.Speedrun && ModeRules.Course(Last.Seed)<0)) return false;
        if((uint)Owned>=1<<Count || Stamps<0 || Slots==null || Slots.Length!=3 ||
            Completed==null || Boxes==null || Boxes.Count>Completed.Count ||
            Completed.Exists(string.IsNullOrEmpty) || new HashSet<string>(Completed).Count!=Completed.Count ||
            Boxes.Exists(n=>(uint)n>=5)) return false;
        if(Completed.Count==0 ? Waiting || Last!=null : Last==null || Last.Id!=Completed[Completed.Count-1] ||
            (uint)Last.Outcome>=RunReport.Titles.Length || Last.Lines==null || Last.Lines.Length==0) return false;
        int placed=0;
        foreach(int slot in Slots)
        {
            if(slot==0) continue;
            if(!Has(slot-1) || (placed&(1<<slot))!=0) return false;
            placed|=1<<slot;
        }
        return true;
    }
}

// This file is independent of bed checkpoints. Keep a second copy of the latest
// claim state so a damaged primary cannot make an opened box available again.
public sealed class CollectionFile
{
    readonly string path;
    static readonly XmlSerializer Format=new XmlSerializer(typeof(CollectionBook));
    public CollectionFile(string directory) { path=Path.Combine(directory,"collection.xml"); }
    static CollectionBook Read(string file)
    {
        try
        {
            if(!File.Exists(file)) return null;
            using var input=File.OpenRead(file);
            var book=(CollectionBook)Format.Deserialize(input);
            return book!=null && book.Valid()?book:null;
        }
        catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException)
        { return null; }
    }

    public string Recovery { get; private set; }="";
    bool preserveBroken;
    public CollectionBook Load()
    {
        Recovery="";
        preserveBroken=false;
        var book=Read(path);
        if(book!=null) return book;
        book=Read(path+".bak");
        if(book!=null)
        {
            Recovery="Collection restored from backup.";
            return book;
        }
        preserveBroken=File.Exists(path) || File.Exists(path+".bak");
        if(preserveBroken) Recovery="Collection unreadable. Starting a fresh profile.";
        return new CollectionBook();
    }

    void PreserveOriginals()
    {
        if(!preserveBroken) return;
        string suffix=".unreadable-"+Guid.NewGuid().ToString("N");
        foreach(string original in new[]{path,path+".bak"})
            if(File.Exists(original)) File.Copy(original,original+suffix);
        preserveBroken=false;
    }

    public bool Save(CollectionBook book)
    {
        if(!book.Valid()) return false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp=path+".tmp";
            using(var output=File.Create(temp))
            {
                Format.Serialize(output,book);
                output.Flush(true);
            }
            if(Read(temp)==null) return false;
            PreserveOriginals();
            if(File.Exists(path)) File.Replace(temp,path,null);
            else File.Move(temp,path);
            File.Copy(path,path+".bak",true);
            return true;
        }
        catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException)
        { return false; }
    }
}
