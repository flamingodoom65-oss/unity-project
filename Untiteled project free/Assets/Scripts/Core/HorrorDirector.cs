using System;

// Serialized encounter IDs. The last five slots are mutually exclusive in Basic.
public enum Omen { None, Knock, FalseRoom, Dream, Gamma, HoleCake, TheCook, TheShadow, Mummy }

public static class HorrorRules
{
    public const int Limit = 2, Cooldown = 120, DreamTime = 25, PatrolTime = 40;
    static readonly int[] Boundaries = { 80, 60, 40, 20, 0 };
    static readonly int[] Chances = { 0, 1, 3, 6, 10 };
    public static int Chance(double effective)
    {
        for (int i=0; i<Boundaries.Length; i++)
            if (effective >= Boundaries[i]) return Chances[i];
        return 10;
    }

    // Activation is strictly below 50. Each further full interval adds one step.
    static int Band(double sanity, int interval) =>
        Math.Max(0, (int)Math.Floor((50 - sanity) / interval));
    public static int Failure(double sanity) => Math.Min(20, 5 + 5*Band(sanity,10));
    public static int Inflation(double sanity) => Math.Min(15, 5 + 5*Band(sanity,20));
    public static int FoodLoss(double sanity) => Math.Min(20, 10 + Band(sanity,5));
    public static int Fault(double sanity) => Math.Min(10, 5 + Band(sanity,10));
    public static int Phantom(double sanity) => Math.Min(35, 5 + 10*Band(sanity,15));
    public static int Figure(double sanity) => Math.Min(40, 5 + 10*Band(sanity,5));
    public static int Distort(double sanity) => Math.Min(35, 5 + 15*Band(sanity,15));
    public static int Speech(double sanity) => Math.Min(30, 10 + 10*Band(sanity,15));
}

[Serializable]
public sealed class HorrorDirector
{
    public Omen Current;
    public int MajorToday, Rolls, Quiet, Variant, MeterDay;
    public double LastMajor = -HorrorRules.Cooldown, Until, Level;
    public bool Warned, HighThreat, Uncertain, Voice, Warped;
    public string Last = "";
    public int Resolved;
    [NonSerialized, System.Xml.Serialization.XmlIgnore] public bool AtHome;
    [NonSerialized, System.Xml.Serialization.XmlIgnore] public bool Enabled = true;

    public bool Busy => Current != Omen.None;
    public bool Gamma => Current == Omen.Gamma && Warned;
    public bool Cook => Current == Omen.TheCook && Warned;
    public bool Patrol => Current == Omen.Mummy && Warned;

    public bool CanStart(int day, double seconds) => day>1 && !Busy &&
        MajorToday<HorrorRules.Limit && seconds-LastMajor>=HorrorRules.Cooldown;

    public void Expire(double now)
    {
        if (Until>0 && now>=Until) Finish("The disturbance passed.");
    }

    internal void Minute(RunState run)
    {
        var clock=run.Clock;
        double now=clock.ActiveSeconds;
        Expire(now);
        if (!Enabled || !run.Home.Rules.Modifiers || run.Stats==null || run.Home.Evicted) return;
        var random=run.Events;
        Rolls++;
        int roll=random.Next()%100;
        if (Busy || roll>=HorrorRules.Chance(run.Stats.EffectiveSanity))
        {
            Quiet++;
            return;
        }
        var cards=run.Home.Cards;
        int minor=20+(cards.Active(Card.Moon)?10:0);
        if (!CanStart(clock.Day,now) || cards.Active(Card.Justice) || random.Next()%100<minor)
        {
            Begin(Omen.Knock,run);
            return;
        }

        double sanity=run.Stats.Sanity;
        Omen chosen=Omen.None;
        // Judgment already supplies one low-sanity modifier for its full term.
        if (!cards.Active(Card.Judgment) && sanity<50)
        {
            // Reserve a share for the duplicate and the shape. Distribute the remainder
            // among ordinary encounters and modifiers appropriate to the room.
            int ticket=random.Next()%100;
            if (ticket<HorrorRules.Phantom(sanity)) chosen=Omen.HoleCake;
            else if (ticket<HorrorRules.Phantom(sanity)+HorrorRules.Figure(sanity)) chosen=Omen.TheShadow;
            else chosen=(random.Next()%(AtHome?5:4)) switch
            {
                0=>Omen.Gamma, 1=>Omen.TheCook, 4=>Omen.Mummy, _=>Omen.None
            };
        }
        if (chosen==Omen.None)
            chosen=AtHome && random.Next()%2==0 ? Omen.FalseRoom : Omen.Dream;
        Begin(chosen,run);
    }

    void Begin(Omen omen,RunState run)
    {
        Current=omen;
        var rng=run.Events;
        Variant=rng.Next();
        Level=run.Stats.Sanity;
        if (omen==Omen.Knock)
        {
            Until=run.Clock.ActiveSeconds+5;
            return;
        }
        LastMajor=run.Clock.ActiveSeconds;
        MajorToday++;
        if (omen==Omen.TheCook && MeterDay!=run.Clock.Day)
        {
            MeterDay=run.Clock.Day;
            Uncertain=true;
        }
        if (omen==Omen.Mummy)
        {
            Warped=rng.Next()%100<HorrorRules.Distort(Level);
            Voice=rng.Next()%100<HorrorRules.Speech(Level);
            HighThreat=Level<10 && rng.Next()%100<10;
        }
        if (omen==Omen.TheShadow)
            HighThreat=Level<25 && run.Stats.PoorSleep && rng.Next()%100<10;
    }

    public void Accept(double now)
    {
        if (!Busy || Warned) return;
        Warned=true;
        if (Current==Omen.Gamma || Current==Omen.TheCook) Until=now+60;
        if (Current==Omen.TheShadow) Until=now+120;
    }

    // The sleep check belongs to the event already charged to the minute budget.
    // Reopening the bed does not draw again.
    public bool DreamAtBed => Warned && (Current==Omen.Mummy && HighThreat ||
        Current==Omen.TheShadow && (HighThreat || Level<35 && Variant%100<10));

    public void Finish(string reason)
    {
        if (!Busy) return;
        if (Current!=Omen.Knock) { Last=Current+" / "+reason; Resolved++; }
        Current=Omen.None;
        Warned=HighThreat=Uncertain=Voice=Warped=false;
        Until=0;
    }

    public string AnswerCopy(RunState run,bool shout)
    {
        if (Current!=Omen.HoleCake) return "";
        // A phantom is never passed into the case or relationship conversation pipeline.
        bool heard=run.Events.Next()%100<35;
        if (heard && shout) run.Stats.Social=Vitals.Clamp(run.Stats.Social-5);
        string result=!heard ? "The stairwell is empty." : shout ?
            "A neighbour heard the shouting. Social -5." : "Someone asks if you are all right. No penalty.";
        Finish(result);
        return result;
    }

    public bool Valid(int day,double active) => (uint)Current<=8 && (uint)MajorToday<=HorrorRules.Limit &&
        Rolls>=0 && Quiet>=0 && Quiet<=Rolls && Resolved>=0 && MeterDay>=0 && MeterDay<=day &&
        Variant>=0 && Level>=0 && Level<=100 && Until>=0 && Until<=active+120.01 &&
        LastMajor>=-HorrorRules.Cooldown && LastMajor<=active && Last!=null;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public void Preview(Omen omen, RunState run, bool severe=false)
    {
        Finish("Preview cleared.");
        var count=MajorToday;
        double previous=LastMajor;
        Begin(omen,run);
        MajorToday=count;
        LastMajor=previous;
        if (omen==Omen.TheShadow) Variant=0;
        HighThreat=severe;
    }
#endif
}

public sealed partial class Household
{
    public HorrorDirector Horror = new HorrorDirector();
    public Fortune Cards = new Fortune();
    public int Earn(int pay) => Cards.Active(Card.Emperor) ? pay*2 : pay;
    public int Markup => Horror.Gamma ? HorrorRules.Inflation(Horror.Level) :
        Cards.Active(Card.Judgment) && Cards.Curse==Omen.Gamma ? 5 : 0;
    public int MealLoss => Horror.Cook ? HorrorRules.FoodLoss(Horror.Level) :
        Cards.Active(Card.Judgment) && Cards.Curse==Omen.TheCook ? 10 : 0;
    public int Quote(Product product) => Price(product,Specialty.IsSpecial(product)?0:Markup);
    public static int Price(Product product,int surcharge) =>
        (Goods.For(product).Price*(100+surcharge)+99)/100;
}
