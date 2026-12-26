using NUnit.Framework;

public class SuppliesTests
{
    [Test]
    public void StacksMoveAndPreviewsMatchCappedRestores()
    {
        var home = new Household();
        var stock = home.Stock;
        var v = new Vitals(100,91,92) { Comfort = 23 };
        Assert.True(home.CollectStarter(Supply.Healthy));
        Assert.False(home.CollectStarter(Supply.Healthy));
        Assert.True(home.Buy(Supply.Healthy,1));
        Assert.AreEqual(142,home.Cash);
        Assert.True(stock.Transfer(Supply.Healthy,true));
        Assert.AreEqual(2,stock.Fridge[0]);
        Assert.False(stock.Consume(Supply.Healthy,v));
        Assert.True(stock.Transfer(Supply.Healthy,false));
        var meal = stock.Preview(Supply.Healthy,v);
        Assert.AreEqual(9,meal.Hunger);
        Assert.AreEqual(2,meal.Comfort);
        Assert.True(stock.Consume(Supply.Healthy,v));
        Assert.AreEqual(100,v.Hunger);
        Assert.AreEqual(25,v.Comfort);
        home.CollectStarter(Supply.Water);
        Assert.AreEqual(8,stock.Preview(Supply.Water,v).Thirst);
        Assert.True(stock.Consume(Supply.Water,v));
        Assert.AreEqual(100,v.Thirst);
        v.Advance(300);
        Assert.AreEqual(20,v.Comfort);
    }

    [Test]
    public void StreakCountsMealsAndBlocksUnfundedPurchases()
    {
        var home = new Household();
        var v = new Vitals();
        for(int i=1;i<=6;i++)
        {
            v.Hunger = 30;
            Assert.True(home.Buy(Supply.Cheap,1));
            Assert.True(home.Stock.Transfer(Supply.Cheap,false));
            Assert.True(home.Stock.Consume(Supply.Cheap,v));
            Assert.AreEqual(80,v.Hunger);
            Assert.AreEqual(i<5 ? 100 : i==5 ? 98 : 97,v.Sanity);
        }
        home.CollectStarter(Supply.Healthy);
        home.Stock.Consume(Supply.Healthy,v);
        Assert.AreEqual(0,home.Stock.CheapStreak);
        Assert.AreEqual(120,home.Cash);
        home.Post(1,-120,"Other");
        Assert.False(home.Buy(Supply.Cheap,1));
        Assert.AreEqual(0,home.Stock.Fridge[1]);
    }

    [Test]
    public void FriendlyContactAndIsolationRespectDailyLimits()
    {
        var h = new Household();
        var v = new Vitals { Sanity = 50 };
        for(int i=0;i<8;i++) h.Contact(v,"neighbor",true);
        Assert.AreEqual(50.5,v.Sanity);
        Assert.AreEqual(56,v.Social);
        h.StartDay(2,v);
        h.Contact(v,"neighbor",true);
        Assert.AreEqual(51,v.Sanity);
        v.Social = 22;
        for(int i=3;i<=12;i++)h.StartDay(i,v);
        Assert.True(h.Isolation);
        Assert.AreEqual(48,v.Sanity);
    }
}
