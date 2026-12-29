using NUnit.Framework;
using System;
using System.IO;

public class ModeTests
{
    static RunState Start(RunMode mode,int index=0)
    {
        var run=new RunState(ModeRules.Seed(index),mode:mode);
        run.BindStats(100,100,100);
        return run;
    }

    static void Solve(RunState run)
    {
        var file=run.Home.Case;
        file.ReadNotice(1);
        for(int i=0;i<4;i++) run.Sleep(6);
        Assert.True(file.Archive(3));
        Assert.True(file.Listen(3));
        int choice=-2;
        for(int i=-1;i<BuildingLife.Adults;i++)
            if(file.OnPermit(i) && file.OnStatement(i))
            {
                Assert.AreEqual(-2,choice);
                choice=i;
            }
        Assert.True(run.Home.FileConclusion(choice,run.Clock.Day));
    }

    [Test]
    public void BasicSupportsSevenDaysAndRecurringRentWithoutRiskyIncome()
    {
        var run=Start(RunMode.Basic);
        var h=run.Home;
        Assert.True(h.Rules.Modifiers && h.Horror.Enabled);
        for(int day=1;day<=99;day++)
        {
            Assert.True(h.Desk.FinishJob(run));
            Assert.True(h.Jobs.Accept(Job.Delivery,run.Clock.ActiveSeconds));
            h.Jobs.Complete(TaskSite.Post,run);
            h.Jobs.Complete(TaskSite.ParcelShelf,run);
            for(int minute=0;minute<7;minute++)
            {
                run.Tick(60);
                run.Stats.Advance(60);
                if(run.Stats.Hunger<=65) Eat(Supply.Healthy);
                if(run.Stats.Thirst<=40) Eat(Supply.Water);
            }
            run.Sleep(5);
            if(day==6) Assert.AreEqual(42*60,run.Clock.ActiveSeconds);
            Assert.AreEqual(day+1,run.Clock.Day);
            Assert.AreEqual(0,h.Arrears);
            Assert.False(h.Evicted);
            void Eat(Supply item)
            {
                Assert.IsNull(h.Purchase((Product)item,1,Destination.Carry,day,run.Clock.WorldSeconds,out _));
                Assert.True(h.Stock.Consume(item,run.Stats));
            }
        }
        Assert.AreEqual(3,h.Record.RentOnTime);
        Assert.AreEqual(693*60,run.Clock.ActiveSeconds);
        Assert.True(new Checkpoint(run).Valid());
    }

    [TestCase(RunMode.Strategist)]
    [TestCase(RunMode.Speedrun)]
    public void CourseRulesAreEnforcedBehindTheMenus(RunMode mode)
    {
        Assert.Throws<ArgumentException>(()=>new RunState(55,mode:mode));
        for(int i=0;i<ModeRules.Courses;i++)
        {
            var run=Start(mode,i);
            var h=run.Home;
            var other=Start(mode,i);
            Assert.AreEqual(other.Home.Case.Assignment,h.Case.Assignment);
            Assert.AreEqual(other.Home.Case.Manager,h.Case.Manager);
            uint chance=run.Chance.State, events=run.Events.State;
            run.Stats.Sanity=0;
            run.Tick(2160);
            Assert.AreEqual(0,h.Horror.Rolls);
            Assert.IsNull(h.Cards.Roll(run,5));
            Assert.IsNull(h.Cards.Deal(run,Resident.Mara));
            h.Desk.Mastery=100;
            h.Post(4,300,"Test");
            int cash=h.Cash;
            Assert.False(h.Desk.BuyPrivacy(h,4));
            foreach(var p in new[]{Product.Tablets,Product.Cigarettes,Product.Ward,Product.Ember,Product.Snake,Product.Coin})
                Assert.IsNotNull(h.Purchase(p,1,Destination.Mailbox,4,2160,out _));
            Assert.AreEqual(cash,h.Cash);
            Assert.AreEqual(chance,run.Chance.State);
            Assert.AreEqual(events,run.Events.State);
            Assert.True(h.Buy(Supply.Water,4));
            Assert.True(new Checkpoint(run).Valid());
        }
    }

    [Test]
    public void StrategistAttemptIsSpentOnEntryAndMasteryCannotMultiplyPay()
    {
        var run=Start(RunMode.Strategist);
        var h=run.Home;
        var d=h.Desk;
        d.Mastery=100;
        Assert.IsNotNull(d.Begin(run));
        d.Abandon();
        Assert.IsNull(d.Begin(run));
        for(int i=0;i<5;i++)
        {
            Assert.True(h.PromiseHelp(Resident.Mara,run.Clock.Day));
            Assert.True(h.FinishHelp(h.People.Floor,run.Stats));
            run.Tick(720);
        }
        Assert.AreEqual(40,h.Reputation(Resident.Mara));
        Assert.AreEqual(Disposition.Neutral,h.People.Standing[(int)Resident.Mara]);
        var board=d.Begin(run);
        uint before=run.Work.State;
        for(int mask=1;mask<32 && board.Lights!=board.Target;mask++)
        {
            // Toggle only the bits differing from the previous candidate.
            int change=mask^(mask-1);
            for(int bit=0;bit<5;bit++) if((change&(1<<bit))!=0) board.Press(bit);
        }
        Assert.AreEqual(60,d.Submit(run));
        Assert.AreEqual(before,run.Work.State);
        Assert.IsNull(d.Begin(run));
        Assert.True(new Checkpoint(run).Valid());
    }

    [Test]
    public void TimeUsesRealActiveSecondsAndStopsOnTheCorrectReport()
    {
        var run=Start(RunMode.Speedrun);
        run.Tick(.25,1.25);
        run.Paused=true;
        run.Tick(2,2);
        run.Paused=false;
        Solve(run);
        run.Tick(15);
        Assert.AreEqual(1.25,run.Home.Elapsed);
        Assert.AreEqual("00:01.25",ModeRules.TimeText(run.Home.Elapsed));
        var book=new CollectionBook();
        Assert.True(book.Finish(run,Ending.Case).Best);
        Assert.False(book.Finish(run,Ending.Case).Ranked);
        for(int i=0;i<ModeRules.Courses;i++)
        {
            var next=Start(RunMode.Speedrun,i);
            next.Tick(8);
            Solve(next);
            var result=book.Finish(next,Ending.Case);
            Assert.True(result.Ranked);
            Assert.AreEqual(i!=0,result.Best);
            Assert.AreEqual(i==0?1.25:8,book.BestTimes[i]);
        }
        Assert.True(book.Valid());
    }

    [Test]
    public void NoBestForShortcutsUnfinishedCasesOrAlteredRoles()
    {
        for(int kind=0;kind<5;kind++)
        {
            var run=Start(RunMode.Speedrun);
            if(kind!=4) run.Tick(10);
            if(kind!=0) Solve(run);
            if(kind==1) run.Home.Record.Trial=true;
            if(kind==2) run.Home.Case.Assignment=run.Home.Case.Assignment<0?0:-1;
            var book=new CollectionBook();
            Assert.False(book.Finish(run,kind==3?Ending.Encounter:Ending.Case).Ranked);
            Assert.AreEqual(0,book.BestTimes[0]);
            Assert.IsEmpty(book.Boxes);
        }
    }

    [Test]
    public void ReloadedCourseIsPracticeAndPersonalBestsRecoverFromBackup()
    {
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        try
        {
            var saves=new CheckpointFile(path);
            var profile=new CollectionFile(path);
            var live=Start(RunMode.Speedrun);
            live.Tick(20);
            saves.Save(live);
            var replay=saves.Load(out _);
            Assert.True(replay.Home.Practice);
            Assert.AreEqual(20,replay.Home.Elapsed);
            var book=new CollectionBook();
            Solve(live);
            Assert.True(book.Finish(live,Ending.Case).Best);
            Assert.True(profile.Save(book));
            File.WriteAllText(Path.Combine(path,"collection.xml"),"broken");
            Assert.AreEqual(20,profile.Load().BestTimes[0]);
            Solve(replay);
            Assert.False(new CollectionBook().Finish(replay,Ending.Case).Ranked);
            var guided=Start(RunMode.Strategist);
            guided.Home.Desk.Begin(guided);
            saves.Save(guided);
            var loaded=saves.Load(out bool backup);
            Assert.False(backup);
            Assert.True(loaded.Home.Rules.Guided);
            Assert.False(loaded.Home.Horror.Enabled);
            Assert.IsNull(loaded.Home.Desk.Begin(loaded));
        }
        finally { if(Directory.Exists(path)) Directory.Delete(path,true); }
    }

    [Test]
    public void UnreadableCollectionFilesSurviveTheFirstNewSave()
    {
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        try
        {
            Directory.CreateDirectory(path);
            var profile=new CollectionFile(path);
            string file=Path.Combine(path,"collection.xml");
            File.WriteAllText(file,"broken");
            File.WriteAllText(file+".bak","also broken");
            var fresh=profile.Load();
            Assert.IsNotEmpty(profile.Recovery);
            Assert.True(profile.Save(fresh));
            Assert.AreEqual(2,Directory.GetFiles(path,"*.unreadable-*").Length);
            Assert.True(profile.Load().Valid());
            Assert.IsEmpty(profile.Recovery);
        }
        finally { if(Directory.Exists(path)) Directory.Delete(path,true); }
    }

    [Test]
    public void InvalidModeDataCannotBecomeAValidCourse()
    {
        var save=new Checkpoint(Start(RunMode.Speedrun));
        save.Version=2;
        Assert.False(save.Valid());
        save.Version=3;
        save.Home.Elapsed=double.NaN;
        Assert.False(save.Valid());
        save.Home.Elapsed=20;
        save.Home.Stock.Extras[0]=1;
        Assert.False(save.Valid());
        save.Home.Mode=(RunMode)23;
        Assert.False(save.Valid());
    }
}
