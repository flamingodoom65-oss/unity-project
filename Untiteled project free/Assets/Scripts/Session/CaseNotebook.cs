using UnityEngine;
using UnityEngine.Events;
using TMPro;

// The notebook stays open while changing sheets. Only leaving the desk closes it.
public sealed partial class SessionMenu
{
    void Memo(string text,int y,bool red=false,int height=52)
    {
        var note=hud.Label(notebookPage,text,0,y,416,TextAlignmentOptions.Center);
        note.rectTransform.sizeDelta=new Vector2(416,height);
        note.fontStyle=FontStyles.Bold|FontStyles.Italic;
        note.color=red ? RedPen : Pen;
        note.fontSizeMin=14;
        note.fontSizeMax=17;
        note.enableAutoSizing=true;
    }

    void Tabs(string left,UnityAction back,string right,UnityAction next)
    {
        ButtonAt(notebookPage,left,-111,-249,207,back);
        ButtonAt(notebookPage,right,111,-249,207,next);
    }

    void Directory()
    {
        Sheet("PEOPLE");
        Memo((Run.Home.Rules.Guided ? "Manager   "+File.Manager+"   /   " : "Trust     /     ")+"Social connection "+(int)Run.Stats.Social,196,true);
        for(int i=0;i<8;i++)
        {
            var who=(Resident)i;
            int y=151-38*i;
            Write(who.ToString(),-149,y,112,17,Pen,TextAlignmentOptions.Left);
            Write(People.Label(who),-13,y,144,16,Pen);
            Write(who==Resident.Luca?"With Elena":Run.Home.Reputation(who).ToString("+0;-0;0"),149,y,117,16,RedPen);
            Rule(y-18,FaintRule);
        }
        Memo(People.Objective,-175,true);
        Tabs("STATS",Notebook,"CASE FILE",CaseNotes);
    }

    void CaseNotes()
    {
        Sheet("CASE FILE");
        Memo(Run.Home.Rules.Guided ? "Building manager   /   "+File.Manager : "Who signed for the observer pass?",193,true);
        Memo(File.Solved?File.Outcome:File.Next(Day),142,File.Solved);
        Rule(107,FaintRule);
        ButtonAt(notebookPage,"OBSERVATIONS",-111,65,210,()=>Notes(false));
        ButtonAt(notebookPage,"IMPRESSIONS",111,65,210,()=>Notes(true));
        int count=(File.NoticeDay>0?1:0)+(File.StatementDay>0?1:0);
        ButtonAt(notebookPage,$"CONFIRMED SOURCES   /   {count} OF 2",0,3,431,Records);
        string label=File.Solved?"READ OUTCOME":File.CanFile(Day)?"FILE CONCLUSION":"REVIEW BOARD";
        ButtonAt(notebookPage,label,0,-59,431,BoardPage);
        Rule(-105,FaintRule);
        Memo(File.Office,-147,File.ReviewLevel>=2);
        Memo(File.ReadLevel!=File.ReviewLevel?"New district letter   /   Floor 1 mailboxes":
            $"Wrong reports   {File.Mistakes}    /    District mail on Floor 1",-194);
        Tabs("STATS",Notebook,"PEOPLE",Directory);
    }

    void Notes(bool impressions)
    {
        Sheet(impressions?"IMPRESSIONS":"SIGHTINGS");
        Memo(impressions?"Questions and ordinary explanations":"Last sighting or object inspected",194,true);
        for(int i=0;i<7;i++)
        {
            Resident who=(Resident)i;
            int day=File.SeenDay[i];
            string value;
            if(impressions) value=(File.Explained&(1<<i))!=0?"Explained":
                (File.Impressions&(1<<i))!=0?"Open question":"No question yet";
            else value=day>0?$"Day {day}   /   {File.Seen[i]:00}":(File.Objects&(1<<i))!=0?"Object only":"No record";
            int y=138-i*50;
            ButtonAt(notebookPage,who+"     /     "+value,0,y,397,()=>DetailPage(who,impressions));
        }
        Tabs("CASE FILE",CaseNotes,impressions?"SIGHTINGS":"IMPRESSIONS",()=>Notes(!impressions));
    }

    void DetailPage(Resident who,bool impressions)
    {
        Sheet(who.ToString().ToUpperInvariant());
        int i=(int)who,mask=1<<i;
        Memo("OBSERVATION",198,true);
        Memo(File.SeenDay[i]>0?$"Day {File.SeenDay[i]}   /   {File.Seen[i]:00}   /   "+BuildingLife.At(who,File.Seen[i]).Activity :
            "Talk to this resident to log a sighting.",155);
        if((File.Objects&mask)!=0) Memo(Neighbourhood.Detail(who),94);
        Rule(57,FaintRule);
        Memo("IMPRESSION",26,true);
        Memo((File.Impressions&mask)!=0?Neighbourhood.Detail(who)+" Could this matter?":"Ask about the building.",-30,false,68);
        Memo((File.Explained&mask)!=0?Neighbourhood.Explanation(who):"No explanation recorded.",-115,false,76);
        Memo("Personal impressions cannot confirm a case.",-191,true);
        Tabs("BACK",()=>Notes(impressions),"CASE FILE",CaseNotes);
    }

    void Records()
    {
        Sheet("RECORDS");
        Memo("01   /   Building register",197,true);
        Memo(File.NoticeDay>0?$"Day {File.NoticeDay}   /   {File.Pad} pad\n{File.Pair}":"Read the pass notice on Floor 1.",145);
        Rule(103,FaintRule);
        Memo("02   /   Postal witness",73,true);
        Memo(File.StatementDay>0?$"{File.Witness}   /   {File.Ink} seal   /   Day {File.StatementDay}\n{File.Signers}" :
            "Ask "+File.Witness+" from Day 2. A signed copy is at the mailboxes from Day 3.",18,false,67);
        Rule(-29,FaintRule);
        Memo("DISPATCH   /   Floor 4", -60,true);
        Memo(File.DispatchDay>0?"One observer. The sole signer held the pass.\nOutside desk means no resident agent.":
            "Check both sources, then listen at the call box from Day 3.",-126,false,84);
        Tabs("CASE FILE",CaseNotes,"BOARD",BoardPage);
    }

    void BoardPage()
    {
        Sheet("DEDUCTION");
        if(File.Solved)
        {
            Memo($"CLOSED   /   Day {File.ResolvedDay}",173,true);
            Memo(File.Outcome,100,false,74);
            Rule(36,FaintRule);
            Memo(File.ClosingNote,-28,false,112);
            Memo("The district investigation is separate. Life in the building continues.",-146,true,74);
        }
        else
        {
            Memo(File.NoticeDay==0?"Pass register missing":"Pad   /   "+File.Pair,189);
            Memo(File.StatementDay==0?"Postal seal missing":"Seal   /   "+File.Signers,139);
            Rule(101,FaintRule);
            Memo(Run.Home.Rules.Guided && File.CanFile(Day) ?
                "Count the matching records. Both must agree." : File.Next(Day),68,true);
            if(File.CanFile(Day))
            {
                for(int i=0;i<8;i++)
                {
                    int choice=i==7?CaseFile.Outside:i;
                    string entry=choice<0?"NO RESIDENT":CaseFile.Entry(choice).ToUpperInvariant();
                    if(Run.Home.Rules.Guided)
                        entry+="   "+((File.OnPermit(choice)?1:0)+(File.OnStatement(choice)?1:0))+"/2";
                    ButtonAt(notebookPage,entry,
                        i%2==0?-107:107,8-(i/2)*58,200,()=>ConfirmReport(choice));
                }
            }
            else Memo("A report needs two sources and the dispatch recording. You may leave the case open.",-80,false,90);
        }
        Tabs("RECORDS",Records,"CASE FILE",CaseNotes);
    }

    void ConfirmReport(int choice)
    {
        Sheet("REPORT");
        Memo("File a signed report?",185,true);
        Memo(choice<0?"The outside desk held the pass.\nNo resident was assigned.":CaseFile.Entry(choice)+" held the pass.",105);
        Rule(52,FaintRule);
        Memo("A wrong report costs 15 trust with "+(choice<0?"the manager":CaseFile.Entry(choice))+
            ". Try again tomorrow.",-9,true,85);
        Memo(Run.Home.Rules.Timed ? "A correct report stops the clock and ends this run." :
            "You can keep investigating without filing.",-114);
        Tabs("GO BACK",BoardPage,"CONFIRM",()=>{
            if(Run.Home.FileConclusion(choice,Day))
            {
                if(Run.Home.Rules.Timed) End(Ending.Case);
                else BoardPage();
            }
            else
            {
                Sheet("REJECTED");
                Memo("The records contradict my report.",149,true);
                Memo("Trust lost. The original evidence is still on file. I can try again tomorrow.",50,false,96);
                Tabs("RECORDS",Records,"CASE FILE",CaseNotes);
            }
        });
    }
}
