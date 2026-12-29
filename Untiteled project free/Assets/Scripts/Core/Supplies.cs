using System;

public enum Supply { Healthy, Cheap, Water }

public readonly struct Food
{
    public readonly string Name;
    public readonly int Price, Hunger, Thirst, Comfort;

    Food(string name, int price, int hunger, int thirst, int comfort)
    {
        Name = name;
        Price = price;
        Hunger = hunger;
        Thirst = thirst;
        Comfort = comfort;
    }

    public static Food For(Supply item) => item switch
    {
        Supply.Healthy => new Food("Healthy meal", 8, 35, 0, 5),
        Supply.Cheap => new Food("Cheap meal", 5, 50, 0, 0),
        Supply.Water => new Food("Water", 4, 0, 100, 0),
        _ => throw new ArgumentOutOfRangeException(nameof(item))
    };
}

public readonly struct Serving
{
    public readonly double Hunger, Thirst, Comfort, Penalty;
    public bool Useful => Hunger + Thirst + Comfort > 0;

    public Serving(Supply item, Vitals v, int streak)
    {
        Food food = Food.For(item);
        double scale=1-(v.House?.MealLoss??0)/100d;
        Hunger = Math.Min(100 - v.Hunger, food.Hunger*scale);
        Thirst = Math.Min(100 - v.Thirst, food.Thirst*scale);
        Comfort = Math.Min(25 - v.Comfort, food.Comfort*scale);
        Penalty = item == Supply.Cheap && streak >= 4 ? Math.Min(v.Sanity, streak == 4 ? 2 : 1) : 0;
    }
}

[Serializable]
public sealed partial class Supplies
{
    public int[] Bag = new int[3], Fridge = new int[3];
    public int CheapStreak;
    public int Count => Bag[0] + Bag[1] + Bag[2]+Extras[0]+Extras[1]+Extras[2]+Extras[3]+Special[0]+Special[2]+Special[3];

    public bool Valid()
    {
        if (CheapStreak < 0 || Bag == null || Fridge == null || Bag.Length != 3 || Fridge.Length != 3)
            return false;
        for (int i = 0; i < 3; i++)
            if (Bag[i] < 0 || Fridge[i] < 0 || Bag[i] > 999999 || Fridge[i] > 999999) return false;
        return true;
    }

    public bool Transfer(Supply item, bool store)
    {
        var from = store ? Bag : Fridge;
        var to = store ? Fridge : Bag;
        int index = (int)item;
        if (from[index] <= 0 || (store ? Stored>=FridgeLimit : Count>=BagLimit)) return false;
        from[index]--;
        to[index]++;
        return true;
    }

    public Serving Preview(Supply item, Vitals stats) => new Serving(item, stats, CheapStreak);

    public bool Consume(Supply item, Vitals stats)
    {
        var effect = Preview(item, stats);
        if (Bag[(int)item] <= 0 || !effect.Useful) return false;
        stats.House?.Record.Observe(stats);
        Bag[(int)item]--;
        OpenUnit((Product)item);
        stats.Hunger += effect.Hunger;
        stats.Thirst += effect.Thirst;
        stats.Comfort += effect.Comfort;
        stats.Sanity -= effect.Penalty;
        stats.House?.Record.Observe(stats);
        if(item!=Supply.Water) stats.House?.Record.Meal(item);
        if (item == Supply.Cheap) CheapStreak++;
        if (item == Supply.Healthy) CheapStreak = 0;
        return true;
    }
}
