using System;
using TMPro;
using UnityEngine;
using static SurvivalHud;

public sealed partial class SessionMenu
{
    bool challenge, holding, noDeadline;
    DreamSequence dream;
    double left;
    TMP_Text countdown;
    int tickShown;
    static readonly string[] Signs={"MOON","STAR","EYE"};
    static readonly int[] Mark={(int)Card.Moon,(int)Card.Star,(int)Card.Sun};

    void SleepWarning()
    {
        warningOpen=true;
        var root=Page("SOMETHING STIRS",538,664);
        Paragraph(Horror.HighThreat && Bag.Protected?"HIGH THREAT / Your equipped ward can prevent one fatal failure.":Horror.HighThreat?"HIGH THREAT   /   Time running out or three wrong signs will end this run.":
            "Something dark is sitting where your feet should be.",121,true);
        Paragraph($"Repeat three signs. Click or use {GameInput.Signs}. Esc pauses.\nResolve the dream before sleeping and saving.",43);
        TimingButton(root,-35);
        ButtonAt(root,"FACE THE DREAM",0,-103,390,StartDream);
        ButtonAt(root,"STAY AWAKE   /   ESC",0,-197,390,Withdraw);
    }

    void StartDream()
    {
        warningOpen=holding=false;
        challenge=true;
        dream=new DreamSequence(Horror.Variant);
        noDeadline=session.Profile.Timing==0;
        left=HorrorRules.DreamTime*session.Profile.Timing;
        DrawDream();
    }

    void DrawDream()
    {
        var root=Page("AFTERIMAGE",620,644);
        tickShown=-1;
        countdown=Line("",188,true);
        Line(Horror.HighThreat && Bag.Protected?"Silver cross ready. One charge.":Horror.HighThreat?"Three misses or a timeout ends the run.":"Repeat the top row from left to right.",147);
        for(int i=0;i<3;i++)
        {
            int sign=i, goal=dream.Sequence[i], x=(i-1)*166;
            var frame=Box(root,"Seal",x,69,116,100,i<dream.Matched?new Color(.14f,.29f,.22f):Ink);
            hud.Art.Corners(frame.rectTransform,26);
            Cut(frame.transform,Mark[goal],0,9,6,FocusColor);
            hud.Label(frame.transform,i<dream.Matched?"MATCH":Signs[goal],0,-32,102,TextAlignmentOptions.Center).fontSize=14;
            Cut(root,Mark[i],x,-37,6,FocusColor);
            ButtonAt(root,GameInput.Name(GameInput.Sign(i))+"    "+Signs[i],x,-101,151,()=>ChooseSign(sign));
        }
        Line($"Matches {dream.Matched} of 3    /    Misses {dream.Mistakes} of 3",-158,true);
        ButtonAt(root,"HOLD   /   ESC",0,-230,350,()=>HoldPuzzle(true));
        TimerText();
    }

    void TimerText()
    {
        int now=(int)Math.Ceiling(left);
        if(tickShown==now) return;
        tickShown=now;
        countdown.text=(noDeadline?"Untimed":$"Wake in {now}s")+"   /   Click a sign or use "+GameInput.Signs;
    }

    void ChooseSign(int sign)
    {
        if(!challenge || holding || dream==null) return;
        dream.Press(sign);
        if(dream.Complete) Resolve("The three signs dissolve.");
        else if(dream.Mistakes==3) NightFailure("Three signs slipped away.");
        else DrawDream();
    }

    void HoldPuzzle(bool pause)
    {
        if(holding==pause) return;
        holding=pause;
        if(!pause) { DrawDream();return; }
        var root=Page("HOLD",476,590);
        Line("The countdown is suspended.",98,true);
        ButtonAt(root,"CONTINUE   /   ESC",0,26,364,()=>HoldPuzzle(false));
        ButtonAt(root,"CONTINUE UNTIMED",0,-38,364,()=>{noDeadline=true;HoldPuzzle(false);});
        ButtonAt(root,"WAKE UP SAFELY",0,-136,364,Withdraw);
    }

    void PuzzleInput()
    {
        if(GameInput.PausePressed) { HoldPuzzle(!holding);return; }
        if(holding) return;
        if(!noDeadline && (left-=Time.unscaledDeltaTime)<=0) { NightFailure("The last sign went out.");return; }
        TimerText();
        if(GameInput.Pressed(GameInput.Sign(0))) ChooseSign(0);
        else if(GameInput.Pressed(GameInput.Sign(1))) ChooseSign(1);
        else if(GameInput.Pressed(GameInput.Sign(2))) ChooseSign(2);
    }

    static readonly string[] Things={"WINDOW","LAMP","CLOCK","BOOKS","CUP","RUG"};
    static readonly Color BrassInk=new Color(.8f,.59f,.31f), RustInk=new Color(.53f,.22f,.13f);

    // Fixed camera and illumination. Only the six named props can differ.
    static void RoomPrint(Transform root,int offset,int changes)
    {
        var paper=Box(root,"Flat",offset,74,292,174,new Color(.53f,.447f,.335f));
        var parent=paper.transform;
        bool Alter(int i)=>(changes&(1<<i))!=0;
        void Rect(int x,int y,int w,int h,Color c)=>Box(parent,"Print",x,y,w,h,c);
        Rect(0,-53,292,67,new Color(.227f,.171f,.14f));
        Rect(0,-19,292,6,Ink);
        Rect(-87,29,79,79,Pen);
        Rect(-87,29,69,69,new Color(.27f,.33f,.34f));
        Rect(-87,29,4,69,Pen);
        if(!Alter(0)) Rect(-87,29,69,4,Pen);
        Rect(0,67,3,40,Ink);
        Rect(0,37,48,20,Alter(1)?RustInk:BrassInk);
        Rect(0,25,12,5,Alter(1)?Pen:FocusColor);
        Rect(90,44,55,55,Pen);
        Rect(90,44,45,45,new Color(.75f,.685f,.52f));
        Rect(90,52,4,20,Ink);
        Rect(Alter(2)?82:98,44,19,4,Ink);
        Rect(1,-13,170,11,Pen);
        Rect(-71,-34,11,38,Pen);
        Rect(72,-34,11,38,Pen);
        for(int i=0;i<(Alter(3)?1:3);i++) Rect(-49+i*3,-4+i*8,50,7,i==1?Ink:RustInk);
        Rect(42,1,18,19,FocusColor);
        Rect(Alter(4)?29:55,1,8,11,FocusColor);
        Rect(0,-66,207,30,RustInk);
        Rect(0,-66,190,20,BrassInk);
        Rect(0,-66,179,14,RustInk);
        for(int i=-1;i<=1;i++) Rect(i*53,-66,Alter(5)?24:9,8,FocusColor);
    }

    void RoomPage(FalseRoom puzzle,string reply="Find three changes. Compare the left room to the right.")
    {
        warningOpen=true;
        var root=Page("A SECOND KEY",650,704);
        Line("REAL   /   "+(puzzle.Exit==0?"MOON":"STAR")+"                              REFLECTION",204,true);
        RoomPrint(root,-152,0);
        RoomPrint(root,152,puzzle.Changes);
        if(puzzle.Ready)
        {
            Line("Which doorway carries the real seal?",-56,true);
            for(int i=0;i<2;i++)
            {
                int choice=i;
                int x=i==0?-126:126;
                Cut(root,Mark[i],x,-110,7,FocusColor);
                ButtonAt(root,Signs[i],x,-185,215,()=>
                {
                    if(puzzle.Leave(choice)) Resolve("The real key turns.");
                    else Resolve("The wrong door led back to the hall.",2);
                });
            }
        }
        else
        {
            Line(reply,-56,true);
            for(int i=0;i<6;i++)
            {
                int choice=i;
                bool found=(puzzle.Marked&(1<<i))!=0;
                ButtonAt(root,(found?"FOUND   ":"")+Things[i],(i%3-1)*193,-115-55*(i/3),184,()=>
                    RoomPage(puzzle,puzzle.Find(choice)?"Yes. That object has changed.":"The same on both sides. Look again."));
            }
        }
        ButtonAt(root,"STEP AWAY   /   ESC",0,-256,347,Withdraw);
    }
}
