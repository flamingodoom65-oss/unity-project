using System;

public enum Disposition { Neutral, Friendly, Angry }

[Serializable]
public sealed class Relationships
{
    // One bit per person for daily actions. Reputation stays in the original job save.
    public int Talked, Gifted, Helped, Pressed, Apologised;
    public Disposition[] Standing = new Disposition[8];
    public int Promise = -1, Due, Choice;

    public bool Chatted(Resident person) => (Talked & (1 << (int)person)) != 0;
    public bool Gave(Resident person) => (Gifted & (1 << (int)person)) != 0;
    public bool Avoids(Resident person) => BuildingLife.Adult(person) &&
        (Standing[(int)person] == Disposition.Angry || (Pressed & (1 << (int)person)) != 0);

    public string Label(Resident person)
    {
        if (person != Resident.Luca) return Standing[(int)person].ToString();
        return Standing[7] == Disposition.Friendly ? "Comfortable" : "Shy";
    }

    public static string Mood(Resident person,int day,int watch)
    {
        if (person == Resident.Luca) return watch < 3 ? "Curious" : "Playful";
        return ((day + (int)person * 3 + watch / 2) % 5) switch
        {
            0 => "Preoccupied", 1 => "Cheerful", 2 => "Quiet", 3 => "Tired", _ => "At ease"
        };
    }

    public int Floor => Promise < 0 ? 0 : 1 + (Promise + 2 * Choice) % 4;
    public string Objective => Promise < 0 ? "No promises outstanding" :
        $"{(Resident)Promise}   /   Floor {Floor} guide   /   by end of Day {Due}";

    internal bool Valid(int day, int[] trust, bool neutral)
    {
        if (Standing == null || Standing.Length != 8 || ((Talked|Gifted|Helped|Pressed|Apologised)&~255)!=0
            || ((Helped|Pressed|Apologised)&128)!=0 || Choice<0 || Choice>1 || Promise< -1 || Promise>=7
            || (Promise<0 ? Due!=0 : Due<day || Due>day+1 || (Helped & (1<<Promise))!=0)) return false;
        for(int i=0;i<8;i++)
            if (Standing[i]!=(neutral ? Disposition.Neutral : Resolve(Standing[i],trust[i])) || (i==7 && trust[i]<0)) return false;
        return true;
    }

    internal static Disposition Resolve(Disposition before, int rep)
    {
        if (rep >= 25 || (before == Disposition.Friendly && rep > 20)) return Disposition.Friendly;
        if (rep <= -25 || (before == Disposition.Angry && rep < -20)) return Disposition.Angry;
        return Disposition.Neutral;
    }
}

public sealed partial class Household
{
    public Relationships People = new Relationships();

    public int Reputation(Resident person) => Jobs.Trust[(int)person];

    internal void ChangeTrust(Resident who, int delta)
    {
        int i = (int)who;
        Jobs.Trust[i] = Math.Max(who==Resident.Luca ? 0 : -100, Math.Min(100,Jobs.Trust[i]+delta));
        People.Standing[i] = Rules.Guided ? Disposition.Neutral : Relationships.Resolve(People.Standing[i],Jobs.Trust[i]);
        Record.ManagerFriendly|=FriendlyManager;
    }

    internal void SocialContact(Resident who, Vitals stats)
    {
        HadContact = true;
        var standing = People.Standing[(int)who];
        if (standing!=Disposition.Angry) Contact(stats,who.ToString(),standing==Disposition.Friendly);
    }

    public bool Chat(Resident who, Vitals stats)
    {
        if (People.Chatted(who)) return false;
        People.Talked |= 1<<(int)who;
        SocialContact(who,stats);
        ChangeTrust(who,1);
        return true;
    }

    public int Give(Resident who, Product item)
    {
        if (People.Gave(who) || People.Avoids(who) || !Stock.HandOver(item)) return 0;
        People.Gifted |= 1<<(int)who;
        HadContact=true;
        int gain=Neighbourhood.Favourite(who)==item ? 10 : 5;
        ChangeTrust(who,gain);
        return gain;
    }

    public bool Press(Resident who)
    {
        if(!BuildingLife.Adult(who) || (People.Pressed & (1<<(int)who))!=0) return false;
        People.Pressed |= 1<<(int)who;
        ChangeTrust(who,-8);
        return true;
    }

    public bool Apologise(Resident who)
    {
        if(!BuildingLife.Adult(who) || Reputation(who)>=0 || (People.Apologised & (1<<(int)who))!=0)
            return false;
        People.Apologised |= 1<<(int)who;
        ChangeTrust(who,Math.Min(5,-Reputation(who)));
        return true;
    }

    public bool PromiseHelp(Resident who, int day)
    {
        if(!BuildingLife.Adult(who) || People.Avoids(who) || People.Promise>=0 ||
            (People.Helped & (1<<(int)who))!=0) return false;
        People.Promise=(int)who;
        People.Due=day+1;
        People.Choice=day%2;
        return true;
    }

    public bool FinishHelp(int floor, Vitals stats)
    {
        if(People.Promise<0 || People.Floor!=floor) return false;
        Resident who=(Resident)People.Promise;
        People.Helped |= 1<<People.Promise;
        People.Promise=-1;
        People.Due=0;
        ChangeTrust(who,8);
        SocialContact(who,stats);
        return true;
    }

    void NewSocialDay(int day)
    {
        People.Talked=People.Gifted=People.Helped=People.Pressed=People.Apologised=0;
        if(People.Promise<0 || day<=People.Due) return;
        ChangeTrust((Resident)People.Promise,-4);
        People.Promise=-1;
        People.Due=0;
    }
}

public sealed partial class Supplies
{
    internal bool HandOver(Product item)
    {
        if ((item!=Product.Water && item!=Product.Healthy && item!=Product.Gift) || InBag(item)==0)
            return false;
        Add(item,-1,false);
        OpenUnit(item);
        return true;
    }
}
