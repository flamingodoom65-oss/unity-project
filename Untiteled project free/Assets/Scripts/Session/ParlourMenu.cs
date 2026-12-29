using System;
using TMPro;
using UnityEngine;
using static SurvivalHud;

public sealed partial class SessionMenu
{
    Fortune Cards => Run.Home.Cards;
    Fortune.Spread pending;
    Resident confidant=Resident.Mara;
    int stake=10;

    // Silhouettes on a seven-column woodcut grid. Each byte describes a row.
    static readonly byte[][] Cuts={
        new byte[]{127,8,28,42,8,28,8,20,20}, new byte[]{8,62,73,73,107,8,8,8,62},
        new byte[]{8,42,28,127,28,42,8,28,62}, new byte[]{8,73,107,127,62,28,8,28,62},
        new byte[]{28,34,65,93,85,93,65,34,28}, new byte[]{8,107,93,65,127,62,8,28,62},
        new byte[]{28,42,73,73,127,73,73,42,28}, new byte[]{65,99,54,28,107,62,20,8,8},
        new byte[]{8,42,28,54,119,54,28,42,8}, new byte[]{12,24,48,48,48,48,48,24,12},
        new byte[]{62,65,65,107,107,65,34,62,42}, new byte[]{9,75,127,62,54,62,54,62,127},
        new byte[]{8,8,28,127,62,28,54,34,65}, new byte[]{127,34,20,8,8,8,20,34,127},
        new byte[]{34,85,73,8,28,42,8,28,20}
    };

    static void Cut(Transform paper,int index,int x,int y,int size,Color ink)
    {
        byte[] art=Cuts[index];
        for(int j=0;j<art.Length;j++)
            for(int i=0;i<7;i++)
                if ((art[j] & (1<<i))!=0)
                    Box(paper,"Ink",x+(i-3)*size,y+(4-j)*size,size,size,ink);
    }

    void Tarot()
    {
        var root=VisitPage("THE READING",624,690);
        Line($"Iris   /   Three different cards   /   $100   /   Cash ${Run.Home.Cash}",190,true);
        for (int i=-1;i<=1;i++)
        {
            var back=Box(root,"Back",i*114,87,96,134,new Color(.19f,.113f,.159f));
            hud.Art.Corners(back.rectTransform,28);
            Cut(back.transform,(int)Card.Star,0,0,6,FocusColor);
        }
        Line("If the Hermit turns up, whose company will you keep?",-19);
        StepAt(root,"-",-154,-67,50,()=>Select(-1));
        Line(Cards.Active(Card.Hermit)?Cards.Friend.ToString():confidant.ToString(),-67,true);
        StepAt(root,"+",154,-67,50,()=>Select(1));
        string why=Cards.LastReading==Day?"One reading per day. Come back tomorrow.":
            Run.Home.Horror.Busy?"Let the disturbance pass first.":Run.Home.Cash<Fortune.Price?
            "You need $100.":"The Fool can turn a card. See the change before it takes effect.";
        Paragraph(why,-134,true);
        if (Cards.LastReading!=Day && !Run.Home.Horror.Busy && Run.Home.Cash>=Fortune.Price)
            ButtonAt(root,"PAY $100 AND DRAW",0,-192,386,()=>
            {
                if (pending!=null) return;
                pending=Cards.Deal(Run,confidant);
                if (pending==null) { Tarot(); return; }
                Cue(Station.Tarot);
                Reveal();
            });
        ButtonAt(root,"CARD ALBUM",-148,-251,276,()=>Album(0,true));
        ButtonAt(root,"LEAVE   /   E",148,-251,276,Resume);
        void Select(int step)
        {
            confidant=(Resident)(((int)confidant+step+BuildingLife.Adults)%BuildingLife.Adults);
            Tarot();
        }
    }

    void Reveal()
    {
        var root=VisitPage("THREE CARDS",624,712);
        Line("Leaving accepts all three cards",187,true);
        for (int i=0;i<3;i++)
        {
            int id=(int)pending.Draw[i];
            var paper=Box(root,"Arcana",214*(i-1),20,199,282,new Color(.78f,.672f,.493f));
            hud.Art.Corners(paper.rectTransform,29);
            Cut(paper.transform,id,0,75,8,Fortune.Harmful((Card)id)?RedPen:Pen);
            var title=hud.Label(paper.transform,Fortune.Names[id],0,18,183,TextAlignmentOptions.Center);
            title.color=Pen;
            title.fontSizeMin=13;title.fontSizeMax=16;title.enableAutoSizing=true;
            int days=Fortune.Duration((Card)id);
            string text=Fortune.Face[id]+(days>0?$"\n{days} days":"");
            var body=hud.Label(paper.transform,text,0,-58,171,TextAlignmentOptions.Center);
            body.rectTransform.sizeDelta=new Vector2(171,108);
            body.color=Pen;
            body.fontSizeMin=12;body.fontSizeMax=15;body.enableAutoSizing=true;
        }
        Paragraph(pending.Change==""?"The cards stand as drawn.":pending.Change,-169,true,69);
        ButtonAt(root,"ACCEPT THE READING",0,-245,392,()=>
        {
            ApplySpread();
            Truth(true);
        });
    }

    void ApplySpread()
    {
        if(pending==null) return;
        Cards.Apply(Run,pending);
        pending=null;
    }

    void Album(int page,bool atTable)
    {
        var root=VisitPage("CARD ALBUM",622,678);
        Line($"Page {page+1} of 5   /   Recorded cards   /   Bad luck {Cards.Luck} of 15",189,true);
        for(int i=0;i<3;i++)
        {
            int id=3*page+i,y=113-i*112;
            Card card=(Card)id;
            bool known=(Cards.Seen&(1<<id))!=0;
            Cut(root,known?id:(int)Card.Star,-246,y,7,known?FocusColor:new Color(.29f,.22f,.19f));
            int left=Cards.Remaining[id];
            string state=left>0?$"   /   {left} days left":"";
            var title=hud.Label(root,known?Fortune.Names[id]+state:"Unturned",46,y+27,460,TextAlignmentOptions.Center);
            title.color=FocusColor;
            var body=hud.Label(root,known?Fortune.Text[id]:"",46,y-17,454,TextAlignmentOptions.Center);
            body.rectTransform.sizeDelta=new Vector2(454,58);
            body.fontSizeMin=14;body.fontSizeMax=16;body.enableAutoSizing=true;
        }
        ButtonAt(root,"PREVIOUS",-197,-243,174,()=>Album((page+4)%5,atTable));
        ButtonAt(root,"BACK",0,-243,174,()=>{ if(atTable) Tarot(); else Truth(false); });
        ButtonAt(root,"NEXT",197,-243,174,()=>Album((page+1)%5,atTable));
    }

    void Truth(bool reading)
    {
        var root=VisitPage(reading?"READING":"STATUS",638,696);
        var v=Run.Stats;
        Line($"Base sanity {v.Sanity:0.#}    /    Effective {v.EffectiveSanity:0.#}    /    Fright {v.Fright:0.#}",202,true);
        Line($"Hunger {v.Hunger:0.#}    /    Thirst {v.Thirst:0.#}    /    Cash ${Run.Home.Cash}    /    Social {v.Social:0.#}",165);
        if(!Rules.Modifiers)
        {
            Line($"{Run.Home.Mode}    /    Seed {Run.Seed}",94,true);
            Paragraph(Rules.Guided ? "Manager   /   "+File.Manager+"\nCompare the two records on the notebook board." :
                ModeRules.TimeText(Run.Home.Elapsed)+(Record.Trial || Run.Home.Practice?"   /   Practice":"   /   File a correct report"),26);
            Line($"Pass sources    {(File.NoticeDay>0?1:0)+(File.StatementDay>0?1:0)} / 2    /    Dispatch    "+(File.DispatchDay>0?"Heard":"Missing"),-64);
            Paragraph(File.Next(Day),-132,true);
            ButtonAt(root,"CLOSE",0,-239,380,Resume);
            return;
        }
        string list="";
        for(int i=0;i<Fortune.Count;i++)
            if(Cards.Remaining[i]>0)
                list+=Fortune.Names[i]+" "+Cards.Remaining[i]+"d   ";
        if (v.Calm>0) list+=$"Calm +{v.Calm:0.#}   ";
        if (Cards.Active(Card.Hermit)) list+="Company / "+Cards.Friend+"   ";
        if (Cards.Active(Card.Judgment)) list+=Cards.Curse==Omen.Gamma ?
            "Gamma / prices +5%" : "TheCook / restoration -10%";
        Paragraph(list==""?"No lasting card effects.":list,92,true,98);
        Paragraph(Cards.Reading==""?"No readings yet.":Cards.Reading+"\n"+Cards.Hint,4);
        var h=Run.Home.Horror;
        Paragraph(h.Busy?Disturbance():h.Last==""?"The building is quiet.":h.Last,-71,true,68);
        Line($"Pass sources   {(File.NoticeDay>0?1:0)+(File.StatementDay>0?1:0)}/2   /   Bad luck {Cards.Luck}   /   Star {Cards.Rescue}%",-126);
        if(h.Gamma || h.Cook || h.Current==Omen.TheShadow)
            ButtonAt(root,"CHECK THE RECORD   /   DISPEL",0,-182,470,()=>
            {
                h.Finish("Checked against the record.");
                Truth(false);
            });
        else if(h.Patrol)
            ButtonAt(root,"LEAVE THE PATROL",0,-182,430,Withdraw);
        else ButtonAt(root,"ENCOUNTER SETTINGS",0,-182,394,()=>Accessibility(false));
        ButtonAt(root,"CARD ALBUM",-147,-252,277,()=>Album(0,false));
        ButtonAt(root,"CLOSE",147,-252,277,Resume);
    }

    void Die(Transform root,int value,int x)
    {
        var bone=Box(root,"Die",x,69,99,99,new Color(.78f,.677f,.492f));
        void Pip(int col,int row)=>Box(bone.transform,"Pip",col*27,row*27,14,14,Pen);
        if(value%2==1) Pip(0,0);
        if(value>=2) { Pip(-1,1); Pip(1,-1); }
        if(value>=4) { Pip(-1,-1); Pip(1,1); }
        if(value==6) { Pip(-1,0); Pip(1,0); }
    }

    void Dice(Fortune.Throw? roll=null)
    {
        var root=VisitPage("HOUSE DICE",624,666);
        int cap=Cards.StakeCap(Run.Home.Cash);
        stake=Math.Max(Fortune.MinStake,Math.Min(stake,cap));
        Line($"Cash ${Run.Home.Cash}    /    Lost ${Cards.Lost} of $1000 today    /    Luck penalty {Cards.Luck}",188,true);
        Line("YOU                                  DARIUS",146);
        if (Run.Home.Horror.Gamma)
            Line($"Gamma / {HorrorRules.Inflation(Run.Home.Horror.Level)}% chance of a void slip. Full refund.",-26,true).fontSize=14;
        if (roll.HasValue && roll.Value.Player==0)
            Paragraph("Gamma / The slip has two numbers. Darius voids the game.\nYour stake was refunded. Neither die was rolled.",68,true,84);
        else if (roll.HasValue)
        {
            var r=roll.Value;
            Die(root,r.Player,-105);
            Die(root,r.House,105);
            Line(r.Amount==0?"Tie. Stake refunded.":r.Amount>0?$"You won ${r.Amount}.":$"You lost ${-r.Amount}.",0,true);
        }
        else Paragraph("One die each. Higher face wins the stake. Ties are refunded.\nLuck affects card rescues, never the faces.",68,true,84);
        if(cap>=Fortune.MinStake)
        {
            void Adjust(int change) { stake+=change; Dice(roll); }
            StepAt(root,"-",-144,-61,47,()=>Adjust(-5));
            StepAt(root,"+",144,-61,47,()=>Adjust(5));
            Line($"Stake  ${stake}",-61,true);
            ButtonAt(root,"MIN   $5",-194,-120,156,()=>Adjust(-1000));
            ButtonAt(root,"+  $50",0,-120,156,()=>Adjust(50));
            ButtonAt(root,$"MAX  ${cap}",194,-120,156,()=>Adjust(1000));
            ButtonAt(root,$"STAKE ${stake} AND ROLL",0,-183,400,()=>
            {
                var result=Cards.Roll(Run,stake);
                Cue(Station.Dice);
                Dice(result);
            });
        }
        else Line(Run.Home.Cash<5?"Minimum stake is $5.":"Daily table limit reached.",-98,true);
        ButtonAt(root,"LEAVE   /   E OR ESC",0,-245,360,Resume);
    }
}
