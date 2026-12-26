using System.Collections.Generic;
using NUnit.Framework;

public class RunStateTests
{
    [Test]
    public void SameSeedReplaysGameplayRegardlessOfCosmeticDraws()
    {
        var a = new RunState(1349);
        var b = new RunState(1349);
        for (int i = 0; i < 50; i++)
        {
            a.Cosmetics.Next();
            Assert.AreEqual(a.Roles.Next(), b.Roles.Next());
            Assert.AreEqual(a.Events.Next(), b.Events.Next());
        }
    }

    [Test]
    public void ExtraRoleDrawsDoNotAdvanceEvents()
    {
        var run = new RunState(13);
        run.Roles.Next();
        Assert.AreEqual(new RunState(13).Events.Next(), run.Events.Next());
    }

    [Test]
    public void PauseFreezesBothClocksAndResumeDoesNotCatchUp()
    {
        var run = new RunState(13);
        run.Tick(59.5);
        run.Paused = true;
        run.Tick(1000);
        Assert.AreEqual(59.5, run.Clock.ActiveSeconds);
        Assert.AreEqual(59.5, run.Clock.WorldSeconds);
        run.Paused = false;
        run.Tick(.5);
        Assert.AreEqual(60, run.Clock.ActiveSeconds);
        Assert.AreEqual(1, run.Clock.Day);
    }

    [Test]
    public void WorldSkipCrossesDaysExactlyOnceWithoutActiveMinutes()
    {
        var clock = new RunClock(720);
        var days = new List<int>();
        var minutes = new List<int>();
        clock.DayStarted += days.Add;
        clock.ActiveMinuteCompleted += minutes.Add;
        clock.Tick(59);
        clock.SkipWorldTime(1381);
        CollectionAssert.AreEqual(new[] { 2, 3 }, days);
        Assert.AreEqual(0, clock.SecondsToday);
        Assert.IsEmpty(minutes);
        clock.Tick(121);
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, minutes);
        Assert.AreEqual(121, clock.SecondsToday);
        Assert.AreEqual(2, days.Count);
    }

    [Test]
    public void RebindingPlayerKeepsValuesUntilANewRun()
    {
        var run = new RunState(13);
        run.BindStats(100, 100, 100).Thirst = 11;
        Assert.AreEqual(11, run.BindStats(100, 100, 100).Thirst);
        Assert.AreEqual(100, new RunState(13).BindStats(100, 100, 100).Thirst);
    }
}
