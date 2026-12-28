using System;
using System.IO;
using NUnit.Framework;

public sealed class EconomyTests
{
    RunState run;
    Household home => run.Home;
    Errands jobs => home.Jobs;
    Supplies stock => home.Stock;
    int day => run.Clock.Day;
    string folder;

    [SetUp]
    public void Start()
    {
        run=new RunState(614);
        run.BindStats(100,100,100);
        folder=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
    }

    [TearDown]
    public void Finish()
    {
        if(Directory.Exists(folder)) Directory.Delete(folder,true);
    }

    void Reload()
    {
        var file=new CheckpointFile(folder);
        file.Save(run);
        run=file.Load(out bool backup);
        Assert.NotNull(run);
        Assert.False(backup);
    }

    Receipt Order(Product product,int n=1,Destination target=Destination.Carry)
    {
        Assert.Null(home.Purchase(product,n,target,day,run.Clock.WorldSeconds,out var receipt));
        return receipt;
    }

    [Test]
    public void DelayedParcelIsHeldAndCannotBeClaimedOrReturnedTwice()
    {
        var parcel=Order(Product.Water,2,Destination.Mailbox);
        run.Tick(59);
        Assert.NotNull(home.Collect(parcel,day,run.Clock.WorldSeconds));
        stock.Bag[0]=Supplies.BagLimit;
        run.Sleep(3);
        Reload();
        Assert.NotNull(home.Collect(parcel,day,run.Clock.WorldSeconds));
        parcel=stock.Orders[0];
        Assert.NotNull(home.Collect(parcel,day,run.Clock.WorldSeconds));
        Assert.AreEqual(0,stock.Bag[2]);
        stock.Transfer(Supply.Healthy,true); stock.Transfer(Supply.Healthy,true);
        Assert.Null(home.Collect(parcel,day,run.Clock.WorldSeconds));
        Assert.NotNull(home.Collect(parcel,day,run.Clock.WorldSeconds));
        Assert.True(stock.Transfer(Supply.Water,true));
        run.Stats.Thirst=1;
        Assert.True(stock.Consume(Supply.Water,run.Stats));
        Reload();
        Assert.AreEqual(4,stock.Orders[0].Refund);
        Assert.Null(home.Return(stock.Orders[0],day));
        Reload();
        Assert.NotNull(home.Return(stock.Orders[0],day));
        Assert.AreEqual(146,home.Cash);
        Assert.AreEqual(0,stock.Fridge[2]+stock.Bag[2]);
    }

    [Test]
    public void OrdersAreAtomicAndEssentialsNeverSellOut()
    {
        var gift=Order(Product.Gift,3);
        int before=home.Cash;
        Assert.NotNull(home.Purchase(Product.Gift,1,Destination.Carry,day,0,out _));
        Assert.NotNull(home.Purchase(Product.Tablets,3,Destination.Carry,day,0,out _));
        Assert.NotNull(home.Purchase(Product.Water,0,Destination.Carry,day,0,out _));
        Assert.AreEqual(1,home.Ledger.Count);
        Assert.AreEqual(before,home.Cash);
        Assert.Null(home.Return(gift,day));
        for(int i=0;i<4;i++) Order(Product.Water,5);
        Assert.NotNull(home.Purchase(Product.Water,5,Destination.Carry,day,0,out _));
        var parcel=Order(Product.PetFood,1,Destination.Mailbox);
        Assert.Null(home.Return(parcel,day));
        Assert.NotNull(home.Collect(parcel,day,1000));
        Assert.AreEqual(70,home.Cash);
        stock.Fridge[0]=Supplies.FridgeLimit;
        Assert.False(home.Buy(Supply.Cheap,day));
        Assert.False(stock.Transfer(Supply.Water,true));
        Assert.AreEqual(70,home.Cash);
    }

    [Test]
    public void FullMailboxPreservesBalanceAndOlderDeliveries()
    {
        for(int i=0;i<8;i++) Order(Product.Water,1,Destination.Mailbox);
        Assert.NotNull(home.Purchase(Product.Healthy,1,Destination.Mailbox,day,0,out _));
        Assert.AreEqual(118,home.Cash);
        Reload();
        Assert.Null(home.Return(stock.Orders[5],day));
        Order(Product.Water,1,Destination.Mailbox);
        run.Clock.SkipWorldTime(2*720);
        Assert.Null(home.Collect(stock.Orders[0],day,run.Clock.WorldSeconds));
        Assert.AreEqual(118,home.Cash);
    }

    [Test]
    public void FictionalBoostsExpireOnActiveTimeAndOpenedPacksLoseTheirRefund()
    {
        var box=Order(Product.Tablets);
        stock.UseExtra(Product.Tablets,run.Stats);
        Assert.AreEqual(25,run.Stats.Comfort);
        Assert.AreEqual(5,stock.InBag(Product.Tablets));
        Assert.NotNull(home.Return(box,day));
        run.Sleep(6);
        Reload();
        stock.UseExtra(Product.Tablets,run.Stats);
        Assert.AreEqual(5,stock.InBag(Product.Tablets));
        run.Stats.Advance(600);
        stock.UseExtra(Product.Tablets,run.Stats);
        Assert.AreEqual(4,stock.InBag(Product.Tablets));
        Order(Product.Cigarettes,2);
        run.Stats.Thirst=run.Stats.Hunger=0;
        run.Stats.Sanity=100;
        stock.SmokedThisWeek=10;
        stock.UseExtra(Product.Cigarettes,run.Stats);
        stock.UseExtra(Product.Cigarettes,run.Stats);
        Assert.AreEqual(1,stock.InBag(Product.Cigarettes));
        run.Stats.Advance(120);
        Assert.AreEqual(95.5,run.Stats.Sanity,.001);
        run.Clock.SkipWorldTime(7*720);
        Assert.AreEqual(0,stock.SmokedThisWeek);
    }

    void Work(Job job,params TaskSite[] sites)
    {
        Assert.True(jobs.Accept(job,run.Clock.ActiveSeconds));
        foreach(var site in sites)jobs.Complete(site,run);
        Assert.True(jobs.Done(job));
        Assert.AreEqual(Job.None,jobs.Active);
    }

    [Test]
    public void JobsHaveOrderedProgressOnePayoutAndNoSuspicion()
    {
        Assert.True(jobs.Accept(Job.Delivery,0));
        jobs.Complete(TaskSite.ParcelShelf,run);
        Assert.AreEqual(150,home.Cash);
        jobs.Complete(TaskSite.Post,run);
        run.Tick(15);
        Reload();
        jobs.Complete(TaskSite.ParcelShelf,run);
        jobs.Complete(TaskSite.ParcelShelf,run);
        Assert.AreEqual(15,jobs.LastDuration);
        Assert.False(jobs.Accept(Job.Delivery,15));
        Work(Job.Cleaning,TaskSite.Mop,TaskSite.SpillB,TaskSite.SpillB,TaskSite.SpillC,TaskSite.SpillA);
        jobs.Accept(Job.Phone,15);
        jobs.Cancel();
        jobs.Complete(TaskSite.Phone,run);
        Assert.AreEqual(186,home.Cash);
        Work(Job.Phone,TaskSite.Phone);
        Reload();
        Assert.AreEqual(198,home.Cash);
        Assert.AreEqual(0,home.Desk.Suspicion);
        Assert.AreEqual(24,jobs.ManagerTrust);
        Assert.AreEqual(8,jobs.Trust[(int)Resident.Darius]);
        run.Clock.SkipWorldTime(720);
        Work(Job.Phone,TaskSite.Phone);
        Assert.True(jobs.Friendly);
    }

    [Test]
    public void WarningsAndOrdinaryEvictionAreCalendarEvents()
    {
        run.Clock.SkipWorldTime(22*720);
        Assert.True(home.NeedsNotice(day)); Assert.AreEqual(23,day);
        home.NoticeRead=day; Reload();
        Assert.False(home.NeedsNotice(day));
        run.Clock.SkipWorldTime(6*720);
        Assert.True(home.NeedsNotice(day)); Assert.AreEqual(29,day);
        run.Clock.SkipWorldTime(720);
        Assert.AreEqual(300,home.Arrears);
        Assert.AreEqual(31,home.EvictionDay);
        Assert.False(home.Evicted);
        Reload();
        run.Clock.SkipWorldTime(720);
        Assert.True(home.Evicted);
        Assert.AreEqual(150,home.Cash);
        Assert.AreEqual(0,home.Ledger.Count);
    }

    [Test]
    public void GraceIsGrantedOnlyOnceAndLatePaymentSurvivesReload()
    {
        jobs.ManagerTrust=25;
        run.Clock.SkipWorldTime(29*720);
        Assert.AreEqual(33,home.EvictionDay);
        Reload();
        run.Clock.SkipWorldTime(2*720);
        Assert.False(home.Evicted);
        StringAssert.Contains("Final warning",home.RentNotice(day));
        home.Post(day,150,"Work");
        Assert.True(home.PayRent(day));
        Assert.False(home.PayRent(day));
        Reload();
        run.Clock.SkipWorldTime(28*720);
        Assert.AreEqual(60,day);
        Assert.AreEqual(61,home.EvictionDay);
        Assert.AreEqual(2,home.Ledger.Count);
        run.Clock.SkipWorldTime(720);
        Assert.True(home.Evicted);
    }

    [Test]
    public void TwoSafeShiftsCoverFoodAndRentAcrossTwoMonths()
    {
        home.CollectStarter(Supply.Healthy);
        home.CollectStarter(Supply.Water);
        for(int d=1;d<=60;d++)
        {
            Work(Job.Cleaning,TaskSite.Mop,TaskSite.SpillA,TaskSite.SpillB,TaskSite.SpillC);
            Work(Job.Delivery,TaskSite.Post,TaskSite.ParcelShelf);
            for(int minute=0;minute<8;minute++)
            {
                run.Tick(60); run.Stats.Advance(60);
                foreach(var need in new[]{Supply.Healthy,Supply.Water})
                {
                    if((need==Supply.Water?run.Stats.Thirst:run.Stats.Hunger)>35) continue;
                    if(stock.Bag[(int)need]==0) Order((Product)need);
                    Assert.True(stock.Consume(need,run.Stats));
                }
            }
            if(d==7 || d==30 || d==60) TestContext.WriteLine($"Day {d}: ${home.Cash}, debt ${home.Arrears}");
            run.Sleep(4);
            Assert.AreEqual(0,home.Arrears);
            Assert.False(home.Evicted);
            Assert.AreEqual(0,home.Desk.Suspicion);
            if(d%7==0) Reload();
        }
        Assert.AreEqual(2,home.Ledger.FindAll(t=>t.Reason=="Rent").Count);
        Assert.AreEqual(90,home.NextRent);
    }

    [Test]
    public void GraceExpiresAfterBothExtraDaysAndTheFinalWarning()
    {
        jobs.ManagerTrust=25;
        run.Clock.SkipWorldTime(29*720);
        Assert.True(home.NeedsNotice(30));
        for(int i=30;i<=32;i++)
        {
            Assert.False(home.Evicted);
            Assert.AreEqual(300,home.Arrears);
            Assert.AreEqual(33,home.EvictionDay);
            Reload();
            run.Clock.SkipWorldTime(720);
        }
        Assert.True(home.Evicted);
        Assert.AreEqual(0,home.Ledger.Count);
    }

    [Test]
    public void OlderDebtWithoutADeadlineAlwaysGetsAWarning()
    {
        home.Arrears=300;
        run.Clock.SkipWorldTime(10);
        Reload();
        Assert.AreEqual(2,home.EvictionDay);
        Assert.True(home.NeedsNotice(1));
    }

    [Test]
    public void CashAndCapacityFailuresKeepTheSameReceiptAndStock()
    {
        home.Post(day,-150,"Other");
        Assert.NotNull(home.Purchase(Product.Water,1,Destination.Carry,day,0,out var rejected));
        Assert.Null(rejected);
        Assert.AreEqual(0,stock.Orders.Count);
        Assert.AreEqual(0,stock.Count);
        home.Post(day,10,"Work");
        var receipt=Order(Product.Water,2);
        run.Stats.Thirst=1;
        stock.Consume(Supply.Water,run.Stats);
        Assert.Null(home.Return(receipt,day));
        Reload();
        Assert.AreEqual(4,stock.Orders[0].Credited);
        Assert.AreEqual(day,stock.Orders[0].RefundDay);
        Assert.AreEqual(6,home.Cash);
    }
}
