using System;
using System.IO;
using System.Xml.Serialization;
using NUnit.Framework;

public class CommunityTests
{
    RunState run;
    Household home;
    Vitals stats;

    [SetUp]
    public void Start()
    {
        run=new RunState(7);
        stats=run.BindStats(100,100,100);
        home=run.Home;
    }

    [Test]
    public void OneVisibleFamilyAndNoChildInAnyRole()
    {
        for(int w=0;w<12;w++)
        {
            Assert.AreEqual(BuildingLife.At(Resident.Elena,w).Where,BuildingLife.At(Resident.Luca,w).Where);
            Assert.AreEqual(BuildingLife.Here(Resident.Elena,w),BuildingLife.Here(Resident.Luca,w));
        }
        Assert.AreEqual(Place.Post,BuildingLife.At(Resident.Victor,0).Where);
        Assert.AreEqual(Place.Hall,BuildingLife.At(Resident.Mara,0).Where);
        Assert.AreEqual(Place.Work,BuildingLife.At(Resident.Alex,2).Where);
        Assert.False(home.Press(Resident.Luca));
        Assert.False(home.PromiseHelp(Resident.Luca,1));
        home.Case.Ask(Resident.Luca,true);
        home.Case.Observe(Resident.Luca,1,1);
        Assert.AreEqual(0,home.Case.Explained);
        Assert.False(home.Case.OnPermit(7));
        Assert.Throws<ArgumentOutOfRangeException>(()=>CaseFile.Fixed(7,Resident.Victor));
        Assert.Throws<ArgumentOutOfRangeException>(()=>CaseFile.Fixed(-1,Resident.Luca));
    }

    [Test]
    public void GreetingsAndFriendlyRecoveryCannotBeFarmed()
    {
        Assert.AreEqual(50,stats.Social);
        for(int i=0;i<8;i++)
        {
            var who=(Resident)i;
            Assert.Zero(home.Reputation(who));
            Assert.True(home.Chat(who,stats));
            Assert.False(home.Chat(who,stats));
            Assert.AreEqual(1,home.Reputation(who));
        }
        Assert.AreEqual(56,stats.Social);
        run.Clock.SkipWorldTime(1440);
        Assert.AreEqual(53,stats.Social);
        stats.Sanity=42;
        for(int i=0;i<7;i++)
        {
            var who=(Resident)i;
            home.Jobs.Trust[i]=24;
            home.Chat(who,stats);
        }
        run.Clock.SkipWorldTime(720);
        stats.Sanity=42;
        for(int i=0;i<7;i++)home.Chat((Resident)i,stats);
        Assert.AreEqual(44,stats.Sanity);
        Assert.AreEqual(65,stats.Social);
    }

    [Test]
    public void GiftsDebitReceiptsAndReopenAfterMidnight()
    {
        Assert.Null(home.Purchase(Product.Gift,2,Destination.Carry,1,0,out var receipt));
        Assert.AreEqual(10,home.Give(Resident.Victor,Product.Gift));
        Assert.Zero(home.Give(Resident.Victor,Product.Gift));
        Assert.AreEqual(1,receipt.Remaining);
        Assert.Zero(home.Give(Resident.Luca,Product.Tablets));
        run.Clock.SkipWorldTime(720);
        Assert.AreEqual(5,home.Give(Resident.Mara,Product.Gift));
        Assert.Zero(receipt.Refund);
        Assert.NotNull(home.Return(receipt,2));
        Assert.True(home.Valid(2));
    }

    [Test]
    public void FavourNeedsTheCorrectGuideAndExpiresOnce()
    {
        Assert.True(home.PromiseHelp(Resident.Mara,1));
        Assert.False(home.PromiseHelp(Resident.Alex,1));
        Assert.False(home.FinishHelp(0,stats));
        Assert.True(home.FinishHelp(home.People.Floor,stats));
        Assert.False(home.FinishHelp(0,stats));
        Assert.False(home.PromiseHelp(Resident.Mara,1));
        Assert.AreEqual(8,home.Reputation(Resident.Mara));
        Assert.True(home.PromiseHelp(Resident.Alex,1));
        run.Clock.SkipWorldTime(720);
        Assert.AreEqual((int)Resident.Alex,home.People.Promise);
        run.Clock.SkipWorldTime(1440);
        Assert.AreEqual(-4,home.Reputation(Resident.Alex));
        Assert.AreEqual(-1,home.People.Promise);
        Assert.AreEqual(0,home.Desk.Suspicion);
    }

    [Test]
    public void FriendlyAgentAngryInnocentAndRepairAreIndependentOfClues()
    {
        home.Case=CaseFile.Fixed((int)Resident.Mara,Resident.Mara);
        for(int d=1;d<=4;d++)
        {
            Assert.Null(home.Purchase(Product.Water,1,Destination.Carry,d,run.Clock.WorldSeconds,out _));
            Assert.AreEqual(10,home.Give(Resident.Mara,Product.Water));
            Assert.True(home.Press(Resident.Victor));
            Assert.False(home.Press(Resident.Victor));
            run.Clock.SkipWorldTime(720);
        }
        Assert.True(home.FriendlyManager);
        Assert.AreEqual(Disposition.Friendly,home.People.Standing[(int)Resident.Mara]);
        Assert.AreEqual(Disposition.Angry,home.People.Standing[(int)Resident.Victor]);
        double before=stats.Social;
        home.Chat(Resident.Victor,stats);
        Assert.AreEqual(before,stats.Social);
        Assert.True(home.Apologise(Resident.Victor));
        Assert.False(home.Apologise(Resident.Victor));
        run.Clock.SkipWorldTime(720);
        Assert.True(home.Apologise(Resident.Victor));
        Assert.AreEqual(-21,home.Reputation(Resident.Victor));
        Assert.True(home.People.Avoids(Resident.Victor));
        run.Clock.SkipWorldTime(720);
        Assert.True(home.Apologise(Resident.Victor));
        Assert.False(home.People.Avoids(Resident.Victor));
        Assert.False(home.Case.Both);
        Assert.AreEqual((int)Resident.Mara,home.Case.Assignment);
    }

    [Test]
    public void FullRunMatrixHasIndependentManagerAndRecoverableEvidence()
    {
        int[,] matrix=new int[8,7];
        int external=0, rare=0;
        bool[] hostile=new bool[7];
        for(int seed=1;seed<=10000;seed++)
        {
            var a=new RunState(seed);
            var b=new RunState(seed,720,true);
            var f=b.Home.Case;
            Assert.AreEqual(f.Assignment,a.Home.Case.Assignment);
            Assert.AreEqual(f.Manager,a.Home.Case.Manager);
            Assert.AreEqual(-1,a.Home.Case.Hostile);
            Assert.AreEqual(a.Events.Next(),b.Events.Next());
            Assert.AreEqual(a.Roles.Next(),b.Roles.Next());
            matrix[f.Assignment+1,(int)f.Manager]++;
            if(f.Assignment<0)external++;
            if(f.Hostile>=0) { Assert.AreNotEqual(f.Assignment,f.Hostile);hostile[f.Hostile]=true;rare++; }
            Assert.AreNotEqual((int)f.Witness,f.Assignment);
            f.ReadNotice(3);
            Assert.True(f.Archive(3));
            Assert.True(f.Listen(3));
            int matches=0;
            for(int i=-1;i<7;i++)
                if(f.OnStatement(i)&&f.OnPermit(i)) { matches++; Assert.AreEqual(f.Assignment,i); }
            Assert.AreEqual(1,matches);
            Assert.True(b.Home.FileConclusion(f.Assignment,3));
            Assert.True(f.Valid(3));
        }
        foreach(int count in matrix)Assert.Positive(count);
        foreach(bool found in hostile)Assert.True(found);
        Assert.That(external,Is.InRange(1300,1700));
        Assert.That(rare,Is.InRange(390,610));
        TestContext.WriteLine("10000 runs. Outside desk "+external+", optional rare adult "+rare);
    }

    [Test]
    public void ExternalReviewEvenAfterClearingTheResidents()
    {
        home.Case=CaseFile.Fixed(-1,Resident.Victor);
        run.Clock.SkipWorldTime(1440);
        home.Case.ReadNotice(3);
        home.Case.Archive(3);
        home.Case.Listen(3);
        Assert.True(home.FileConclusion(-1,3));
        for(int i=0;i<4;i++)home.Desk.Begin(run);
        Assert.AreEqual(2,home.Case.ReviewLevel);
        for(int i=0;i<2;i++)home.Desk.Begin(run);
        Assert.AreEqual(4,home.Case.ReviewLevel);
        run.Clock.SkipWorldTime(2160);
        Assert.AreEqual(3,home.Case.ReviewLevel);
        Assert.True(home.Case.Solved);
        Assert.False(home.Evicted);
    }

    [Test]
    public void SaveKeepsJournalPromisesBoundariesAndTheNextDay()
    {
        string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        try
        {
            var file=new CheckpointFile(dir);
            run.Clock.SkipWorldTime(1440);
            home.Case.ReadNotice(3);
            home.Case.Archive(3);
            home.Case.Listen(3);
            home.Case.Observe(Resident.Victor,3,0);
            home.Case.Ask(Resident.Mara,true);
            home.PromiseHelp(Resident.Victor,3);
            home.Chat(Resident.Nadia,stats);
            home.Press(Resident.Alex);
            home.CollectStarter(Supply.Water);
            home.Give(Resident.Mara,Product.Water);
            run.Sleep(3);
            file.Save(run);
            var copy=file.Load(out _);
            Assert.NotNull(copy);
            var h=copy.Home;
            Assert.AreEqual(home.Case.Assignment,h.Case.Assignment);
            Assert.AreEqual(home.Case.Manager,h.Case.Manager);
            Assert.AreEqual(home.People.Objective,h.People.Objective);
            Assert.True(h.People.Gave(Resident.Mara));
            Assert.True(h.People.Avoids(Resident.Alex));
            Assert.False(h.Chat(Resident.Nadia,copy.Stats));
            Assert.AreEqual(3,h.Case.SeenDay[(int)Resident.Victor]);
            Assert.AreEqual(home.Case.Explained,h.Case.Explained);
            Assert.True(h.FileConclusion(h.Case.Assignment,3));
            file.Save(copy);
            Assert.True(file.Load(out _).Home.Case.Solved);
            copy.Clock.SkipWorldTime(720);
            Assert.False(h.People.Gave(Resident.Mara));
            Assert.False(h.People.Avoids(Resident.Alex));
        }
        finally { if(Directory.Exists(dir))Directory.Delete(dir,true); }
    }

    [Test]
    public void LegacyJobTrustAndSuspicionMigrateWithoutLosingProgress()
    {
        string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        Directory.CreateDirectory(dir);
        try
        {
            home.Case=null;
            home.People=null;
            home.Desk.Suspicion=60;
            home.Jobs.Trust=new int[7];
            home.Jobs.Trust[1]=27;
            var data=new Checkpoint(run){Version=1};
            using(var output=System.IO.File.Create(Path.Combine(dir,"room13.xml")))
                new XmlSerializer(typeof(Checkpoint)).Serialize(output,data);
            var file=new CheckpointFile(dir);
            var copy=file.Load(out _);
            Assert.NotNull(copy);
            Assert.AreEqual(27,copy.Home.Reputation(Resident.Darius));
            Assert.AreEqual(Disposition.Friendly,copy.Home.People.Standing[1]);
            Assert.AreEqual(2,copy.Home.Case.ReviewLevel);
            file.Save(copy);
            Assert.AreEqual(copy.Home.Case.Assignment,file.Load(out _).Home.Case.Assignment);
        }
        finally { if(Directory.Exists(dir))Directory.Delete(dir,true); }
    }
}
