using System;

// Durable facts for scoring. Never infer past lows from the final HUD.
[Serializable]
public sealed class RunRecord
{
    public string Id="", Evidence="";
    public double LowHunger=100, LowThirst=100, LowSanity=100;
    public int Meals, CheapMeals, CheapDays, RentOnTime, CasesEscaped;
    public int SummonsDay, StandDownUntil, NewBadges;
    public bool CheapToday, CheapWeek, RentLate, Played, AllFriends, Lucky, HeardHim;
    public bool Warned, Arrested, Endurance, Day30Seen, Trial, PartialHistory, ManagerFriendly;

    public void Observe(Vitals v)
    {
        if(v==null) return;
        LowHunger=Math.Min(LowHunger,v.Hunger);
        LowThirst=Math.Min(LowThirst,v.Thirst);
        LowSanity=Math.Min(LowSanity,v.Sanity);
        if(v.Social>=100) AllFriends=true;
    }

    internal void Meal(Supply item)
    {
        Meals++;
        if(item!=Supply.Cheap) return;
        CheapMeals++;
        CheapToday=true;
        if(CheapDays>=6) CheapWeek=true;
    }

    internal void Dawn(int day,Household h,Vitals v)
    {
        Observe(v);
        CheapDays=CheapToday ? CheapDays+1 : 0;
        CheapToday=false;
        if(day%30==0)
        {
            if(h.PaidRentDay==day && h.Arrears==0) RentOnTime++;
            else RentLate=true;
        }
        ManagerFriendly|=h.FriendlyManager;
        if(!Arrested && h.Desk.Suspicion<90) ClearSummons();
    }

    public bool Pending => SummonsDay>0 && !Arrested;
    public bool LastChance => Pending && Warned;
    public bool Suspended(int day) => day<StandDownUntil;

    // Crossing 90 opens a case. Only a *later*, clearly warned risk can close it.
    internal void Risk(double amount,double total,int day,string source)
    {
        if(amount<=0 || total<90 || Arrested) return;
        if(LastChance)
        {
            Evidence+=" + "+source;
            Arrested=true;
        }
        else if(!Pending)
        {
            Evidence=source;
            SummonsDay=day;
        }
    }

    public void Respond(int day,bool standDown)
    {
        if(!Pending || Warned) return;
        Warned=true;
        if(standDown) StandDownUntil=day+3;
    }

    void ClearSummons()
    {
        SummonsDay=0;
        Warned=false;
        Evidence="";
    }

    public bool Valid(int day) => (uint)NewBadges<4096 && Id!=null && Id.Length<=80 && Evidence!=null &&
        LowHunger>=0 && LowHunger<=100 && LowThirst>=0 && LowThirst<=100 && LowSanity>=0 && LowSanity<=100 &&
        Meals>=0 && CheapMeals>=0 && CheapMeals<=Meals && CheapDays>=0 && CheapDays<=day &&
        RentOnTime>=0 && RentOnTime<=day/30 && CasesEscaped>=0 &&
        SummonsDay>=0 && SummonsDay<=day && StandDownUntil>=0 && StandDownUntil<=day+3 &&
        (!Warned || SummonsDay>0) && (!Arrested || Warned);
}

public sealed partial class Household
{
    public RunRecord Record = new RunRecord();
}

public enum Ending { Voluntary, Eviction, Arrest, Encounter, Case, Morning, Hundred, Visitor }

[Serializable]
public sealed class RunReport
{
    public string Id, Summary, Choice, Evidence, LastEvent;
    public int Day, Cash, Raw, Achieved;
    public RunMode Mode;
    public int Seed;
    public double Elapsed;
    public bool Ranked, Best;
    public string RaceLine => "Seed "+Seed+"   /   "+ModeRules.TimeText(Elapsed)+
        (Best?"   /   NEW BEST":Ranked?"   /   FINISHED":Outcome==Ending.Case?"   /   PRACTICE":"   /   UNFINISHED");
    public Ending Outcome;
    public string[] Lines;
    public bool Eligible, Trial;
    public int Total=>Math.Max(500,Math.Min(1500,Raw));
    public int Tier=>Rank(Total);
    public static int Rank(int points)=>points>=1500?4:points>=1250?3:points>=1000?2:points>=750?1:0;
    public static readonly string[] Ranks={"COMMON","UNCOMMON","RARE","VERY RARE","EPIC   /   SSS"};
    public static readonly string[] Titles={
        "LAST ENTRY","EVICTED","ARRESTED","THE EMPTY FLAT","CASE CLOSED","THE FIRST BUS","DAY 100","A SECOND MORNING"
    };
    public static readonly string[] Epilogues={
        "You close the notebook. The last line stays blank.",
        "The key no longer fits. An envelope waits on the mat.",
        "The district clerk lays the two records side by side. Someone takes your keys.",
        "A light burns behind the curtains. Nobody answers the bell.",
        "You slip your statement under the office door. The street is open.",
        "The driver punches your ticket. You take a seat by the window.",
        "A hundred mornings. For once the landing smells of fresh paint.",
        "You carry the lamp to the lobby. The chair is empty, the bulb still warm."
    };
    public static RunReport Build(RunState run,Ending outcome)
    {
        var h=run.Home;
        var v=run.Stats;
        var r=h.Record;
        r.Observe(v);
        int day=run.Clock.Day, cash=h.Cash, angry=0;
        for(int i=0;i<BuildingLife.Adults;i++) if(h.People.Standing[i]==Disposition.Angry) angry++;
        var result=new RunReport {
            Id=r.Id,Outcome=outcome,Day=day,Cash=cash,Trial=r.Trial,
            Mode=h.Mode,Seed=run.Seed,Elapsed=h.Elapsed,
            Summary=$"Day {day}    /    ${cash}    /    Social {v.Social:0.#}    /    Suspicion {h.Desk.Suspicion:0.#}",
            Evidence=h.Case.Solved ? h.Case.Outcome :
                $"Open case. {(h.Case.NoticeDay>0?1:0)+(h.Case.StatementDay>0?1:0)} of 2 sources. {h.Case.Mistakes} mistaken reports.",
            Choice=$"{r.Meals} meals   /   {h.Stock.CareDays} feeds   /   {r.CasesEscaped} encounters cleared   /   {h.Stock.WardsUsed} wards used",
            LastEvent=outcome==Ending.Arrest ? "District evidence / "+r.Evidence :
                outcome==Ending.Eviction ? $"Rent unpaid / ${h.Arrears}" :
                outcome==Ending.Encounter ? h.Horror.Last : r.HeardHim ? "You stayed for the last question." : h.Horror.Last,
            Eligible=!r.Trial && (h.Rules.Timed ? outcome==Ending.Case && h.Case.Solved && !h.Practice :
                day>=7 || h.Case.Solved)
        };
        var rows=new System.Collections.Generic.List<string>();
        void Add(string reason,int amount)
        {
            result.Raw+=amount;
            rows.Add($"{amount:+0;-0;0}    {reason}");
        }
        Add("Starting score",1000);
        if(r.LowHunger<10) Add("Hunger below 10",-50);
        if(r.LowThirst<10) Add("Thirst below 10",-50);
        if(r.LowSanity<=5) Add("Base sanity at 5 or below",-50);
        if(v.Social<20) Add("Finished below 20 social",-50);
        if(!h.Case.Solved) Add("Pass mystery unresolved",-50);
        if(outcome==Ending.Arrest) Add("Arrest",-25);
        if(outcome==Ending.Encounter) Add("Fatal encounter",-50);
        if(cash<500) Add("Finished below $500",-50);
        if(day<7) Add("Finished before Day 7",-50);
        if(r.CheapWeek) Add("Cheap food seven days running",-25);
        if(angry>1) Add("Multiple angry neighbours",-50);
        if(!r.PartialHistory && r.LowHunger>=50) Add("Hunger always at least 50",50);
        if(!r.PartialHistory && r.LowThirst>=50) Add("Thirst always at least 50",50);
        if(v.Social>75) Add("Finished above 75 social",50);
        if(cash>10000) Add("Savings above $10,000",100);
        else if(cash>3000) Add("Savings above $3,000",50);
        if(day>30) Add("Survived beyond Day 30",100);
        if(r.RentOnTime>0 && !r.RentLate) Add("All rent paid on time",50);
        if(angry==0) Add("No angry neighbours",50);
        if(r.Played) Add("Played a minigame",50);
        if(!r.PartialHistory && r.Meals>0 && r.CheapMeals==0) Add("Only healthy meals",50);
        if(r.PartialHistory) Add("Earlier daily history unavailable",0);
        result.Lines=rows.ToArray();
        return result;
    }
}
