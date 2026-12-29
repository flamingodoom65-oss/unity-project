using TMPro;
using UnityEngine;
using static SurvivalHud;

public sealed partial class SessionMenu
{
    TMP_Text timer;
    long lastTenth=-1;
    ModeRules Rules => Run.Home.Rules;

    void BuildTimer()
    {
        if(!Rules.Timed) return;
        var plate=Box(transform,"Pass timer",0,-39,362,54,Ink);
        plate.rectTransform.anchorMin=plate.rectTransform.anchorMax=new Vector2(.5f,1);
        hud.Art.Corners(plate.rectTransform,22);
        timer=hud.Label(plate.transform,"",0,0,338,TextAlignmentOptions.Center);
        timer.color=FocusColor;
        UpdateTimer();
    }

    void UpdateTimer()
    {
        if(!timer) return;
        long tick=(long)(Run.Home.Elapsed*10);
        if(tick==lastTenth) return;
        lastTenth=tick;
        string category=Run.Home.Practice || Record.Trial ? "PRACTICE" : "PASS";
        timer.text=$"{category}   /   {Run.Seed}   /   {ModeRules.TimeText(Run.Home.Elapsed)}";
    }

    void NewRunPrompt() => ChooseMode(RunMode.Basic,0);

    void ChooseMode(RunMode mode,int course)
    {
        var root=Page("NEW RUN",662,694);
        for(int i=0;i<3;i++)
        {
            var option=(RunMode)i;
            string name=option.ToString().ToUpperInvariant();
            var label=ButtonAt(root,option==mode?"[ "+name+" ]":name,(i-1)*206,184,196,()=>ChooseMode(option,course));
            if(option==mode) label.color=FocusColor;
        }
        var rules=new ModeRules(mode);
        Paragraph(rules.Guided ?
            "The manager is named. Residents stay neutral.\nMatch the permit to the postal seal in your notebook.\nOne Night Windows attempt per day. A match pays $60." :
            rules.Timed ? "Solve the pass case. The clock stops at a correct report.\nStart at the Floor 1 notice. Collect both sources and\nlisten to dispatch on Floor 4 from Day 3." :
            "A new cast of roles and a fresh observer case.\nTake a shift, play the tables or risk Night Windows.\nOne disturbance at a time. Rent is due every 30 days.",
            95,true,93);
        if(rules.Modifiers)
        {
            Line("Random seed   /   Standard campaign",3);
            Paragraph("Sleep to save. Reach Day 100 for Endurance\nor find an ending at the street door.",-67);
        }
        else
        {
            int seed=ModeRules.Seed(course);
            double best=Book.BestTimes[course];
            Line($"Seed   {seed}"+(rules.Timed ? "     /     Best   "+(best>0?ModeRules.TimeText(best):"--:--.--") : "     /     Fixed schedule"),6,true);
            void Step(int n)=>ChooseMode(mode,(course+n+ModeRules.Courses)%ModeRules.Courses);
            StepAt(root,"-",-254,6,56,()=>Step(-1));
            StepAt(root,"+",254,6,56,()=>Step(1));
            Paragraph("No dice, Tarot, disturbances or special items.\n"+(rules.Timed ?
                "Menus and loading pause time. Reloads are practice." :
                "Trust still counts. Safe jobs remain available."),-68,false,76);
        }
        Paragraph(finalNight?"Your collection and best times carry over.":
            "Starting ends your current attempt without a reward.\nYour last sleep checkpoint stays until you save again.",-171,true,80);
        ButtonAt(root,"BACK",-136,-258,254,()=>{ if(finalNight) Lobby();else Show(options); });
        ButtonAt(root,"BEGIN",136,-258,254,()=>{ SaveSettings();session.NewTenancy(mode,course); });
    }
}
