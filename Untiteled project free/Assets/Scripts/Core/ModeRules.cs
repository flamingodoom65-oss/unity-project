using System;
using System.Xml.Serialization;

// Zero is the original campaign, including checkpoints predating the mode picker.
public enum RunMode { Basic, Strategist, Speedrun }

public readonly struct ModeRules
{
    readonly RunMode mode;
    public ModeRules(RunMode mode) { this.mode=mode; }
    public bool Guided => mode==RunMode.Strategist;
    public bool Timed => mode==RunMode.Speedrun;
    public bool Modifiers => mode==RunMode.Basic;
    public const int WindowPay=60;
    public const int DaySeconds=720;

    public bool CanBuy(Product item) => Modifiers || (uint)item<3 || item==Product.Gift;

    // These are separate courses. Always show the actual seed with the time.
    static readonly int[] Seeds={1701,2683,4099};
    public static int Courses => Seeds.Length;
    public static int Seed(int course) => Seeds[course];
    public static int Course(int seed) => Array.IndexOf(Seeds,seed);
    public static string TimeText(double seconds)
    {
        long ticks=(long)Math.Round(seconds*100,MidpointRounding.AwayFromZero);
        return $"{ticks/6000:00}:{ticks/100%60:00}.{ticks%100:00}";
    }
}

public sealed partial class Household
{
    public RunMode Mode;
    public double Elapsed;
    [XmlIgnore] public ModeRules Rules => new ModeRules(Mode);
    [XmlIgnore] public bool Practice { get; internal set; }

    internal bool ValidMode(Checkpoint data)
    {
        if(Mode==RunMode.Basic) return Elapsed==0;
        if(data.Version<3 || (!Rules.Guided && !Rules.Timed) || ModeRules.Course(data.Seed)<0 ||
            data.DayLength!=ModeRules.DaySeconds || !(Elapsed>=0 && Elapsed<1e11) ||
            (!Rules.Timed && Elapsed!=0) || Case.Hostile>=0 || Horror.Busy ||
            Desk.PrivacyUntil!=0 || Cards.Seen!=0 || Cards.TableLuck!=0 ||
            Stock.Snake || Stock.WardEquipped || Stock.SmokedThisWeek!=0 ||
            data.Stats.DoseCooldown>0 || data.Stats.PauseDrain>0) return false;
        foreach(int duration in Cards.Remaining) if(duration!=0) return false;
        for(int i=3;i<7+Specialty.Count;i++)
            if(!Rules.CanBuy((Product)i) && Stock.InBag((Product)i)>0) return false;
        if(Stock.Orders.Exists(o=>!Rules.CanBuy(o.Product))) return false;
        if(Rules.Guided)
        {
            if(Desk.Attempts>1) return false;
            foreach(var mood in People.Standing) if(mood!=Disposition.Neutral) return false;
        }
        return true;
    }
}
