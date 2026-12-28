using System;
using System.IO;
using NUnit.Framework;

public class CheckpointTests
{
    string folder;
    CheckpointFile file;
    RunState run;

    [SetUp]
    public void Setup()
    {
        folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        file = new CheckpointFile(folder);
        run = new RunState(412);
        run.BindStats(35, 40, 50).Sanity = 93;
    }

    [TearDown]
    public void Cleanup()
    {
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
    }

    [Test]
    public void ContinueReplaysTheMorningIncludingNextDraws()
    {
        run.Tick(420);
        run.Home.Set(HomeChange.KitchenLightOff | HomeChange.WaterTaken | HomeChange.BedroomDoor | HomeChange.FrontDoor, true);
        run.Home.CollectStarter(Supply.Healthy);
        run.Home.Buy(Supply.Water,1);
        run.Events.Next();
        run.Roles.Next();
        run.Sleep(6);
        file.Save(run);
        var wake = file.Load(out bool backup);
        Assert.False(backup);
        Assert.AreEqual(2, wake.Clock.Day);
        Assert.AreEqual(60, wake.Clock.SecondsToday);
        Assert.AreEqual(420, wake.Clock.ActiveSeconds);
        Assert.AreEqual(95, wake.Stats.Sanity);
        Assert.AreEqual(100, wake.Stats.Stamina);
        Assert.AreEqual(run.Home.Changes, wake.Home.Changes);
        Assert.False(wake.Home.CollectStarter(Supply.Healthy));
        Assert.AreEqual(1, wake.Home.Stock.Bag[0]);
        Assert.AreEqual(1, wake.Home.Stock.Fridge[2]);
        Assert.AreEqual(run.Events.Next(), wake.Events.Next());
        Assert.AreEqual(run.Roles.Next(), wake.Roles.Next());
        Assert.AreEqual(run.Cosmetics.Next(), wake.Cosmetics.Next());
    }

    [Test]
    public void WorkSuppliesSleepAndContinueMatchUninterruptedPlay()
    {
        var desk = run.Home.Desk;
        Assert.True(desk.FinishJob(run));
        DeskTests.Match(desk.Begin(run));
        Assert.Greater(desk.Submit(run),0);
        run.Home.CollectStarter(Supply.Healthy);
        run.Home.Stock.Consume(Supply.Healthy,run.Stats);
        run.Home.Buy(Supply.Water,1);
        run.Tick(420);
        run.Stats.Advance(420);
        run.Sleep(6);
        Assert.AreEqual(2,run.Clock.Day);
        Assert.False(desk.JobDone);
        Assert.AreEqual(0,desk.Attempts);
        file.Save(run);
        var copy = file.Load(out _);
        Assert.AreEqual(run.Home.Cash,copy.Home.Cash);
        Assert.AreEqual(run.Home.Ledger.Count,copy.Home.Ledger.Count);
        Assert.AreEqual(run.Home.Desk.Mastery,copy.Home.Desk.Mastery);
        Assert.AreEqual(desk.Suspicion,copy.Home.Desk.Suspicion);
        Assert.AreEqual(run.Stats.Thirst,copy.Stats.Thirst);
        Assert.AreEqual(run.Stats.Social,copy.Stats.Social);
        Assert.AreEqual(1,copy.Home.Stock.Fridge[2]);
        Assert.AreEqual(0,copy.Home.Stock.Count);
        Assert.False(copy.Home.CollectStarter(Supply.Healthy));
        Assert.AreEqual(run.Events.Next(),copy.Events.Next());
        Assert.AreEqual(desk.Begin(run).Target,copy.Home.Desk.Begin(copy).Target);
        Assert.True(copy.Home.Desk.FinishJob(copy));
        copy.Sleep(3);
        file.Save(copy);
        var again = file.Load(out _);
        Assert.False(again.Home.Desk.FinishJob(again));
        Assert.AreEqual(1,again.Home.Desk.Attempts);
        Assert.AreEqual(copy.Home.Cash,again.Home.Cash);
    }

    [Test]
    public void BadSaveFallsBackAndStaysRecoverable()
    {
        Assert.IsNull(file.Load(out _));
        file.Save(run);
        run.Sleep(4);
        file.Save(run);
        string path = Path.Combine(folder,"room13.xml");
        File.WriteAllText(path, "incomplete");
        var old = file.Load(out bool backup);
        Assert.True(backup);
        Assert.AreEqual(0,old.Clock.WorldSeconds);
        file.Save(old);
        File.WriteAllText(path,"<Checkpoint><Version>99</Version></Checkpoint>");
        Assert.NotNull(file.Load(out _));
        File.WriteAllText(path+".bak","bad");
        Assert.IsNull(file.Load(out _));
    }

    [Test]
    public void RestRecoveryIsDailyAndRentNeverDuplicatesOnLoad()
    {
        run.Sleep(3);
        run.Sleep(3);
        Assert.AreEqual(95,run.Stats.Sanity);
        run.Stats.Thirst = 6;
        run.Sleep(3);
        Assert.True(run.Stats.PoorSleep);
        run.Home.Post(1,150,"Work");
        run.Clock.SkipWorldTime(29*720);
        Assert.AreEqual(0,run.Home.Cash);
        file.Save(run);
        var wake = file.Load(out _);
        wake.Clock.SkipWorldTime(720);
        Assert.AreEqual(2,wake.Home.Ledger.Count);
        Assert.AreEqual(60,wake.Home.NextRent);
    }
}
