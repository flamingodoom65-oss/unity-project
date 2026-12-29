using NUnit.Framework;
using System;
using System.IO;
using System.Linq;

public sealed class FortuneTests
{
    static RunState Create(int seed=55)
    {
        var run=new RunState(seed);
        run.BindStats(90,60,55).Sanity=43;
        return run;
    }

    [Test]
    public void ThousandsOfSpreadsStayUniqueAndNeverStackOpposites()
    {
        int covered=0,star=0,fool=0;
        for(int i=1;i<=4200;i++)
        {
            var run=Create(i);
            var c=run.Home.Cards;
            var s=c.Deal(run,Resident.Mara);
            Assert.AreEqual(3,s.Draw.Distinct().Count());
            Assert.False(s.Draw.Contains(Card.Justice) && (s.Draw.Contains(Card.Judgment)||s.Draw.Contains(Card.Moon)));
            Assert.False(s.Draw.Contains(Card.HangedMan) && s.Draw.Contains(Card.Devil));
            if(s.Change.Contains("Fool"))fool++;
            if(s.Change.Contains("Star"))star++;
            Assert.True(c.Apply(run,s));
            Assert.False(c.Apply(run,s));
            Assert.Null(c.Deal(run,Resident.Iris));
            Assert.AreEqual(50,run.Home.Cash);
            covered|=c.Seen;
            Assert.True(new Checkpoint(run).Valid());
        }
        TestContext.WriteLine("4200 readings. Star rescues "+star+", Fool changes "+fool);
        Assert.AreEqual((1<<15)-1,covered);
        Assert.Greater(star,0);
        Assert.Greater(fool,0);
    }

    [Test]
    public void NoAgentSunNeverInventsProofOrAResident()
    {
        int suns=0;
        for(int seed=345;seed<840;seed++)
        {
            var run=Create(seed);
            run.Home.Case=CaseFile.Fixed(-1,Resident.Mara);
            var c=run.Home.Cards;
            c.SunDraws=5;
            Assert.AreEqual(35,c.SunChance);
            var s=c.Deal(run,Resident.Mara);
            if(!s.Draw.Contains(Card.Sun))continue;
            suns++;
            c.Apply(run,s);
            Assert.AreEqual(0,c.RedDay);
            Assert.AreEqual(0,run.Home.Case.StatementDay);
            Assert.AreEqual(0,run.Home.Case.NoticeDay);
            Assert.AreEqual(-1,run.Home.Case.Assignment);
            StringAssert.Contains("No clear name",c.Hint);
        }
        Assert.Greater(suns,30);
    }

    [Test]
    public void InsufficientFundsCannotSampleNextReading()
    {
        var run=Create();
        run.Home.Post(1,-51,"Test");
        uint seed=run.Chance.State;
        Assert.Null(run.Home.Cards.Deal(run,Resident.Mara));
        Assert.AreEqual(seed,run.Chance.State);
        Assert.AreEqual(99,run.Home.Cash);
    }

    [Test]
    public void FortuneWheelChangesOnlyNewAttemptsAndEmperorOnlyWork()
    {
        var run=Create();
        var home=run.Home;
        var desk=home.Desk;
        desk.Suspicion=16;
        home.Cards.Remaining[(int)Card.Wheel]=7;
        home.Cards.Remaining[(int)Card.Emperor]=3;
        for(int i=0;i<3;i++)
        {
            DeskTests.Match(desk.Begin(run));
            Assert.That(desk.Submit(run),Is.InRange(40,160));
        }
        Assert.AreEqual(16,desk.Suspicion);
        Assert.Null(desk.Begin(run));
        Assert.AreEqual(3,desk.Attempts);
        int before=home.Cash;
        Assert.True(desk.FinishJob(run));
        Assert.AreEqual(before+32,home.Cash);
        Assert.Null(home.Purchase(Product.Cheap,1,Destination.Carry,1,0,out var goods));
        Assert.Null(home.Return(goods,1));
        Assert.AreEqual(before+32,home.Cash);
        run.Clock.SkipWorldTime(3*720);
        Assert.False(home.Cards.Active(Card.Emperor));
        Assert.True(home.Cards.Active(Card.Wheel));
        Assert.True(desk.CanPlay(home));
        run.Clock.SkipWorldTime(4*720);
        Assert.False(home.Cards.Active(Card.Wheel));
        Assert.AreEqual(5,desk.Risk(run));
    }

    [Test]
    public void CardTimersAndModifiersAreReversible()
    {
        var run=Create();
        var home=run.Home;
        var c=home.Cards;
        var v=run.Stats;
        foreach(Card card in Enum.GetValues(typeof(Card))) c.Remaining[(int)card]=Fortune.Duration(card);
        c.Friend=Resident.Mara;
        v.Advance(60);
        Assert.AreEqual(55,v.Thirst);
        Assert.AreEqual(49.5,v.Hunger,.00001);
        v.Sprint(true,14);
        Assert.AreEqual(55,v.Thirst);
        Assert.AreEqual(28,v.EffectiveSanity);
        home.Chat(Resident.Alex,v);
        Assert.AreEqual(50,v.Social);
        home.Chat(Resident.Mara,v);
        Assert.AreEqual(51,v.Social);
        run.Clock.SkipWorldTime(2*720);
        Assert.False(c.Active(Card.Hermit)||c.Active(Card.Tower));
        Assert.AreEqual(28,v.EffectiveSanity);
        run.Clock.SkipWorldTime(720);
        Assert.AreEqual(43,v.EffectiveSanity);
        run.Clock.SkipWorldTime(6*720);
        Assert.True(c.Remaining.All(t=>t==0));
    }

    [Test]
    public void AFreeParcelCannotBeTurnedIntoCash()
    {
        for(int i=1;i<500;i++)
        {
            var run=Create(i);
            var h=run.Home;
            var s=h.Cards.Deal(run,Resident.Elena);
            if (!s.Draw.Contains(Card.Temperance)) continue;
            h.Cards.Apply(run,s);
            var r=h.Stock.Orders.Single();
            Assert.AreEqual(0,r.Refund);
            Assert.NotNull(h.Return(r,1));
            Assert.NotNull(h.Collect(r,1,59));
            Assert.Null(h.Collect(r,1,60));
            Assert.AreEqual(1,h.Stock.Count);
            Assert.AreEqual(50,h.Cash);
            Assert.True(new Checkpoint(run).Valid());
            return;
        }
        Assert.Fail("Test seeds did not include Temperance");
    }

    [Test]
    public void DailyLossWinLimitsAndTiesAreAuditable()
    {
        var run=Create();
        var h=run.Home;
        var c=h.Cards;
        h.Post(1,5000,"Test");
        Assert.Null(c.Roll(run,4));Assert.Null(c.Roll(run,1001));
        int ties=0,loss=0,win=0;
        for(int i=0;i<1000 && c.StakeCap(h.Cash)>=5;i++)
        {
            int before=h.Cash;
            var result=c.Roll(run,5).Value;
            Assert.That(result.House,Is.InRange(1,6)); Assert.That(result.Player,Is.InRange(1,6));
            Assert.AreEqual(before+result.Amount,h.Cash);
            if(result.Player==result.House) { ties++;Assert.AreEqual(before,h.Cash); }
            else if(result.Amount<0) loss+=5; else win+=5;
            Assert.That(c.Luck,Is.InRange(0,15));
        }
        Assert.Greater(ties,0);
        Assert.AreEqual(loss,c.Lost);Assert.AreEqual(win,c.Won);
        Assert.AreEqual(1000,Math.Max(loss,win)); Assert.Null(c.Roll(run,5));
        Assert.True(new Checkpoint(run).Valid());
        run.Clock.SkipWorldTime(720);
        Assert.AreEqual(1000,c.StakeCap(h.Cash));
    }

    [Test]
    public void VoidedGameRefundsTheStakeWithoutUsingTheNextDice()
    {
        for(int seed=1;seed<=300;seed++)
        {
            var run=Create(seed);
            var h=run.Home.Horror;
            h.Current=Omen.Gamma;
            h.Level=5;
            h.Accept(0);
            var cards=run.Home.Cards;
            uint next=run.Chance.State;
            var result=cards.Roll(run,20).Value;
            if(result.Player!=0) continue;
            Assert.AreEqual(0,result.House);
            Assert.AreEqual(0,result.Amount);
            Assert.AreEqual(next,run.Chance.State);
            Assert.AreEqual(150,run.Home.Cash);
            Assert.AreEqual(0,cards.Lost+cards.Won+cards.Luck);
            Assert.True(new Checkpoint(run).Valid());
            return;
        }
        Assert.Fail("Test seeds did not include a void slip");
    }

    [Test]
    public void HangedManRestoresEffectiveSanityEvenAtZeroWithFright()
    {
        for(int seed=1;seed<=300;seed++)
        {
            var run=Create(seed);
            var v=run.Stats;
            v.Sanity=0;
            v.Fright=10;
            var c=run.Home.Cards;
            var draw=c.Deal(run,Resident.Mara);
            if(!draw.Draw.Contains(Card.HangedMan)) continue;
            Assert.True(c.Apply(run,draw));
            Assert.AreEqual(100,v.EffectiveSanity);
            Assert.AreEqual(0,v.Sanity);
            Assert.False(c.Eligible(Card.Devil,v,Array.Empty<Card>()));
            v.Advance(60);
            Assert.AreEqual(99,v.EffectiveSanity,.00001);
            Assert.True(new Checkpoint(run).Valid());
            return;
        }
        Assert.Fail("Test seeds did not include the Hanged Man");
    }

    [Test]
    public void SavePreservesNextDrawBudgetsAndBuffs()
    {
        string folder=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        try
        {
            var run=Create();
            var c=run.Home.Cards;
            c.Apply(run,c.Deal(run,Resident.Victor));
            c.Roll(run,10);
            run.Home.Horror.LastMajor=0;
            run.Home.Horror.MajorToday=1;
            var file=new CheckpointFile(folder);
            file.Save(run);
            var copy=file.Load(out bool backup);
            Assert.False(backup);
            Assert.AreEqual(1,copy.Home.Horror.MajorToday);
            Assert.False(copy.Home.Horror.CanStart(2,119));
            CollectionAssert.AreEqual(c.Remaining,copy.Home.Cards.Remaining);
            Assert.AreEqual(c.Seen,copy.Home.Cards.Seen);
            Assert.AreEqual(run.Chance.Next(),copy.Chance.Next());
            Assert.AreEqual(run.Events.Next(),copy.Events.Next());
            Assert.AreEqual(run.Stats.EffectiveSanity,copy.Stats.EffectiveSanity);
        }
        finally { if(Directory.Exists(folder))Directory.Delete(folder,true); }
    }
}
