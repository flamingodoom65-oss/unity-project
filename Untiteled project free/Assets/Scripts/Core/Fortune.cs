using System;
using System.Collections.Generic;

public enum Card
{
    HangedMan, Justice, Judgment, Empress, Hermit, Emperor, Wheel, Devil,
    Sun, Moon, Death, Tower, Star, Temperance, Fool
}

[Serializable]
public sealed class Fortune
{
    public const int Price=100, Count=15, MinStake=5, Limit=1000;
    public static readonly string[] Names={
        "The Hanged Man","Justice","Judgment","The Empress","The Hermit",
        "The Emperor","Wheel of Fortune","The Devil","The Sun","The Moon",
        "Death","The Tower","The Star","Temperance","The Fool"
    };
    public static readonly string[] Text={
        "Effective sanity rises to 100. Extra calm\\nfades by one point per active minute.",
        "Major low-sanity effects stop.\\nYou may still hear knocks.",
        "One curse for three days. Prices rise 5%\\nor food and water restore 10% less.",
        "Thirst stops falling, even when sprinting.",
        "Only your chosen neighbour grants social gains.\\nYour isolation streak pauses.",
        "Completed work pays double.\\nRefunds and dice are unchanged.",
        "No new board suspicion. Three tries a day.\\nMaximum payout falls by $20.",
        "Effective sanity falls by 15.\\nBase sanity stays intact.",
        "A red scarf may appear.\\nCheck your other leads before reporting.",
        "Unsettling sounds gain ten points of event\\nweight. The number of rolls stays the same.",
        "Ten extra points of bad luck, up to 15.\\nThis weakens The Star.",
        "Hunger drains 50% faster.",
        "A chance to turn one harmful companion\\ncard into a helpful one.",
        "One free supply goes to your mailbox.\\nIt has no refund value.",
        "A one in five chance to replace a helpful\\ncompanion card with a harmful one."
    };
    static readonly int[] Days={0,3,3,7,2,3,7,3,0,3,3,2,0,0,0};
    public int[] Remaining=new int[Count];
    public int Seen, LastReading, SunDraws, RedDay, TableLuck, Lost, Won;
    public Resident Friend;
    public Omen Curse;
    public string Reading="", Hint="";
    public bool Active(Card c)=>Remaining[(int)c]>0;
    public int Luck=>Math.Min(15,TableLuck+(Active(Card.Death)?10:0));
    public int Rescue=>Math.Max(2,10-Luck);
    public int SunChance=>Math.Min(35,5+10*Math.Min(3,SunDraws));
    public int StakeCap(int cash)=>Math.Min(Math.Min(Limit-Lost,Limit-Won),Math.Min(cash,int.MaxValue-cash));
    public static readonly string[] Face={
        "Calm raises sanity\nto 100. Fades one\npoint per minute.",
        "Major low-sanity\neffects stop. Sounds\nmay continue.",
        "A curse follows.\nPrices +5% or\nrestoration -10%.",
        "No thirst drain,\neven when you\nsprint.",
        "One friend grants\nsocial gains.\nIsolation pauses.",
        "Double work pay.\nNo bonus on dice\nor refunds.",
        "No board risk.\nThree tries daily.\nPay cap -$20.",
        "Effective sanity\nfalls by 15. Base\nstays intact.",
        "Watch for red.\nAn impression,\nnever evidence.",
        "Unsettling sounds\ngain 10 points of\nevent weight.",
        "Bad luck +10.\nThe Star is less\nlikely to help.",
        "Hunger drains\n50% faster.",
        "Up to 10% chance\nto rescue one\nharmful draw.",
        "One free supply\nsent to your\nmailbox.",
        "20% chance to\nreplace a helpful\ncard with harm."
    };
    public static int Duration(Card c)=>Days[(int)c];
    public static bool Harmful(Card c)=>c==Card.Judgment || c==Card.Hermit ||
        c==Card.Devil || c==Card.Moon || c==Card.Death || c==Card.Tower;
    static bool Opposed(Card a,Card b) =>
        a==Card.Justice && (b==Card.Judgment || b==Card.Moon) ||
        a==Card.HangedMan && b==Card.Devil;

    public bool Eligible(Card c, Vitals v, IList<Card> spread)
    {
        if (Active(c) || c==Card.Devil && v.Calm>0 ||
            c==Card.HangedMan && (v.Calm>0 || v.EffectiveSanity>=100)) return false;
        for (int i=0;i<Count;i++)
        {
            Card other=(Card)i;
            if ((Active(other)||spread.Contains(other)) &&
                (c==other||Opposed(c,other)||Opposed(other,c))) return false;
        }
        return true;
    }

    // Shuffle only after payment. The preview owns this exact draw until it is resolved.
    public sealed class Spread
    {
        public readonly List<Card> Draw=new List<Card>();
        public string Change="";
        public readonly Resident Friend;
        internal readonly Fortune Owner;
        internal bool Applied;
        internal Spread(Fortune owner,Resident friend) { Owner=owner; Friend=friend; }
    }

    public Spread Deal(RunState run,Resident friend)
    {
        int day=run.Clock.Day;
        if (!run.Home.Rules.Modifiers || run.Home.Cards!=this || LastReading==day || !BuildingLife.Adult(friend) || run.Home.Horror.Busy ||
            run.Home.Evicted || !run.Home.Post(day,-Price,"Iris / three cards")) return null;
        LastReading=day;
        var spread=new Spread(this,friend);
        var deck=new List<Card>();
        for(int i=0;i<Count;i++) deck.Add((Card)i);
        for(int i=deck.Count-1;i>0;i--)
        {
            int j=run.Chance.Next()%(i+1);
            Card tmp=deck[i]; deck[i]=deck[j]; deck[j]=tmp;
        }
        foreach(var c in deck)
        {
            if (Eligible(c,run.Stats,spread.Draw)) spread.Draw.Add(c);
            if (spread.Draw.Count==3) break;
        }
        // Sun, Star, Temperance and Fool are always available.
        if (spread.Draw.Contains(Card.Fool) && run.Chance.Next()%100<20)
            Replace(spread,deck,run.Stats,true);
        if (spread.Draw.Contains(Card.Star) && run.Chance.Next()%100<Rescue)
            Replace(spread,deck,run.Stats,false);
        return spread;
    }

    void Replace(Spread s,List<Card> deck,Vitals v,bool fool)
    {
        int slot=s.Draw.FindIndex(c=>c!=Card.Star && c!=Card.Fool && Harmful(c)!=fool);
        if (slot<0) return;
        Card old=s.Draw[slot];
        s.Draw.RemoveAt(slot);
        int pick=deck.FindIndex(c=>c!=Card.Fool && c!=Card.Star && Harmful(c)==fool && Eligible(c,v,s.Draw));
        if (pick<0) { s.Draw.Insert(slot,old); return; }
        s.Draw.Insert(slot,deck[pick]);
        s.Change+=(fool?"Fool":"Star")+" / "+Names[(int)old]+" to "+Names[(int)deck[pick]]+". ";
    }

    public bool Apply(RunState run,Spread spread)
    {
        if (!run.Home.Rules.Modifiers || run.Home.Cards!=this || spread==null || spread.Owner!=this || spread.Applied || spread.Draw.Count!=3) return false;
        spread.Applied=true;
        run.Home.Record.Played=true;
        run.Home.Record.Lucky|=!spread.Draw.Exists(Harmful);
        Friend=Active(Card.Hermit)?Friend:spread.Friend;
        var lines=new List<string>();
        foreach(Card c in spread.Draw)
        {
            int i=(int)c;
            Seen|=1<<i;
            Remaining[i]=Days[i];
            lines.Add(Names[i]);
            switch(c)
            {
                case Card.HangedMan:
                    run.Stats.Fright=0;
                    run.Stats.Calm=100-run.Stats.EffectiveSanity;
                    break;
                case Card.Judgment: Curse=run.Chance.Next()%2==0?Omen.Gamma:Omen.TheCook; break;
                case Card.Sun:
                    bool red=run.Chance.Next()%100<SunChance && run.Home.Case.Assignment!=CaseFile.Outside;
                    SunDraws++;
                    RedDay=red?LastReading:0;
                    Hint=red?"Somebody wears red today. Look twice.":"Only red light on the stairs. No clear name.";
                    break;
                case Card.Temperance:
                    var product=(Product)(run.Chance.Next()%3);
                    run.Home.Stock.SendGift(product,run.Clock);
                    break;
            }
        }
        Reading=string.Join(" / ",lines);
        return true;
    }

    public void NextDay()
    {
        Lost=Won=0;
        RedDay=0;
        for (int i=0;i<Count;i++) if (Remaining[i]>0) Remaining[i]--;
        if (!Active(Card.Judgment)) Curse=Omen.None;
    }

    public bool Valid(int day)
    {
        if(Remaining==null || Remaining.Length!=Count || LastReading<0 || LastReading>day ||
            (uint)Seen>=(1<<Count) || SunDraws<0 || RedDay<0 || RedDay>day ||
            (uint)TableLuck>15 || (uint)Lost>Limit || (uint)Won>Limit ||
            !BuildingLife.Adult(Friend) || Reading==null || Hint==null) return false;
        if (Active(Card.Judgment) ? (Curse!=Omen.Gamma && Curse!=Omen.TheCook) : Curse!=Omen.None) return false;
        for (int i=0;i<Count;i++)
        {
            if ((uint)Remaining[i]>Days[i]) return false;
            for(int j=0;j<Count;j++)
                if(Remaining[i]>0 && Remaining[j]>0 && Opposed((Card)i,(Card)j)) return false;
        }
        return true;
    }

    public readonly struct Throw
    {
        public readonly int Player, House, Amount;
        public Throw(int player,int house,int stake)
        {
            Player=player; House=house; Amount=Math.Sign(player-house)*stake;
        }
    }

    public Throw? Roll(RunState run,int stake)
    {
        var home=run.Home;
        if (!home.Rules.Modifiers || home.Cards!=this || home.Evicted || stake<MinStake || stake>StakeCap(home.Cash)) return null;
        int day=run.Clock.Day;
        if(!home.Post(day,-stake,"Darius / stake")) return null;
        // An announced Gamma interruption returns the entire stake before either
        // die is thrown. Preserve the dice stream and the daily limits.
        if (home.Horror.Gamma && run.Events.Next()%100<HorrorRules.Inflation(home.Horror.Level))
        {
            home.Post(day,stake,"Darius / void slip");
            return new Throw(0,0,stake);
        }
        home.Record.Played=true;
        var result=new Throw(1+run.Chance.Next()%6,1+run.Chance.Next()%6,stake);
        if (result.Amount>=0)
            home.Post(day,stake+result.Amount,result.Amount==0?"Darius / tie refund":"Darius / winnings");
        Lost+=Math.Max(0,-result.Amount);
        Won+=Math.Max(0,result.Amount);
        TableLuck=Math.Max(0,Math.Min(15,TableLuck+(result.Amount<0?-3:3)));
        return result;
    }
}
