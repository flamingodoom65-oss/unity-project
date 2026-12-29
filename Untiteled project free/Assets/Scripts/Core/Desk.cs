using System;

// A fictional five-window light board. Each key changes that window and its neighbours.
public sealed class WindowBoard
{
    public int Target { get; }
    public int Lights { get; private set; }

    public WindowBoard(RunRandom random)
    {
        do
        {
            int moves = random.Next() % 31 + 1;
            for (int i = 0; i < 5; i++)
                if ((moves & (1 << i)) != 0) Press(i);
        } while (Lights == 0);
        Target = Lights;
        Lights = 0;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public void PreviewResult(bool match) => Lights = match ? Target : 0;
#endif

    public void Press(int window)
    {
        if (window < 0 || window >= 5) throw new ArgumentOutOfRangeException(nameof(window));
        int bit = 1 << window;
        Lights ^= (bit | (bit >> 1) | (bit << 1)) & 31;
    }
}

[Serializable]
public sealed class Desk
{
    public int Mastery, Attempts, PrivacyUntil;
    public double Suspicion;
    public bool JobDone;
    public const int JobPay = 16;
    public bool Specialist => Mastery >= 80;
    public bool Private(int day) => day < PrivacyUntil;
    public double NextRisk(int day) => (Attempts == 0 ? 5 : Attempts == 1 ? 10 : 20)
        * (Private(day) ? .5 : 1);
    public int RestDecay(int day) => (Mastery >= 50 ? 6 : 3) * (Private(day) ? 2 : 1);
    public string Warning => Suspicion >= 90 ? "CRITICAL   /   Stop playing. Take days off."
        : Suspicion >= 75 ? "FINAL WARNING   /   An investigation is closing in."
        : Suspicion >= 50 ? "INVESTIGATION   /   Your activity is under review."
        : Suspicion >= 25 ? "NOTICE   /   Unusual activity was reported."
        : "QUIET   /   No activity reports.";

    public bool CanPlay(Household home) => !home.Record.Arrested &&
        (!home.Rules.Guided || Attempts==0) && (!home.Cards.Active(Card.Wheel) || Attempts<3);

    internal void RaiseRisk(Household h,int day,double risk,string source)
    {
        Suspicion=Math.Min(100,Suspicion+risk);
        h.Case?.Review(Suspicion,day);
        h.Record.Risk(risk,Suspicion,day,source);
    }
    public double Risk(RunState run) => run.Home.Cards.Active(Card.Wheel) ? 0 : NextRisk(run.Clock.Day);
    public int MaxPay(Household home) => !home.Rules.Modifiers ? ModeRules.WindowPay : (Mastery==100?125:100)-(home.Cards.Active(Card.Wheel)?20:0);
    public int Rejection(Household home) => home.Horror.Gamma ? HorrorRules.Failure(home.Horror.Level) : 0;
    [NonSerialized] public bool Rejected;
    public void EndDay(int day)
    {
        Abandon();
        if (Attempts == 0) Suspicion = Math.Max(0, Suspicion - RestDecay(day));
        Attempts = 0;
        JobDone = false;
    }

    public bool BuyPrivacy(Household home, int day)
    {
        if (!home.Rules.Modifiers || !Specialist || Private(day) || home.Record.Suspended(day) || home.Record.Arrested || !home.Post(day,-120,"Privacy service")) return false;
        PrivacyUntil = day + 7;
        RaiseRisk(home,day,5,"Privacy subscription");
        return true;
    }

    public bool FinishJob(RunState run)
    {
        if (JobDone || !run.Home.Post(run.Clock.Day, run.Home.Earn(JobPay), "Parcel desk")) return false;
        JobDone = true;
        run.Home.Contact(run.Stats, "Parcel desk", false);
        return true;
    }

    // Charge on entry. Leaving, losing and re-opening can never undo an attempt.
    public WindowBoard Begin(RunState run)
    {
        if (!CanPlay(run.Home) || run.Home.Record.Suspended(run.Clock.Day)) return null;
        Rejected=false;
        RaiseRisk(run.Home,run.Clock.Day,Risk(run),"Night Windows");
        run.Home.Record.Played=true;
        Attempts++;
        return board = new WindowBoard(run.Work);
    }

    [NonSerialized] WindowBoard board;

    public void Abandon() => board = null;

    public int Submit(RunState run)
    {
        if (board == null) return 0;
        bool success = board.Target == board.Lights;
        board = null;
        if (!success) return 0;
        int rejection=Rejection(run.Home);
        Rejected=rejection>0 && run.Events.Next()%100<rejection;
        if (Rejected) return 0;
        int pay=ModeRules.WindowPay;
        if(run.Home.Rules.Modifiers)
        {
            pay=20+run.Work.Next()%(run.Home.Cards.Active(Card.Wheel)?61:81);
            if(Mastery==100) pay=pay*5/4;
            pay=run.Home.Earn(Math.Min(pay,MaxPay(run.Home)));
        }
        if (!run.Home.Post(run.Clock.Day, pay, "Window board")) return 0;
        Mastery = Math.Min(100, Mastery + 5);
        return pay;
    }

    public bool Valid() => Mastery >= 0 && Mastery <= 100 && Suspicion >= 0
        && Suspicion <= 100 && Attempts >= 0 && PrivacyUntil >= 0;
}
