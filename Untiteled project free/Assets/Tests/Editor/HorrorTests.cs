using System;
using System.IO;
using NUnit.Framework;

public sealed class HorrorTests
{
    static RunState At(double sanity,int seed=947)
    {
        var run=new RunState(seed);
        run.BindStats(80,40,30).Sanity=sanity;
        run.Home.Horror.AtHome=true;
        return run;
    }

    [TestCase(100,0)] [TestCase(80,0)] [TestCase(79.99,1)] [TestCase(60,1)]
    [TestCase(59.99,3)] [TestCase(40,3)] [TestCase(39.99,6)] [TestCase(20,6)]
    [TestCase(19.99,10)] [TestCase(0,10)]
    public void EffectiveBands(double value,int chance) =>
        Assert.AreEqual(chance,HorrorRules.Chance(value));

    [Test]
    public void OnlyCompletedMinutesDrawAndSkipsNeverCatchUp()
    {
        var run=At(100);
        var h=run.Home.Horror;
        var expected=new RunRandom(run.Events.State);
        run.Tick(59.5);
        run.Paused=true;
        run.Tick(600);
        run.Sleep(6);
        Assert.AreEqual(0,h.Rolls);
        Assert.AreEqual(expected.State,run.Events.State);
        run.Paused=false;
        run.Tick(120.5);
        for(int i=0;i<3;i++) expected.Next();
        Assert.AreEqual(expected.State,run.Events.State);
        Assert.AreEqual(3,h.Rolls);
        Assert.AreEqual(3,h.Quiet);
        Assert.AreEqual(Omen.None,h.Current);
    }

    [Test]
    public void SeedSweepHonoursFirstDayDailyLimitAndCooldown()
    {
        int max=0,events=0,mask=0;
        for(int seed=1;seed<=900;seed++)
        {
            var run=At(0,seed);
            var h=run.Home.Horror;
            double prior=-120;
            for(int i=0;i<48;i++)
            {
                run.Tick(60);
                if(h.Current==Omen.None)continue;
                mask|=1<<(int)h.Current;
                if(h.Current!=Omen.Knock)
                {
                    if(run.Clock.Day<2 || run.Clock.ActiveSeconds-prior<120 || h.MajorToday>2)
                        Assert.Fail("Major event exceeded its budget");
                    prior=run.Clock.ActiveSeconds;
                    max=Math.Max(max,h.MajorToday);
                    events++;
                }
                h.Finish("Test");
            }
        }
        TestContext.WriteLine("Major encounters across 900 runs = "+events);
        Assert.AreEqual(2,max);
        Assert.AreEqual(510,mask);
    }

    [Test]
    public void JusticeLeavesOnlyAmbientCuesAndNoAgentRoleChanges()
    {
        for(int seed=1;seed<=80;seed++)
        {
            var run=At(1,seed);
            run.Home.Cards.Remaining[(int)Card.Justice]=3;
            uint roles=run.Roles.State;
            run.Tick(2100);
            Assert.AreEqual(0,run.Home.Horror.MajorToday);
            Assert.AreEqual(-120,run.Home.Horror.LastMajor);
            Assert.AreEqual(roles,run.Roles.State);
        }
    }

    [Test]
    public void AnUnansweredWarningCannotBeOverwritten()
    {
        var run=At(1);
        var h=run.Home.Horror;
        h.Current=Omen.FalseRoom;
        run.Tick(3000);
        Assert.AreEqual(Omen.FalseRoom,h.Current);
        h.Finish("Found the real door.");
        Assert.AreEqual(1,h.Resolved);
        h.LastMajor=run.Clock.ActiveSeconds;
        Assert.False(h.CanStart(4,h.LastMajor+119.99));
        Assert.True(h.CanStart(4,h.LastMajor+120));
    }

    [Test]
    public void FailurePricesAndConditionalWeightsStayBounded()
    {
        Assert.AreEqual(5,HorrorRules.Failure(49.99));
        Assert.AreEqual(10,HorrorRules.Failure(40));
        Assert.AreEqual(20,HorrorRules.Failure(0));
        Assert.AreEqual(15,HorrorRules.Inflation(10));
        Assert.AreEqual(20,HorrorRules.FoodLoss(0));
        Assert.AreEqual(10,HorrorRules.Fault(0));
        Assert.AreEqual(35,HorrorRules.Phantom(0));
        Assert.AreEqual(40,HorrorRules.Figure(0));
        Assert.AreEqual(35,HorrorRules.Distort(0));
        Assert.AreEqual(30,HorrorRules.Speech(0));
    }

    [Test]
    public void FullPriceRefundAfterGammaAndOneFreeReplacementAfterCook()
    {
        var run=At(5);
        var home=run.Home;
        var h=home.Horror;
        h.Current=Omen.Gamma; h.Level=5; h.Accept(0);
        int price=home.Quote(Product.Healthy);
        Assert.AreEqual(10,price);
        Assert.Null(home.Purchase(Product.Healthy,2,Destination.Carry,1,0,out var paid,run.Events));
        Assert.AreEqual(150-2*price,home.Cash);
        run.Tick(60);
        Assert.False(h.Busy);
        Assert.Null(home.Return(paid,1));
        Assert.AreEqual(150,home.Cash);
        Assert.NotNull(home.Return(paid,1));
        h.Current=Omen.TheCook; h.Level=5; h.Accept(60);
        uint seed=1;
        while(new RunRandom(seed).Next()%100>=HorrorRules.Fault(5)) seed++;
        Assert.Null(home.Purchase(Product.Water,1,Destination.Carry,1,60,out var torn,new RunRandom(seed)));
        Assert.True(torn.Faulty);
        Assert.NotNull(home.Collect(torn,1,60));
        Assert.True(home.Replace(torn,60));
        Assert.False(home.Replace(torn,60));
        Assert.NotNull(home.Collect(torn,1,119));
        Assert.Null(home.Collect(torn,1,120));
        Assert.AreEqual(1,home.Stock.Count);
        Assert.True(new Checkpoint(run).Valid());
    }

    [Test]
    public void CookChangesActualServingByExactlyThePreviewAndLeavesBaseAlone()
    {
        var run=At(12);
        var h=run.Home.Horror;
        h.Current=Omen.TheCook;h.Level=0;h.Accept(0);
        run.Home.CollectStarter(Supply.Healthy);
        var food=run.Home.Stock;
        var effect=food.Preview(Supply.Healthy,run.Stats);
        Assert.AreEqual(28,effect.Hunger,1e-8);
        Assert.True(food.Consume(Supply.Healthy,run.Stats));
        Assert.AreEqual(40+effect.Hunger,run.Stats.Hunger);
        Assert.AreEqual(12,run.Stats.Sanity);
        Assert.AreEqual(4,run.Stats.Comfort);
        run.Tick(60);
        Assert.AreEqual(32,food.Preview(Supply.Healthy,run.Stats).Hunger);
    }

    [Test]
    public void PhantomCannotGiveEvidenceOrRepeatWitnessCost()
    {
        int witnessed=0;
        for(int i=1;i<=500;i++)
        {
            var run=At(15,i);
            var h=run.Home.Horror;
            h.Current=Omen.HoleCake;
            h.AnswerCopy(run,true);
            h.AnswerCopy(run,true);
            Assert.AreEqual(0,run.Home.Case.StatementDay);
            Assert.AreEqual(0,run.Home.Case.NoticeDay);
            Assert.AreEqual(0,run.Home.Case.Objects);
            Assert.GreaterOrEqual(run.Stats.Social,45);
            if(run.Stats.Social<50) witnessed++;
        }
        Assert.That(witnessed,Is.InRange(130,220));
    }

    [Test]
    public void ShadowSleepDecisionPersistsUntilDismissed()
    {
        var run=At(15);
        var h=run.Home.Horror;
        h.Current=Omen.TheShadow;h.Level=34;h.Variant=209;
        Assert.False(h.DreamAtBed);
        h.Accept(0);
        Assert.True(h.DreamAtBed);
        Assert.True(h.DreamAtBed);
        h.Variant=210;
        Assert.False(h.DreamAtBed);
        h.HighThreat=true;
        Assert.True(h.DreamAtBed);
        run.Sleep(3);
        Assert.False(h.Busy);
        Assert.False(h.DreamAtBed);
    }

    [Test]
    public void EveryRoomAndDreamCanBeSolved()
    {
        for(int i=1;i<=1000;i++)
        {
            var room=new FalseRoom(i);
            int hits=0;
            Assert.False(room.Leave(room.Exit));
            for(int n=0;n<6;n++) if(room.Find(n))hits++;
            Assert.AreEqual(3,hits);
            Assert.False(room.Leave(1-room.Exit));
            Assert.True(room.Leave(room.Exit));
            var d=new DreamSequence(i);
            d.Press((d.Sequence[0]+1)%3);
            foreach(int sign in d.Sequence) d.Press(sign);
            Assert.AreEqual(1,d.Mistakes);
            Assert.True(d.Complete);
        }
    }

    [Test]
    public void CrouchVisionGraceAndTwoEscapeRoutes()
    {
        var p=new ApartmentPatrol(-5);
        var rng=new RunRandom(12);
        p.Step(.01,p.X-2,6.2,0,false,15,rng);
        Assert.True(p.Seen);
        for(int i=0;i<35;i++) p.Step(.1,-2,8.8,2,true,15,rng);
        Assert.False(p.Seen || p.Listening);
        Assert.AreEqual(ApartmentPatrol.Result.Hit,p.Step(.01,p.X,6.2,0,false,10,rng));
        Assert.AreEqual(ApartmentPatrol.Result.Moving,p.Step(.01,p.X,6.2,0,false,10,rng));
        Assert.AreEqual(1,p.Hits);
        Assert.AreEqual(ApartmentPatrol.Result.Escape,p.Step(.01,-6.5,8.4,0,true,10,rng));
        Assert.AreEqual(ApartmentPatrol.Result.Escape,p.Step(.01,2.81,6.2,0,false,10,rng));
    }
}
