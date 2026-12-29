using TMPro;
using UnityEngine;
using static SurvivalHud;

public sealed partial class SessionMenu
{
    Desk Work => Run.Home.Desk;
    TMP_Text account;
    bool atComputer;
    int lastCash = -1, lastDay;
    double lastRisk = -1;

    void BuildAccount(Transform strip)
    {
        hud.Art.Stamp(strip, "Divider", 0, 8, 226, 16);
        hud.Art.Icon(strip, "Suspicion", -83, -19, 42);
        account = hud.Label(strip, "", 22, -19, 188, TextAlignmentOptions.Center);
        account.fontSize = 15;
        account.rectTransform.sizeDelta = new Vector2(188, 44);
    }

    void UpdateAccount()
    {
        int day = Run.Clock.Day;
        if (lastCash == Run.Home.Cash && lastRisk == Work.Suspicion && lastDay == day) return;
        lastCash = Run.Home.Cash;
        lastRisk = Work.Suspicion;
        lastDay = day;
        int left = Run.Home.NextRent - day;
        string due = Run.Home.Arrears > 0 ? $"\nRENT DUE  ${Run.Home.Arrears}"
            : left <= 7 ? $"\nRENT  $300  /  {left}d" : "";
        account.text = $"RISK  {lastRisk:0.#}    /    ${lastCash}{due}";
        account.color = lastRisk >= 75 || Run.Home.Arrears > 0 ? new Color(1,.49f,.36f) : FocusColor;
    }

    public void Computer()
    {
        // Back buttons also return here from the ledger, shop and work screens.
        if (!atComputer && sounds) sounds.ComputerPower(true);
        atComputer = true;
        Desktop("Choose a shift or play Night Windows.");
    }

    void LeaveComputer()
    {
        if (!atComputer) return;
        atComputer = false;
        Work.Abandon();
        if (sounds && isActiveAndEnabled) sounds.ComputerPower(false);
    }

    void Desktop(string message)
    {
        var root = Page("WORKSTATION", 594, 640);
        int day = Run.Clock.Day;
        Line($"Cash  ${Run.Home.Cash}      /      Mastery  {Work.Mastery}      /      Suspicion  {Work.Suspicion:0.#}",178,true);
        Line(Work.Warning,141).color = Work.Suspicion >= 50 ? new Color(1,.57f,.44f) : Color.white;
        Line(message,96,true);
        ButtonAt(root, Work.JobDone ? "PARCEL DESK   /   DONE TODAY" : $"PARCEL DESK   /   +${Run.Home.Earn(Desk.JobPay)}   /   SAFE",
            0,39,538,()=> { if (Work.JobDone) Desktop("Another shift opens tomorrow."); else Parcels(0); });
        ButtonAt(root, Run.Home.Rules.Guided && Work.Attempts>0 ? "NIGHT WINDOWS   /   DONE TODAY" : $"NIGHT WINDOWS   /   +{Work.Risk(Run):0.#} SUSPICION",
            0,-16,538,Briefing);
        Line($"Attempts today   {Work.Attempts}      /      A day off clears {Work.RestDecay(day)} suspicion.",-68);
        Line(Rules.Guided ? "One attempt per day. Fixed $60 payout." :
            Rules.Timed ? "Fixed $60 payout. No specialty items." :
            "50   Faster recovery      80   Shop      100   1.25x pay", -99).fontSize = 15;
        ButtonAt(root, "LEDGER",-137,-159,264,()=>Ledger(0));
        if(Run.Home.Rules.Modifiers) ButtonAt(root, Work.Specialist ? "SPECIALTY SHOP" : "SHOP   /   LOCKED",137,-159,264,Shop);
        else ButtonAt(root,"MODE RULES",137,-159,264,()=>Desktop("No specialty items, privacy or payout bonuses."));
        ButtonAt(root,"LOG OFF   /   E OR ESC",0,-235,538,Resume);
    }

    static readonly string[] Streets =
    {
        "Ash Court", "Dove Street", "Elm Gardens", "Juniper Row",
        "Lake Drive", "Rose Avenue", "Station Hill", "Willow Lane"
    };

    void Parcels(int index, bool retry = false)
    {
        var root = Page("PARCEL DESK   /   SORTING", 470, 560);
        int pick = (Run.Clock.Day * 3 + index * 5) % Streets.Length;
        Line($"Parcel  {index+1} / 3     +${Run.Home.Earn(Desk.JobPay)} for all three     No suspicion",113);
        Line("Sort by the first letter of the street name.",75);
        Line(Streets[pick],23,true).fontSize = 23;
        string[] bins = { "A - D", "E - K", "L - R", "S - Z" };
        for (int i=0; i<bins.Length; i++)
        {
            int bin = i;
            ButtonAt(root,bins[i],(i - 1.5f)*122,-44,112,()=>
            {
                if (bin != pick/2) Parcels(index,true);
                else if (index < 2) Parcels(index+1);
                else Desktop(Work.FinishJob(Run) ? $"Shift complete. +${Run.Home.Earn(Desk.JobPay)}   /   Contact made." : "Shift closed.");
            });
        }
        Line(retry ? "Wrong bin. Check the first letter and try again." : "One paid shift per day.",-105,true);
        ButtonAt(root,"BACK",0,-174,300,Computer);
    }

    void Briefing()
    {
        if (Record.Suspended(Day)) { Desktop($"Desk agreement until Day {Record.StandDownUntil}. Paid shifts are available."); return; }
        if (!Work.CanPlay(Run.Home)) { Desktop(Run.Home.Rules.Guided ? "Today's attempt is spent. Try tomorrow." : "Wheel of Fortune / three attempts used today."); return; }
        var root = Page("NIGHT WINDOWS",494,606);
        int day = Run.Clock.Day;
        Line("Light the windows to match the row of symbols.",124);
        Line("Each key flips its window and both neighbours.",88);
        Line("Take as many moves as you like. Submit once.",52);
        Line(!Rules.Modifiers ? "Match pays $60   /   No mastery bonus" :
            $"Win  ${Run.Home.Earn(Work.Mastery==100?25:20)} - ${Run.Home.Earn(Work.MaxPay(Run.Home))}   /   "+
            (Work.Mastery==100?"Mastery complete":"+5 mastery"),1,true);
        Line($"+{Work.Risk(Run):0.#} suspicion on start, even if you leave or lose.",-39);
        Line(Run.Home.Rules.Guided ? "Starting uses your one attempt today." : Work.Rejection(Run.Home)>0 ? $"Gamma / {Work.Rejection(Run.Home)}% rejection even on a match." :
            Run.Home.Cards.Active(Card.Wheel)?$"Wheel / {3-Work.Attempts} attempts left today.":Work.Warning,-99,true);
        ButtonAt(root,"BACK",-138,-180,258,Computer);
        ButtonAt(root,"START",138,-180,258,()=>RiskCheck(Work.Risk(Run),()=>
        {
            var board=Work.Begin(Run);
            if(Record.Arrested) End(Ending.Arrest);
            else if(board!=null) Board(board);
            else Computer();
        },Briefing));
    }

    void Board(WindowBoard board)
    {
        var root = Page("NIGHT WINDOWS   /   LIVE",584,616);
        Line("Match the top row. Each key also flips its neighbours.",136);
        for (int i=0;i<5;i++)
        {
            int key = i;
            int x = (i-2)*102;
            bool target = (board.Target & (1<<i)) != 0;
            var tile = Box(root,"Target",x,69,88,49,target ? FocusColor : new Color(.14f,.175f,.17f));
            var symbol = hud.Label(tile.transform,target ? "X" : "-",0,0,84,TextAlignmentOptions.Center);
            symbol.color = target ? Color.black : Color.white;
            symbol.fontSize = 22;
            bool on = (board.Lights & (1<<i)) != 0;
            var button = ButtonAt(root,on ? "X" : "-",x,4,88,() => { board.Press(key); Board(board); });
            button.color = on ? FocusColor : Color.white;
            button.fontSize = 22;
        }
        Line($"Suspicion   {Work.Suspicion:0.#} / 100      /      Attempt   {Work.Attempts}",-61,true);
        Line(Work.Warning,-109);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        ButtonAt(root,"TEST MATCH",-133,-244,249,()=> { Record.Trial=true; board.PreviewResult(true); Board(board); });
        ButtonAt(root,"TEST MISS",133,-244,249,()=> { Record.Trial=true; board.PreviewResult(false); Board(board); });
#endif
        ButtonAt(root,"FORFEIT",-133,-190,249,()=> { Work.Abandon(); Desktop("Attempt closed. No pay."); });
        ButtonAt(root,"SUBMIT",133,-190,249,()=>
        {
            int before = Work.Mastery;
            int pay = Work.Submit(Run);
            Desktop(Work.Rejected ? "Gamma rejected a match. $0 paid. Suspicion stays." : pay == 0 ? "Pattern missed. $0 earned. Suspicion stays."
                : $"Matched. +${pay}   /   +{Work.Mastery-before} mastery.");
        });
    }

    void Ledger(int offset)
    {
        var root = Page("LEDGER",558,600);
        var entries = Run.Home.Ledger;
        Line($"Opening cash  $150      /      Balance  ${Run.Home.Cash}",156,true);
        for (int i=0; i<6 && i+offset<entries.Count; i++)
        {
            var entry = entries[entries.Count - 1 - offset - i];
            Line($"Day {entry.Day:00}      {entry.Reason}      {entry.Amount:+$0;-$0;$0}",106-i*34);
        }
        if (entries.Count == 0) Line("No transactions yet.",33);
        Line(Run.Home.RentNotice(Run.Clock.Day),-125,true);
        if (offset > 0) ButtonAt(root,"NEWER",-171,-212,150,()=>Ledger(offset-6));
        ButtonAt(root,"BACK",0,-212,150,Computer);
        if (offset+6 < entries.Count) ButtonAt(root,"OLDER",171,-212,150,()=>Ledger(offset+6));
    }
}
