using NUnit.Framework;

public class VitalsTests
{
    [Test]
    public void ActiveMinuteCostsAndPartialCriticalTime()
    {
        var v = new Vitals(100,100,100) { Comfort = 5 };
        v.Advance(60);
        Assert.AreEqual(93, v.Hunger);
        Assert.AreEqual(91, v.Thirst);
        Assert.AreEqual(4, v.Comfort);
        Assert.AreEqual(100, v.Sanity);
        v.Hunger = 13.5;
        v.Thirst = 14.5;
        v.Advance(60);
        Assert.AreEqual(99.25, v.Sanity, .00001);
        v.PoorSleep = true;
        v.Advance(60);
        Assert.AreEqual(97.375, v.Sanity, .00001);
    }

    [Test]
    public void SprintChargePersistsAcrossBurstsAndExhaustionLocksForTwentySeconds()
    {
        var v = new Vitals(100,100,100);
        v.Sprint(true,1);
        v.Sprint(false,1,100d/14,0);
        v.Sprint(true,1);
        Assert.AreEqual(99, v.Thirst);
        for (int i=0;i<720;i++) Assert.True(v.Sprint(true,1d/60));
        Assert.AreEqual(88, v.Thirst);
        Assert.False(v.Sprint(true,19));
        Assert.AreEqual(95,v.Stamina);
        Assert.False(v.Sprint(true,1));
        Assert.True(v.Sprint(true,.1));
    }
}
