using UnityEngine;
using TMPro;
using static SurvivalHud;

public sealed partial class SessionMenu
{
    bool evictionShown;
    int checkedPost=-1;
    GameObject postAlert;
    double alertEnd;

    bool CheckTenancy()
    {
        if(Run.Home.Evicted)
        {
            if(!evictionShown)
            {
                evictionShown=true;
                var root=Page("EVICTED",490,616);
                Line($"Day {Run.Clock.Day}     /     Unpaid rent   ${Run.Home.Arrears}",120,true);
                Line("The final payment deadline passed.",66);
                Line(file.Exists ? "Your last sleep checkpoint is still available." : "No sleep checkpoint was made.",16);
                ButtonAt(root,"NEW RUN",0,-64,380,session.NewTenancy);
                ButtonAt(root,"QUIT",0,-157,380,()=>
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying=false;
#else
                    Application.Quit();
#endif
                });
            }
            return true;
        }
        if(postAlert)
        {
            bool visible=!Run.Paused && Run.Clock.ActiveSeconds<alertEnd;
            if(postAlert.activeSelf!=visible) postAlert.SetActive(visible);
        }
        if(Run.Paused) return false;
        int day=Run.Clock.Day;
        if(Run.Home.NeedsNotice(day))
        {
            Bill();
            return true;
        }
        int second=(int)Run.Clock.WorldSeconds;
        if(checkedPost==second) return false;
        checkedPost=second;
        foreach(var order in Run.Home.Stock.Orders)
        {
            if(order.Notified || !order.Arrived(Run.Clock.WorldSeconds)) continue;
            order.Notified=true;
            if(!postAlert)
            {
                var panel=Box(transform,"Post alert",0,166,456,54,Ink);
                postAlert=panel.gameObject;
                postAlert.transform.SetSiblingIndex(overlay.transform.GetSiblingIndex());
                hud.Label(panel.transform,"Delivery ready   /   Floor 1 mailboxes",0,0,430,TextAlignmentOptions.Center);
            }
            postAlert.SetActive(true);
            alertEnd=Run.Clock.ActiveSeconds+4;
        }
        return false;
    }

    void Bill(string notice="")
    {
        var home=Run.Home;
        int day=Run.Clock.Day;
        home.NoticeRead=day;
        bool late=home.Arrears>0;
        var root=VisitPage(late?"RENT OVERDUE":"RENT",516,640);
        Line(home.RentNotice(day),135,true);
        Line($"Day {day}     /     Cash  ${home.Cash}     /     Rent  ${Household.Rent} every 30 days",85);
        string detail=late ? $"Pay before Day {home.EvictionDay} or you will be evicted." :
            home.PaidRentDay==day ? "Payment recorded in your ledger." : "Automatic payment at the start of the due day.";
        Line(detail,39,late);
        Line(home.GraceDay>0 ? $"One-time extension granted on Day {home.GraceDay}." :
            home.FriendlyManager ? $"Manager {home.Case.Manager} grants two extra days once." :
            $"Manager {home.Case.Manager}   /   Trust {home.Jobs.ManagerTrust} of 25   /   Complete jobs.",-7);
        Line(notice,-51,true);
        if(late) ButtonAt(root,$"PAY   /   ${home.Arrears}",0,-104,332,()=>
            Bill(home.PayRent(day)?"Paid. You can stay.":"Not enough cash. Try the jobs board."));
        ButtonAt(root,"CLOSE   /   E OR ESC",0,-183,362,Resume);
    }
}
