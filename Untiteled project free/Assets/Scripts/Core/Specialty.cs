using System;

// Special deliveries share the same mail queue, receipt numbers and inventory limits.
public readonly struct Specialty
{
    public readonly string Name, Detail;
    public readonly int Price, Suspicion, Sanity, Comfort, Hunger, Thirst;
    Specialty(string name, int price, string detail, int risk=0, int sanity=0, int comfort=0, int hunger=0, int thirst=0)
    {
        Name=name; Price=price; Detail=detail; Suspicion=risk;
        Sanity=sanity; Comfort=comfort; Hunger=hunger; Thirst=thirst;
    }

    static readonly Specialty[] Items={
        new Specialty("Silver cross",180,"Equip in pockets. One charge stops a fatal dream or patrol failure.",5),
        new Specialty("Ribbon snake",160,"Includes a tank in your bedroom. Feed once a day for +2 sanity and +3 comfort."),
        new Specialty("Cinder bead",90,"Crush once for +15 comfort. Costs 10 thirst.",comfort:15,thirst:10),
        new Specialty("Hollow coin",140,"Break once for +8 base sanity. Costs 15 hunger.",sanity:8,hunger:15)
    };
    public static bool IsSpecial(Product p) => (uint)((int)p-(int)Product.Ward)<Items.Length;
    public static Specialty For(Product p) => Items[(int)p-(int)Product.Ward];
    public static int Count => Items.Length;
}

public sealed partial class Supplies
{
    // Keep the original four ordinary item IDs and array length in old XML saves.
    public int[] Special = new int[Specialty.Count];
    public bool WardEquipped, Snake;
    public int FedDay, CareDays, WardsUsed;
    public bool Protected => WardEquipped && InBag(Product.Ward)>0;
    internal bool ValidGear(int day)
    {
        if(Special==null || Special.Length!=Specialty.Count ||
            FedDay<0 || FedDay>day || CareDays<0 || CareDays>FedDay || WardsUsed<0 ||
            !Snake && FedDay!=0 || (FedDay==0)!=(CareDays==0)) return false;
        foreach(var n in Special) if(n<0 || n>BagLimit) return false;
        return InBag(Product.Snake)==0 && InBag(Product.Ward)<=1 && (!WardEquipped || Protected);
    }
    public bool ToggleWard()
    {
        if(InBag(Product.Ward)==0) return false;
        WardEquipped=!WardEquipped;
        return true;
    }

    void Spend(Product item)
    {
        Add(item,-1,false);
        OpenUnit(item);
    }

    internal void SettleSnake()
    {
        Spend(Product.Snake);
        Snake=true;
    }

    public bool Feed(RunState run)
    {
        if(!run.Home.Rules.Modifiers || !Snake || run.Home.Stock!=this || FedDay>=run.Clock.Day || InBag(Product.PetFood)<1) return false;
        Spend(Product.PetFood);
        FedDay=run.Clock.Day;
        CareDays++;
        var v=run.Stats;
        v.Sanity=Vitals.Clamp(v.Sanity+2);
        v.Comfort=Math.Min(25,v.Comfort+3);
        return true;
    }

    public bool BreakToken(Product item,Vitals v)
    {
        if((item!=Product.Ember && item!=Product.Coin) || InBag(item)==0 || v.House?.Stock!=this || !v.House.Rules.Modifiers) return false;
        var t=Specialty.For(item);
        if((t.Comfort>0 && v.Comfort>=25) || (t.Sanity>0 && v.Sanity>=100) ||
            v.Thirst<t.Thirst || v.Hunger<t.Hunger) return false;
        Spend(item);
        v.Thirst-=t.Thirst;
        v.Hunger-=t.Hunger;
        v.Sanity=Vitals.Clamp(v.Sanity+t.Sanity);
        v.Comfort=Math.Min(25,v.Comfort+t.Comfort);
        v.House.Record.Observe(v);
        return true;
    }

    // Only the failed high-threat branch calls this. Clear the active danger first
    // so the same contact or timeout cannot trigger another charge.
    public bool Intercede(RunState run)
    {
        var h=run.Home.Horror;
        if(!run.Home.Rules.Modifiers || !Protected || run.Home.Stock!=this || run.Home.Evicted || run.Home.Record.Arrested ||
            !h.Warned || !h.HighThreat || !(h.Current==Omen.Dream || h.Patrol || h.Current==Omen.TheShadow)) return false;
        h.Finish("The silver cross broke. You are safe.");
        WardEquipped=false;
        Spend(Product.Ward);
        WardsUsed++;
        run.Stats.Fright=0;
        return true;
    }
}
