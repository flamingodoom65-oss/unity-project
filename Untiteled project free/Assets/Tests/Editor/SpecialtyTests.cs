using System;
using System.IO;
using NUnit.Framework;

public sealed class SpecialtyTests
{
    RunState run;
    Household home;
    Supplies stock;
    Vitals stats;

    [SetUp]
    public void Start()
    {
        run=new RunState(993);
        home=run.Home;
        stats=run.BindStats(100,70,80);
        stats.Sanity=44;
        stock=home.Stock;
        home.Post(1,1200,"Test budget");
        home.Desk.Mastery=80;
    }

    Receipt Order(Product product)
    {
        Assert.Null(home.Purchase(product,1,Destination.Mailbox,1,0,out var receipt));
        Assert.False(receipt.Arrived(59.9));
        Assert.NotNull(home.Collect(receipt,1,59));
        Assert.Null(home.Collect(receipt,1,60));
        Assert.NotNull(home.Collect(receipt,1,60));
        return receipt;
    }

    [Test]
    public void SupplyChainCannotBypassAccessAndRefundsNeverRemoveRisk()
    {
        home.Desk.Mastery=79;
        Assert.False(home.Desk.BuyPrivacy(home,1));
        foreach(Product p in new[]{Product.Ward,Product.Ember,Product.Snake,Product.Coin})
            Assert.NotNull(home.Purchase(p,1,Destination.Mailbox,1,0,out _));
        home.Desk.Mastery=80;
        Assert.NotNull(home.Purchase(Product.Ward,1,Destination.Carry,1,0,out _));
        Assert.NotNull(home.Purchase(Product.Snake,2,Destination.Mailbox,1,0,out _));
        int cash=home.Cash;
        Assert.Null(home.Purchase(Product.Ward,1,Destination.Mailbox,1,0,out var order));
        Assert.NotNull(home.Purchase(Product.Ward,1,Destination.Mailbox,1,0,out _));
        Assert.AreEqual(5,home.Desk.Suspicion);
        Assert.AreEqual(cash-180,home.Cash);
        Assert.Null(home.Return(order,1));
        Assert.AreEqual(cash,home.Cash);
        Assert.AreEqual(5,home.Desk.Suspicion);
        Assert.True(new Checkpoint(run).Valid());
    }

    [TestCase(Omen.Dream)]
    [TestCase(Omen.Mummy)]
    [TestCase(Omen.TheShadow)]
    public void OnlyOneChargeCanInterceptAnEligibleLoss(Omen type)
    {
        var order=Order(Product.Ward);
        var h=home.Horror;
        h.Current=type;
        h.Accept(0);
        h.HighThreat=true;
        Assert.False(stock.Intercede(run));
        Assert.True(stock.ToggleWard());
        Assert.NotNull(home.Return(order,1));
        h.HighThreat=false;
        Assert.False(stock.Intercede(run));
        h.HighThreat=true;
        home.Evicted=true;
        Assert.False(stock.Intercede(run));
        home.Evicted=false;
        home.Record.Arrested=true;
        Assert.False(stock.Intercede(run));
        home.Record.Arrested=false;
        stats.Fright=10;
        Assert.True(stock.Intercede(run));
        Assert.False(stock.Intercede(run));
        Assert.False(h.Busy || stock.Protected || stock.ToggleWard());
        Assert.AreEqual(0,stats.Fright);
        Assert.AreEqual(1,stock.WardsUsed);
        Assert.AreEqual(0,order.Refund);
        Assert.True(new Checkpoint(run).Valid());
    }

    [Test]
    public void FeedingIsDailyUsesOneTinAndRespectsCaps()
    {
        Assert.False(stock.Feed(run));
        var pet=Order(Product.Snake);
        Assert.True(stock.Snake);
        Assert.AreEqual(0,pet.Refund);
        Assert.AreEqual(0,stock.Count);
        Assert.NotNull(home.Purchase(Product.Snake,1,Destination.Mailbox,1,0,out _));
        Assert.False(stock.Feed(run));
        Assert.Null(home.Purchase(Product.PetFood,2,Destination.Carry,1,60,out var food));
        Assert.True(stock.Feed(run));
        Assert.False(stock.Feed(run));
        Assert.AreEqual(8,food.Refund);
        Assert.AreEqual(46,stats.Sanity);
        Assert.AreEqual(3,stats.Comfort);
        run.Clock.SkipWorldTime(720);
        stats.Sanity=99;
        stats.Comfort=24;
        Assert.True(stock.Feed(run));
        Assert.AreEqual(100,stats.Sanity);
        Assert.AreEqual(25,stats.Comfort);
        Assert.AreEqual(0,stock.Count);
        Assert.AreEqual(0,food.Refund);
        Assert.True(new Checkpoint(run).Valid());
    }

    [Test]
    public void CursedItemsSpendOnceAndNeverOverdraw()
    {
        var coin=Order(Product.Coin);
        var bead=Order(Product.Ember);
        stats.Hunger=14;
        Assert.False(stock.BreakToken(Product.Coin,stats));
        Assert.AreEqual(140,coin.Refund);
        stats.Hunger=20;
        Assert.True(stock.BreakToken(Product.Coin,stats));
        Assert.AreEqual(52,stats.Sanity);
        Assert.AreEqual(5,stats.Hunger);
        Assert.AreEqual(5,home.Record.LowHunger);
        Assert.True(stock.BreakToken(Product.Ember,stats));
        Assert.AreEqual(15,stats.Comfort);
        Assert.AreEqual(70,stats.Thirst);
        Assert.False(stock.BreakToken(Product.Ember,stats));
        Assert.AreEqual(0,coin.Refund+bead.Refund);
        Assert.True(new Checkpoint(run).Valid());
    }

    [Test]
    public void ReloadPreservesTankWardAndExpiryAndFreshStartResetsThem()
    {
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        try
        {
            Order(Product.Ward);
            Order(Product.Snake);
            home.Purchase(Product.PetFood,1,Destination.Carry,1,60,out _);
            stock.ToggleWard();
            stock.Feed(run);
            Assert.True(home.Desk.BuyPrivacy(home,1));
            Assert.False(home.Desk.BuyPrivacy(home,1));
            run.Sleep(3);
            var file=new CheckpointFile(path);
            file.Save(run);
            var copy=file.Load(out bool backup);
            Assert.False(backup);
            var restored=copy.Home.Stock;
            Assert.True(restored.Protected && restored.Snake);
            Assert.AreEqual(1,restored.FedDay);
            Assert.False(restored.Feed(copy));
            Assert.AreEqual(home.Record.Id,copy.Home.Record.Id);
            Assert.True(copy.Home.Desk.Private(7));
            Assert.False(copy.Home.Desk.Private(8));
            var fresh=new RunState(run.Seed);
            Assert.AreNotEqual(home.Record.Id,fresh.Home.Record.Id);
            Assert.False(fresh.Home.Stock.Snake || fresh.Home.Stock.Protected || fresh.Home.Desk.Private(1));
        }
        finally { if(Directory.Exists(path)) Directory.Delete(path,true); }
    }

    [Test]
    public void DistrictRequiresEvidenceAndExplicitWarningEvenWithNoAgent()
    {
        home.Case=CaseFile.Fixed(CaseFile.Outside,Resident.Nadia);
        var desk=home.Desk;
        desk.Suspicion=85;
        desk.Begin(run);
        Assert.True(home.Record.Pending);
        Assert.False(home.Record.Arrested);
        desk.Begin(run);
        Assert.False(home.Record.Arrested);
        home.Record.Respond(1,false);
        Assert.True(home.Record.LastChance);
        Assert.True(desk.FinishJob(run));
        Assert.False(home.Record.Arrested);
        desk.Begin(run);
        Assert.True(home.Record.Arrested);
        Assert.False(desk.CanPlay(home));
        StringAssert.Contains("Night Windows + Night Windows",home.Record.Evidence);
    }

    [Test]
    public void StandDownAllowsSafeWorkAndClearsSummonsAfterRest()
    {
        var desk=home.Desk;
        desk.Suspicion=85;
        Assert.True(desk.BuyPrivacy(home,1));
        home.Record.Respond(1,true);
        Assert.Null(desk.Begin(run));
        Assert.NotNull(home.Purchase(Product.Ward,1,Destination.Mailbox,1,0,out _));
        Assert.True(desk.FinishJob(run));
        run.Clock.SkipWorldTime(720);
        Assert.False(home.Record.Pending);
        Assert.Less(desk.Suspicion,90);
        Assert.Null(desk.Begin(run));
        run.Clock.SkipWorldTime(1440);
        Assert.NotNull(desk.Begin(run));
        Assert.False(home.Record.Arrested);
    }
}
