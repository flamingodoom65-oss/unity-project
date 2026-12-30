using UnityEngine;
using static SurvivalHud;

public sealed partial class SessionMenu
{
    bool requiredChoice;
    RunReport ended;

    bool CheckProgress()
    {
        if(Record.Arrested) { End(Ending.Arrest); return true; }
        if(Run.Home.Evicted) { End(Ending.Eviction); return true; }
        if(Book.Remember(Run)) session.SaveCollection();
        if(Run.Paused) return false;
        if(Record.Pending && !Record.Warned) { District();return true; }
        if(Day>=100 && !Record.Endurance) { Milestone(true);return true; }
        if(Day>=30 && !Record.Day30Seen && !Run.Home.NeedsNotice(Day) && Run.Home.Arrears==0)
        { Milestone(false);return true; }
        return false;
    }

    void District()
    {
        requiredChoice=true;
        var root=Page("DISTRICT SUMMONS",610,668);
        Line($"Day {Record.SummonsDay}     /     Suspicion {Work.Suspicion:0.#}     /     {Record.Evidence}",177,true);
        Paragraph("The office has your first record. At 90 or above,\nadding more suspicion will lead to arrest.",103,true,86);
        Paragraph("Skip Night Windows for a full day to lower suspicion.\nBelow 90 the case closes. Ordinary shifts stay open.",9,false,76);
        Paragraph($"Stand down to block risky actions until Day {Day+3}.\nOr keep the desk open and take days off yourself.",-74,false,76);
        ButtonAt(root,"STAND DOWN",0,-163,440,()=>Respond(true));
        ButtonAt(root,"KEEP DESK OPEN   /   ACKNOWLEDGE",0,-226,440,()=>Respond(false));
        void Respond(bool stop)
        {
            Record.Respond(Day,stop);
            requiredChoice=false;
            Resume();
        }
    }

    void Milestone(bool hundred)
    {
        requiredChoice=true;
        var root=Page(hundred?"DAY 100":"DAY 30",570,648);
        Cut(root,(int)Card.Sun,0,110,10,FocusColor);
        Paragraph(hundred?"The noticeboard has run out of dates.\nYou can close the book here or continue in Endurance.":
            "One month. You know the sound of every door on this landing.\nThe first rent is paid. A bus now stops by the front entrance.",10,true,84);
        Paragraph(hundred?"Finishing opens your debrief.\nContinuing keeps this run and its rewards together.":"Stay for Day 100 or use the street door on Floor 1 to leave.",-74);
        if(hundred) ButtonAt(root,"FINISH   /   REVIEW RUN",0,-143,394,()=>End(Ending.Hundred));
        ButtonAt(root,hundred?"CONTINUE IN ENDURANCE":"KEEP PLAYING",0,-211,394,()=>
        {
            Record.Endurance=hundred;
            Record.Day30Seen=true;
            requiredChoice=false;
            Resume();
        });
    }

    void Street()
    {
        var root=VisitPage("FRONT ENTRANCE",618,670);
        Line($"Day {Day}    /    The street beyond the glass",180,true);
        Paragraph(File.Solved?File.ClosingNote:File.Next(Day),105,false,85);
        if(File.Solved) ButtonAt(root,"LEAVE WITH THE SIGNED RECORD",0,17,458,()=>ConfirmEnd(Ending.Case,Street));
        else Line("Solve the pass mystery to file your statement here.",17);
        if(Day>=30 && Run.Home.Arrears==0) ButtonAt(root,"TAKE THE FIRST BUS",0,-44,458,()=>ConfirmEnd(Ending.Morning,Street));
        else Line("The first bus leaves on Day 30 with rent paid.",-44);
        ButtonAt(root,"THE MAN BY THE LIFT",0,-112,458,()=>Him(-1));
        if(Record.HeardHim) ButtonAt(root,"CARRY THE LAMP OUTSIDE",0,-170,458,()=>ConfirmEnd(Ending.Visitor,Street));
        ButtonAt(root,"RETURN   /   E OR ESC",0,-237,354,Resume);
    }

    static readonly string[] Voices={
        "You told me you were tired of waking up here.\nI kept a seat for you. Strange. I can't remember\nbringing a second chair.",
        "I know that look. The day seems too heavy to carry\nup the stairs. Last time you told me there were no stairs.",
        "We used to count the lights together when you couldn't\nface another morning. You said this lobby had windows."
    };

    void Him(int step)
    {
        var choices=new Choices();
        if(step<0)
        {
            choices.Add(("SIT WITH HIM",()=>Him(0)));
            choices.Add(("SKIP   /   BACK TO THE LOBBY",Street));
            Dialogue("By the lift",null,"THE LOBBY","Optional scene about hopelessness and feeling trapped.",
                "Leave whenever you like. You can return later.",choices,"The man by the lift");
            return;
        }
        string line=step==0?Voices[(Day-1)%Voices.Length]:
            step==1?"I held the door while you went for help. You came back with that lamp. Or was I the one who left?":
            step==2?"You remember the first morning as well? I was sure it was raining. There's dust in the gutter, though.":
            "We can wait here a little while. When you get up, take the lamp. Someone on the next landing might need the light.";
        if(step==0)
        {
            choices.Add(("WHO LEFT THE LIGHT ON?",()=>Him(1)));
            choices.Add(("WE HAVE MET BEFORE",()=>Him(2)));
        }
        else if(step<3) choices.Add(("I CAN ASK SOMEONE TO STAY",()=>Him(3)));
        else choices.Add(("TAKE THE LAMP AND RETURN",()=>
        {
            Record.HeardHim=true;
            if(Book.Remember(Run)) session.SaveCollection();
            Street();
        }));
        choices.Add((step<3?"SKIP   /   BACK TO THE LOBBY":"LEAVE THE LAMP",Street));
        Dialogue("The man by the lift",building ? building.ManByLift() : null,"REPLY",line.Replace("\n"," "),
            "You can leave at any time.",choices,"Lobby");
    }

    void RunMenu()
    {
        var root=Page("YOUR RUN",630,660);
        Line($"{Run.Home.Mode}    /    Day {Day}    /    Completed {Book.Completed.Count}    /    Unopened boxes {Book.Boxes.Count}",192,true);
        Paragraph(!session.CollectionSaved?"Profile save failed. Retry before quitting.":
            Record.Trial?"Developer test run. Rewards are disabled.":
            Record.LastChance?"Final district warning. Another risk will mean arrest.":
            Record.Suspended(Day)?$"Desk agreement through Day {Record.StandDownUntil-1}.":
            Rules.Timed ? $"Seed {Run.Seed}    /    {ModeRules.TimeText(Run.Home.Elapsed)}    /    "+(Run.Home.Practice?"Practice":"Timed")+"\n"+File.Next(Day) :
            Rules.Guided ? $"Seed {Run.Seed}    /    Manager {File.Manager}\n"+File.Next(Day) :
            "Use the street door on Floor 1 for story endings.",136);
        ButtonAt(root,"SCORE PREVIEW",0,74,436,()=>ScoreSheet(RunReport.Build(Run,Ending.Voluntary),0,RunMenu));
        ButtonAt(root,"COLLECTION",0,20,436,Collection);
        if(Book.Last!=null) ButtonAt(root,"REVIEW LAST RUN",0,-34,436,()=>Review(Book.Last,RunMenu));
        ButtonAt(root,"LOOP DETAILS   /   "+(Book.NoEchoes?"OFF":"ON"),0,-88,436,ToggleEchoes);
        ButtonAt(root,"END RUN",0,-151,436,()=>ConfirmEnd(Ending.Voluntary,RunMenu));
        ButtonAt(root,"BACK",0,-235,326,()=>Show(options));
    }

    void ToggleEchoes()
    {
        Book.NoEchoes=!Book.NoEchoes;
        session.SaveCollection();
        if(finalNight) Lobby(); else RunMenu();
    }

    void ConfirmEnd(Ending outcome,System.Action back)
    {
        var report=RunReport.Build(Run,outcome);
        var root=Page("END RUN",498,636);
        Line($"Day {Day}    /    Current score   {report.Total}",123,true);
        Paragraph("Ending opens the review. Your last sleep\ncheckpoint stays available. No repeat box claims.",50,false,80);
        Paragraph(Eligibility(report),-27,true);
        ButtonAt(root,"KEEP PLAYING",-132,-122,252,back.Invoke);
        ButtonAt(root,"END AND REVIEW",132,-122,252,()=>End(outcome));
        ButtonAt(root,"SCORE DETAILS",0,-184,373,()=>ScoreSheet(report,0,()=>ConfirmEnd(outcome,back)));
    }

    string Eligibility(RunReport report) => report.Trial?"Test run. Rewards disabled.":
        Book.Completed.Contains(report.Id)?"This run already has a final record.":
        report.Mode==RunMode.Speedrun?"Only a fresh, correctly filed case earns a time and box.":
        report.Eligible?"One cosmetic box available.":"One box at Day 7 or after solving the pass mystery.";

    void End(Ending outcome)
    {
        if(finalNight) return;
        finalNight=true;
        challenge=warningOpen=requiredChoice=false;
        patrol=null;
        Run.Home.Horror.Finish("The run ended.");
        Work.Abandon();
        ApplySpread();
        SetInventoryView(InventoryView.Closed);
        LeaveComputer();
        bool replay=Book.Completed.Contains(Record.Id);
        ended=Book.Finish(Run,outcome);
        if(!ended.Trial)
        {
            Book.Waiting=true;
            session.SaveCollection();
        }
        var root=Page(RunReport.Titles[(int)outcome],596,670);
        Cut(root,(int)(outcome==Ending.Hundred?Card.Sun:Card.Moon),0,113,11,FocusColor);
        Paragraph(Rules.Timed ? ended.RaceLine+"\n"+(File.Solved?File.Outcome:"The pass case is still open.") :
            RunReport.Epilogues[(int)outcome],8,true,84);
        Line(ended.Summary,-65);
        Paragraph(replay?"Previous finish retained. No second box.":ended.Eligible?"One box earned   /   "+RunReport.Ranks[ended.Tier]:ended.Trial?"Test run. Rewards disabled.":Rules.Timed?"No box or personal best for this attempt.":"No box. Reach Day 7 or solve the pass mystery.",-124);
        ButtonAt(root,"REVIEW RUN",0,-214,408,()=>Review(ended,Lobby));
    }

    void Lobby()
    {
        var root=Page("THE LANDING",654,680);
        Line(!Book.NoEchoes && Book.Completed.Count>0?"The lift is already here.":"The hall is quiet.",205,true);
        ButtonAt(root,"REVIEW RUN",-139,133,264,()=>Review(ended,Lobby));
        ButtonAt(root,$"COLLECTION   /   {Book.Boxes.Count} BOXES",139,133,264,Collection);
        ButtonAt(root,"NEW RUN",0,67,536,NewRunPrompt);
        if(file.Exists) ButtonAt(root,"LAST CHECKPOINT",0,10,536,()=>
        {
            var saved=file.Load(out bool backup);
            if(saved!=null) session.Wake(saved,backup?"Backup loaded":"Checkpoint loaded");
            else Line("Checkpoint unreadable.",-202,true);
        });
        ButtonAt(root,"SETTINGS",-139,-57,264,FinalSettings);
        ButtonAt(root,"LOOP DETAILS   /   "+(Book.NoEchoes?"OFF":"ON"),139,-57,264,ToggleEchoes);
        ButtonAt(root,"QUIT",0,-129,358,ConfirmQuit);
        if(!session.CollectionSaved) ButtonAt(root,"PROFILE UNSAVED   /   RETRY",0,-235,478,()=>{session.SaveCollection();Lobby();});
        else Line(session.Recovery!="" ? session.Recovery : "Your next morning starts only when you choose it.",-232);
    }

    void FinalSettings()
    {
        var root=Page("SETTINGS",634,602);
        var p=session.Profile;
        void Adjust(string name,string value,int y,System.Action<int> set)
        {
            Line(name+"    /    "+value,y);
            void Change(int n) { set(n);ApplySettings();p.Save();FinalSettings(); }
            StepAt(root,"-",-211,y,48,()=>Change(-1));
            StepAt(root,"+",211,y,48,()=>Change(1));
        }
        Adjust("Volume",Mathf.RoundToInt(p.Volume*100)+"%",116,p.ChangeVolume);
        Adjust("Look",p.LookScale.ToString("0.##"),55,p.ChangeLook);
        Adjust("Field of view",p.FieldOfView.ToString(),-6,p.ChangeFov);
        Adjust("Distortion",p.Distortion+"%",-67,p.ChangeDistortion);
        ButtonAt(root,"CONTROLS",-127,-138,240,Controls);
        ButtonAt(root,"DISPLAY",127,-138,240,DisplayOptions);
        ButtonAt(root,"CREDITS",-127,-218,240,Credits);
        ButtonAt(root,"BACK",127,-218,240,Lobby);
    }

    void Review(RunReport report,System.Action back)
    {
        var root=Page("RUN REVIEW",656,704);
        Line(RunReport.Titles[(int)report.Outcome]+"    /    "+report.Summary,197,true).fontSize=16;
        Paragraph(report.Mode+"   /   "+report.Evidence,126,false,74);
        Paragraph(report.Mode==RunMode.Speedrun?report.RaceLine:report.Choice,62,true);
        Paragraph(report.LastEvent==""?"The landing was quiet.":report.LastEvent,-7,false,74);
        Line($"Raw {report.Raw}     /     Final {report.Total}     /     {RunReport.Ranks[report.Tier]}",-82,true);
        int awards=0;
        for(int i=0;i<CollectionBook.Badges.Length;i++) if((report.Achieved&(1<<i))!=0) awards++;
        Line((report.Eligible?"One box earned":"No box for this finish")+"    /    New achievements "+awards,-125);
        ButtonAt(root,"SCORE DETAILS",-141,-189,264,()=>ScoreSheet(report,0,()=>Review(report,back)));
        ButtonAt(root,"COLLECTION",141,-189,264,Collection);
        ButtonAt(root,finalNight?"THE LANDING":"BACK",0,-255,376,back.Invoke);
    }

    void ScoreSheet(RunReport r,int page,System.Action back)
    {
        var root=Page("SCORE DETAILS",664,690);
        int pages=(r.Lines.Length+7)/8;
        Line($"Raw  {r.Raw}    /    Capped  {r.Total}    /    {RunReport.Ranks[r.Tier]}",211,true);
        for(int i=0;i<8 && 8*page+i<r.Lines.Length;i++) Line(r.Lines[page*8+i],152-i*38);
        Line($"Range 500 to 1500     /     Page {page+1} of {pages}",-171,true);
        if(page>0) ButtonAt(root,"PREVIOUS",-197,-246,178,()=>ScoreSheet(r,page-1,back));
        if(page+1<pages) ButtonAt(root,"NEXT",197,-246,178,()=>ScoreSheet(r,page+1,back));
        ButtonAt(root,"BACK",0,-246,178,back.Invoke);
    }
}
