using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

public sealed class ProgressionTests
{
    static RunState Start(int seed=12)
    {
        var run=new RunState(seed);
        run.BindStats(100,100,100);
        return run;
    }

    static void Solve(RunState run)
    {
        var f=run.Home.Case;
        f.ReadNotice(1);
        f.Archive(3);
        f.Listen(3);
        Assert.True(run.Home.FileConclusion(f.Assignment,run.Clock.Day));
    }

    static RunState Perfect(int balance)
    {
        var run=Start();
        var home=run.Home;
        home.Post(1,balance+300-150,"Savings");
        run.Stats.Hunger=70;
        home.CollectStarter(Supply.Healthy);
        home.Stock.Consume(Supply.Healthy,run.Stats);
        home.Record.Played=true;
        run.Clock.SkipWorldTime(30*720);
        Solve(run);
        run.Stats.Social=90;
        return run;
    }

    [TestCase(3000,1450,3)]
    [TestCase(3001,1500,4)]
    [TestCase(10000,1500,4)]
    [TestCase(10001,1550,4)]
    public void PerfectRunShowsEveryAwardWithoutStackingCash(int cash,int raw,int rank)
    {
        var run=Perfect(cash);
        var book=new CollectionBook();
        var report=book.Finish(run,Ending.Case);
        Assert.AreEqual(raw,report.Raw);
        Assert.AreEqual(Math.Min(1500,raw),report.Total);
        Assert.AreEqual(report.Raw,report.Lines.Sum(s=>int.Parse(s.Split(' ')[0])));
        Assert.AreEqual(rank,report.Tier);
        Assert.AreEqual(rank==4,book.Has(27));
        Assert.AreEqual(rank,book.Boxes.Single());
        Assert.AreEqual(cash,run.Home.Cash);
    }

    [TestCase(499,0)] [TestCase(749,0)] [TestCase(750,1)] [TestCase(999,1)]
    [TestCase(1000,2)] [TestCase(1249,2)] [TestCase(1250,3)] [TestCase(1499,3)]
    [TestCase(1500,4)] [TestCase(1550,4)]
    public void ScoreBoundary(int raw,int tier)
    {
        var report=new RunReport { Raw=raw };
        Assert.AreEqual(tier,report.Tier);
        Assert.That(report.Total,Is.InRange(500,1500));
    }

    [Test]
    public void LowsPersistAfterRecoveryAndEndingPenaltiesAreExclusive()
    {
        var run=Start();
        var v=run.Stats;
        v.Hunger=9.9;
        v.Thirst=9;
        v.Sanity=5;
        run.Tick(.2);
        v.Hunger=v.Thirst=v.Sanity=100;
        v.Social=19;
        for(int i=0;i<2;i++)
        {
            run.Home.Jobs.Trust[i]= -30;
            run.Home.People.Standing[i]=Disposition.Angry;
        }
        var a=RunReport.Build(run,Ending.Arrest);
        var b=RunReport.Build(run,Ending.Encounter);
        Assert.AreEqual(575,a.Raw);
        Assert.AreEqual(550,b.Raw);
        Assert.False(a.Lines.Any(s=>s.Contains("Fatal")));
        Assert.False(b.Lines.Any(s=>s.Contains("Arrest")));
        Assert.True(new Checkpoint(run).Valid());
    }

    [Test]
    public void SevenCheapDaysDoNotMeanSevenMealsAtOnce()
    {
        var run=Start();
        var h=run.Home;
        for(int day=1;day<=7;day++)
        {
            int amount=day==1?7:1;
            for(int i=0;i<amount;i++)
            {
                run.Stats.Hunger=20;
                h.Purchase(Product.Cheap,1,Destination.Carry,day,run.Clock.WorldSeconds,out _);
                Assert.True(h.Stock.Consume(Supply.Cheap,run.Stats));
            }
            Assert.AreEqual(day==7,h.Record.CheapWeek);
            run.Clock.SkipWorldTime(720);
        }
        Assert.True(RunReport.Build(run,Ending.Voluntary).Lines.Any(s=>s.StartsWith("-25")));
    }

    [Test]
    public void LateRentCannotEarnTheOnTimeBonusOnALaterBill()
    {
        var run=Start();
        var h=run.Home;
        run.Clock.SkipWorldTime(29*720);
        h.Post(30,750,"Grant");
        Assert.True(h.PayRent(30));
        run.Clock.SkipWorldTime(30*720);
        Assert.AreEqual(1,h.Record.RentOnTime);
        Assert.True(h.Record.RentLate);
        Assert.False(RunReport.Build(run,Ending.Voluntary).Lines.Any(s=>s.Contains("All rent")));
    }

    [Test]
    public void EarlyFailureOrResetCannotPayWithoutAnObjective()
    {
        foreach(Ending ending in new[]{Ending.Voluntary,Ending.Arrest,Ending.Eviction,Ending.Encounter,Ending.Visitor})
        {
            var book=new CollectionBook();
            Assert.False(book.Finish(Start(),ending).Eligible);
            Assert.AreEqual(0,book.Owned);
            Assert.AreEqual(-1,book.Open());
            Assert.AreEqual(0,book.Stamps);
        }
        var run=Start();
        run.Clock.SkipWorldTime(2*720);
        run.Home.Case=CaseFile.Fixed(CaseFile.Outside,Resident.Nadia);
        Solve(run);
        var rewards=new CollectionBook();
        Assert.True(rewards.Finish(run,Ending.Case).Eligible);
        Assert.True(rewards.Has(19));
        Assert.False(rewards.Finish(run,Ending.Voluntary).Eligible);
        Assert.AreEqual(1,rewards.Boxes.Count);
        Assert.AreEqual(Ending.Case,rewards.Last.Outcome);
    }

    [Test]
    public void DaySevenIsEligibleButDevelopmentShortcutsAreExcluded()
    {
        var book=new CollectionBook();
        var run=Start();
        run.Clock.SkipWorldTime(6*720);
        Assert.True(book.Finish(run,Ending.Voluntary).Eligible);
        var trial=Perfect(11000);
        trial.Home.Record.Trial=true;
        Assert.False(book.Finish(trial,Ending.Case).Eligible);
        Assert.AreEqual(1,book.Completed.Count);
        Assert.AreEqual(1,book.Boxes.Count);
        Assert.False(book.Has(27));
    }

    [Test]
    public void WeightsMatchAllFiveTablesAndDrawsNeverRepeat()
    {
        int[,] expected={{50,35,15,0},{45,35,20,0},{40,40,19,1},{30,40,25,5},{20,30,40,10}};
        var book=new CollectionBook { DrawState=43 };
        for(int i=0;i<5;i++)
        {
            int[] counts=new int[4];
            for(int n=0;n<100;n++) counts[CollectionBook.Category(i,n)]++;
            for(int r=0;r<4;r++) Assert.AreEqual(expected[i,r],counts[r]);
        }
        int owned=0;
        for(int n=0;n<500;n++)
        {
            book.Boxes.Add(4);
            var prior=book.Owned;
            int id=book.Open();
            if(id== -2) continue;
            Assert.AreEqual(0,prior&(1<<id));
            owned++;
        }
        Assert.AreEqual(16,owned);
        Assert.AreEqual(484,book.Stamps);
        Assert.False(book.Redeem(16));
        Assert.False(book.Redeem(0));
        Assert.AreEqual(-1,book.Open());
        var exchange=new CollectionBook{Stamps=3};
        Assert.True(exchange.Redeem(15));
        Assert.AreEqual(0,exchange.Stamps);
        Assert.False(exchange.Redeem(14));
    }

    [Test]
    public void CollectionSurvivesCorruptPrimaryAndCheckpointReplay()
    {
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        try
        {
            var run=Perfect(12000);
            var bed=new CheckpointFile(path);
            bed.Save(run);
            var file=new CollectionFile(path);
            var book=file.Load();
            var report=book.Finish(run,Ending.Case);
            Assert.True(file.Save(book));
            int id=book.Open();
            Assert.True(book.Place(0,id));
            Assert.True(book.Place(2,id));
            Assert.AreEqual(0,book.Slots[0]);
            Assert.False(book.Place(1,16));
            Assert.True(file.Save(book));
            File.WriteAllText(Path.Combine(path,"collection.xml"),"bad data");
            var copy=file.Load();
            Assert.True(copy.Waiting);
            Assert.AreEqual(1,copy.Completed.Count);
            Assert.AreEqual(report.Id,copy.Last.Id);
            Assert.AreEqual(1550,copy.Last.Raw);
            Assert.AreEqual(id+1,copy.Slots[2]);
            Assert.True(copy.Place(2,-1));
            Assert.True(copy.Has(id));
            Assert.False(copy.Finish(bed.Load(out _),Ending.Voluntary).Eligible);
            Assert.AreEqual(-1,copy.Open());
            Assert.AreEqual(1,copy.Completed.Count);
            Assert.True(file.Save(copy));
        }
        finally { if(Directory.Exists(path)) Directory.Delete(path,true); }
    }

    [Test]
    public void EnduranceKeepsTheSameIdentityAndNoPresentationRngChangesPlay()
    {
        var a=Start();
        var b=Start();
        var book=new CollectionBook();
        var h=a.Home;
        h.Post(1,5000,"Savings");
        b.Home.Post(1,5000,"Savings");
        for(int i=1;i<=102;i++)
        {
            a.Clock.SkipWorldTime(720);
            b.Clock.SkipWorldTime(720);
            if(a.Clock.Day==100) h.Record.Endurance=true;
            book.NoEchoes=!book.NoEchoes;
            book.Remember(a);
            Assert.True(new Checkpoint(a).Valid());
        }
        Assert.AreEqual(3,h.Record.RentOnTime);
        Assert.True(book.Has(16) && book.Has(17) && book.Has(18));
        Assert.True(h.Record.Endurance);
        Assert.AreEqual(a.Home.Cash,b.Home.Cash);
        Assert.AreEqual(h.Case.Assignment,b.Home.Case.Assignment);
        Assert.AreEqual(a.Roles.Next(),b.Roles.Next());
        Assert.AreEqual(a.Events.Next(),b.Events.Next());
        Assert.AreEqual(a.Chance.Next(),b.Chance.Next());
        Assert.AreEqual(a.Work.Next(),b.Work.Next());
        Assert.AreEqual(0,book.Boxes.Count);
        Assert.True(book.Finish(a,Ending.Voluntary).Eligible);
        book.Open();
        Assert.AreEqual(a.Cosmetics.Next(),b.Cosmetics.Next());
    }

    [Test]
    public void AllAchievementsHaveDistinctMilestonesAndCannotDuplicate()
    {
        var run=Perfect(12000);
        var h=run.Home;
        var book=new CollectionBook();
        run.Clock.SkipWorldTime(69*720);
        run.Stats.Social=100;
        h.Case.Inspect(Resident.Mara);
        h.Case.Ask(Resident.Mara,true);
        h.Cards.Seen=(1<<15)-1;
        h.Record.HeardHim=h.Record.Lucky=true;
        h.Jobs.ManagerTrust=25;
        h.Record.CasesEscaped=1;
        Assert.True(book.Remember(run));
        Assert.False(book.Remember(run));
        Assert.AreEqual(0x7ff,book.Owned>>16);
        book.Finish(run,Ending.Hundred);
        Assert.AreEqual(0xfff,book.Owned>>16);
        Assert.AreEqual(0xfff,book.Last.Achieved);
        Assert.AreEqual(28,CollectionBook.Names.Distinct().Count());
        Assert.True(book.Valid());
    }
}
