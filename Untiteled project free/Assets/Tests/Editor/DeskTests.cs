using NUnit.Framework;

public class DeskTests
{
    RunState run;
    Desk desk;

    [SetUp]
    public void Start()
    {
        run = new RunState(138);
        run.BindStats(100,100,100);
        desk = run.Home.Desk;
    }

    [Test]
    public void FailureCostsRiskAndRestDaysMatchDesignExample()
    {
        Assert.AreEqual(150,run.Home.Cash);
        desk.Begin(run);
        Assert.AreEqual(0,desk.Submit(run));
        Assert.AreEqual(5,desk.Suspicion);
        Assert.AreEqual(0,desk.Mastery);
        Assert.AreEqual(150,run.Home.Cash);
        run.Clock.SkipWorldTime(720);
        desk.Begin(run);
        desk.Abandon();
        desk.Begin(run);
        desk.Submit(run);
        Assert.AreEqual(20,desk.Suspicion);
        Assert.AreEqual(20,desk.NextRisk(2));
        run.Clock.SkipWorldTime(720);
        Assert.AreEqual(20,desk.Suspicion);
        Assert.True(desk.FinishJob(run));
        Assert.False(desk.FinishJob(run));
        Assert.AreEqual(166,run.Home.Cash);
        run.Clock.SkipWorldTime(720);
        Assert.AreEqual(17,desk.Suspicion);
        run.Clock.SkipWorldTime(720);
        Assert.AreEqual(14,desk.Suspicion);
        Assert.True(desk.FinishJob(run));
    }

    public static void Match(WindowBoard board)
    {
        Assert.AreNotEqual(0,board.Target);
        // Try each combination of the five physical buttons once.
        for(int mask=1;mask<32;mask++)
        {
            for(int key=0;key<5;key++)
                if (((mask ^ (mask-1)) & (1<<key))!=0) board.Press(key);
            if(board.Lights == board.Target) return;
        }
        Assert.Fail("Unreachable target");
    }

    [Test]
    public void SolvableBoardsPayOnceAndUnlockAllMilestones()
    {
        for(int win=1;win<=30;win++)
        {
            Assert.AreEqual(win==1?5:win==2?10:20,desk.NextRisk(1));
            Match(desk.Begin(run));
            int balance=run.Home.Cash;
            int basePay=20 + new RunRandom(run.Work.State).Next()%81;
            int reward=desk.Submit(run);
            Assert.AreEqual(win<=20 ? basePay : basePay*5/4,reward);
            Assert.AreEqual(0,desk.Submit(run));
            Assert.AreEqual(balance+reward,run.Home.Cash);
            Assert.AreEqual(System.Math.Min(100,win*5),desk.Mastery);
            Assert.AreEqual(win>=10?6:3,desk.RestDecay(1));
            Assert.AreEqual(win>=16,desk.Specialist);
        }
        Assert.AreEqual(100,desk.Suspicion);
        StringAssert.Contains("CRITICAL",desk.Warning);
        Assert.AreEqual(30,run.Home.Ledger.Count);
    }

    [Test]
    public void PrivacyCostsMoneyAndExpiresAfterSevenDays()
    {
        Assert.False(desk.BuyPrivacy(run.Home,1));
        desk.Mastery=80;
        Assert.True(desk.BuyPrivacy(run.Home,1));
        Assert.False(desk.BuyPrivacy(run.Home,1));
        Assert.AreEqual(30,run.Home.Cash);
        Assert.AreEqual(5,desk.Suspicion);
        Assert.AreEqual(2.5,desk.NextRisk(1));
        Assert.AreEqual(12,desk.RestDecay(7));
        Assert.AreEqual(6,desk.RestDecay(8));
        Assert.AreEqual(5,desk.NextRisk(8));
    }
}
