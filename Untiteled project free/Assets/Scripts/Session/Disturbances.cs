using System;
using TMPro;
using UnityEngine;
using static SurvivalHud;

public sealed partial class SessionMenu
{
    HorrorDirector Horror => Run.Home.Horror;
    Omen observed;
    GameObject whisper;
    TMP_Text caption;
    bool warningOpen, finalNight;
    int lastNotice=-1;
    ApartmentPatrol patrol;
    Vector3 previousStep;
    double escapeTime, noiseEnd;
    int lastPatrolLabel=-1;
    string alarm="";
    string TimingName => session.Profile.Timing==0?"UNTIMED":session.Profile.Timing==1?"STANDARD":"DOUBLE TIME";

    void Accessibility(bool fromPause)
    {
        var root=VisitPage("ENCOUNTERS",642,666);
        var p=session.Profile;
        Line("Applies to new challenges. Critical warnings always appear.",150,true).fontSize=16;
        ButtonAt(root,"TIMING   /   "+TimingName,0,85,458,()=>{p.CycleTiming();Refresh();});
        ButtonAt(root,"SOUND CAPTIONS   /   "+(p.Captions?"ON":"OFF"),0,27,458,()=>{p.ToggleCaptions();Refresh();});
        ButtonAt(root,"REDUCED EFFECTS   /   "+(p.Reduced?"ON":"OFF"),0,-31,458,()=>{p.ToggleReduced();Refresh();});
        Line("Player sounds    /    "+p.Effects+"%",-91);
        StepAt(root,"-",-201,-91,52,()=>{p.ChangeEffects(-1);Refresh();});
        StepAt(root,"+",201,-91,52,()=>{p.ChangeEffects(1);Refresh();});
        Paragraph("Reduced effects removes false readings, image warping\nand camera distortion. The menu stays sharp.",-160);
        ButtonAt(root,"STATUS & CARDS",-139,-244,256,()=>Truth(false));
        ButtonAt(root,"BACK",139,-244,256,()=>{if(fromPause) Show(options);else Truth(false);});
        void Refresh() { changed=true; Accessibility(fromPause); }
    }

    string Disturbance()
    {
        var h=Horror;
        string time=$"{Math.Max(0,Math.Ceiling(h.Until-Run.Clock.ActiveSeconds))}s";
        return h.Current switch
        {
            Omen.Gamma=>$"Gamma / {time}   +{HorrorRules.Inflation(h.Level)}% prices, rounded up. Board rejection {HorrorRules.Failure(h.Level)}%.",
            Omen.TheCook=>$"TheCook / {time}   Food and water -{HorrorRules.FoodLoss(h.Level)}%. Check actual amounts here.",
            Omen.TheShadow=>$"TheShadow / {time}   Watch the bed. The figure can be approached or ignored.",
            Omen.Mummy=>"Mummy / Crouch past the patrol. Reach the lit refuge or the front landing.",
            _=>"The numbers here are reliable."
        };
    }

    void Subtitle(string message)
    {
        if (!whisper)
        {
            var strip=Box(transform,"Whisper",0,-206,622,74,Ink);
            whisper=strip.gameObject;
            strip.transform.SetSiblingIndex(overlay.transform.GetSiblingIndex());
            hud.Art.Corners(strip.rectTransform,29);
            caption=hud.Label(strip.transform,"",0,0,574,TextAlignmentOptions.Center);
            caption.rectTransform.sizeDelta=new Vector2(574,65);
            caption.fontSizeMin=14;caption.fontSizeMax=17;caption.enableAutoSizing=true;
        }
        whisper.SetActive(true);
        caption.text=message;
    }

    bool CheckHorror()
    {
        var h=Horror;
        if(finalNight) return true;
        if(challenge) { PuzzleInput(); return true; }
        if(warningOpen)
        {
            if(GameInput.PausePressed) Withdraw();
            return true;
        }
        if(Run.Paused) return false;
        if(h.Current!=observed)
        {
            observed=h.Current;
            if(whisper) whisper.SetActive(false);
            if(h.Current==Omen.Knock && building && h.Variant%2==0)
            {
                building.SetVolume(sounds?sounds.Gain:.35f);
                building.SoftKnock();
            }
            else if(h.Busy && sounds) sounds.OmenCue(h.Current);
        }
        if(!h.Busy) return false;
        if(h.Current==Omen.Knock)
        {
            if(session.Profile.Captions && (!whisper || !whisper.activeSelf))
                Subtitle(h.Variant%2==0?"[ A knock beyond the door ]":"[ A footstep behind you. Then silence. ]");
            return false;
        }
        if(!h.Warned)
        {
            Warn();
            return true;
        }
        if(h.Patrol)
        {
            AdvancePatrol();
            return finalNight || Run.Paused;
        }
        if(!whisper || !whisper.activeSelf || lastNotice!=(int)Run.Clock.ActiveSeconds)
        {
            lastNotice=(int)Run.Clock.ActiveSeconds;
            Subtitle(Disturbance()+"\nI  /  Status & Cards to check the record");
        }
        return false;
    }

    void Warn()
    {
        var h=Horror;
        warningOpen=true;
        string title=h.Current switch
        {
            Omen.FalseRoom=>"A SECOND KEY", Omen.Dream=>"THE REPEATING DREAM",
            Omen.HoleCake=>"HOLECAKE", Omen.TheCook=>"THE COOK", Omen.TheShadow=>"THE SHADOW",
            _=>h.Current.ToString().ToUpperInvariant()
        };
        var root=Page(title,600,694);
        string warning,advice,action;
        switch(h.Current)
        {
            case Omen.Gamma:
                warning="Two receipts slide from the till. Only one of them carries your signature.";
                advice=$"60 active seconds. Prices +{HorrorRules.Inflation(h.Level)}%, rounded up. Even a matching board can fail ({HorrorRules.Failure(h.Level)}%). Trust checkout and your ledger.";
                action="CHECK EVERY TOTAL";
                break;
            case Omen.TheCook:
                warning="The water keeps running after the tap goes quiet. A label peels off in your hand.";
                advice=$"60 seconds. Restores {HorrorRules.FoodLoss(h.Level)}% less. {HorrorRules.Fault(h.Level)}% fault risk. Check the preview. Replace or refund damaged orders on the receipt.";
                action="CHECK THE LABELS";
                break;
            case Omen.HoleCake:
                warning=(h.Variant%3) switch
                {
                    0=>"Victor whispers through the wall. “I saw you on the fifth floor. You remember me, don't you?”",
                    1=>"A voice like Iris calls out. “I left my deck at my table by the front entrance. Bring it upstairs.”",
                    _=>"Darius is just behind you. “I always run the dice table on the same floor as your flat.”"
                };
                advice="A witness may hear you. Answer quietly or leave. Shouting risks five social points. This voice cannot confirm a lead.";
                action="COMPARE THE JOURNAL";
                break;
            case Omen.TheShadow:
                warning="A shape at the end of the bed folds the blanket back. It has left room for you.";
                advice="For two active minutes, approach the foot of the bed or keep away. You will be warned before any dream. You can always wake up.";
                action="KEEP WATCH";
                break;
            case Omen.Mummy:
                warning=h.Voice?"A voice borrows your mouth. “Let me in.” Correct it before anyone answers.":"Heavy cloth scrapes the hallway. It turns at each end and listens.";
                advice=$"Reach the lit mat by the hall window or cross the front door.\nHold {GameInput.CrouchName} to keep quiet and hide. First contact costs 10 temporary\nsanity and gives five seconds of grace.";
                action=h.Voice?"CORRECT THE VOICE AND MOVE":"ENTER THE HALL";
                break;
            case Omen.FalseRoom:
                warning="Your apartment key has a twin. The second room is almost right.";
                advice="Compare the two rooms. Mark three changed objects, then choose the door with the real seal. A wrong door causes brief disorientation.";
                action="COMPARE THE ROOMS";
                break;
            default:
                warning="Three signs repeat against the ceiling. The last one is getting closer.";
                advice=$"Repeat the signs in order. Click them or use {GameInput.Signs}. Esc pauses the challenge. You may wake up safely.";
                action="FOLLOW THE SIGNS";
                break;
        }
        Paragraph(warning,144,true,74);
        Paragraph(advice,57,false,88);
        bool timed=h.Current==Omen.Mummy || h.Current==Omen.Dream;
        if(h.Current==Omen.HoleCake) Cut(root,(int)Card.Fool,0,-109,6,FocusColor);
        if(h.HighThreat)
            Paragraph(Bag.Protected?"HIGH THREAT / Silver cross equipped. A fatal failure spends its one charge.":h.Current==Omen.Mummy ? "HIGH THREAT / Second contact or timeout ends the run." :
                "HIGH THREAT / Three misses or timeout ends the run.",-24,true,56);
        else if(h.Current==Omen.Gamma || h.Current==Omen.TheCook || h.Current==Omen.TheShadow)
            Paragraph($"{GameInput.BagName}   /   Status & Cards   /   Check the record to dispel it.",-28,true);
        else if(h.Current==Omen.HoleCake)
            ButtonAt(root,"SHOUT BACK   /   RISK -5 SOCIAL",0,-38,430,()=>CopyReply(true));
        if(timed) TimingButton(root,-91);
        ButtonAt(root,action,0,-155,482,AcceptOmen);
        ButtonAt(root,"STEP AWAY SAFELY   /   ESC",0,-220,482,Withdraw);
    }

    void TimingButton(Transform root,int y)
    {
        TMP_Text label=null;
        label=ButtonAt(root,"TIMING   /   "+TimingName,0,y,350,()=>
        {
            session.Profile.CycleTiming();
            changed=true;
            label.text="TIMING   /   "+TimingName;
        });
    }

    void AcceptOmen()
    {
        warningOpen=false;
        Horror.Accept(Run.Clock.ActiveSeconds);
        switch(Horror.Current)
        {
            case Omen.Dream: StartDream(); break;
            case Omen.FalseRoom: RoomPage(new FalseRoom(Horror.Variant)); break;
            case Omen.HoleCake: CopyReply(false); break;
            case Omen.Mummy:
                previousStep=PatrolPosition;
                patrol=new ApartmentPatrol(previousStep.x);
                lastPatrolLabel=-1;
                alarm="";
                noiseEnd=0;
                escapeTime=session.Profile.Timing*HorrorRules.PatrolTime;
                Resume();
                break;
            default: Resume(); break;
        }
    }

    void CopyReply(bool shout)
    {
        warningOpen=false;
        string fact=(Horror.Variant%3) switch
        {
            0=>"The floor guide ends at four.",
            1=>"Iris keeps her table on Floor 4.",
            _=>"Darius works on Floor 2. You live on Floor 3."
        };
        if(!shout) Record.CasesEscaped++;
        string line=Horror.AnswerCopy(Run,shout);
        Note("THE VOICE",fact,line,"Confirmed sources unchanged. The voice fades.");
    }

    void Withdraw()
    {
        warningOpen=challenge=false;
        patrol=null;
        Horror.Finish("Stepped away safely.");
        Resume();
    }

    void Resolve(string text,int cost=0)
    {
        warningOpen=challenge=false;
        if(cost==0 && Horror.Busy) Record.CasesEscaped++;
        if(cost>0) Run.Stats.Fright=Math.Min(10,Run.Stats.Fright+cost);
        Horror.Finish(text);
        patrol=null;
        Note("BACK IN THE ROOM",text,cost==0?"The room is still.":$"Temporary sanity -{cost}. It clears with active time.",
            "The journal and your cash are unchanged.");
    }

    void NightFailure(string why)
    {
        if(!Horror.HighThreat) { Resolve(why,2); return; }
        challenge=warningOpen=false;
        patrol=null;
        if(Bag.Intercede(Run))
        {
            Cue(Station.Tank);
            var root=Page("SILVER CROSS",492,620);
            Line("One charge spent. The room is safe.",110,true);
            WardMark(root);
            Paragraph("The figure is gone. You are free to leave.",-60);
            ButtonAt(root,"RETURN TO THE ROOM",0,-161,378,Resume);
            return;
        }
        Horror.Finish(why);
        End(Ending.Encounter);
    }

    Vector3 PatrolPosition => building ? building.transform.InverseTransformPoint(hud.Stats.transform.position)
        : hud.Stats.transform.position;

    void AdvancePatrol()
    {
        var pos=PatrolPosition;
        if(patrol==null)
        {
            patrol=new ApartmentPatrol(pos.x);
            previousStep=pos;
        }
        double dt=Time.deltaTime;
        var result=patrol.Step(dt,pos.x,pos.z,Math.Sqrt((pos-previousStep).sqrMagnitude),
            GameInput.Crouch,Horror.Level,Run.Events);
        previousStep=pos;
        if(result==ApartmentPatrol.Result.Escape) { Resolve("You reached safety.");return; }
        if(result==ApartmentPatrol.Result.Caught) { NightFailure("The patrol caught up a second time.");return; }
        if(result==ApartmentPatrol.Result.Hit || result==ApartmentPatrol.Result.Creak)
        {
            bool hit=result==ApartmentPatrol.Result.Hit;
            if(hit) Run.Stats.Fright=10;
            noiseEnd=Run.Clock.ActiveSeconds+2.3;
            alarm=hit?"Contact / -10 temporary sanity. Five seconds of grace.":"Creak! It heard you.";
            if(sounds) sounds.OmenCue(Omen.Mummy);
        }
        if(escapeTime>0 && (escapeTime-=dt)<=0) { NightFailure("The hall went dark before you got out.");return; }
        if(building) building.TrackPatrol(patrol);
        int tick=(int)(Run.Clock.ActiveSeconds*5);
        if(tick==lastPatrolLabel && whisper && whisper.activeSelf) return;
        lastPatrolLabel=tick;
        double dx=pos.x-ApartmentPatrol.RefugeX, dz=pos.z-ApartmentPatrol.RefugeZ;
        string timer=escapeTime>0?$"{Math.Ceiling(escapeTime)}s":"Untimed";
        string signal=noiseEnd>Run.Clock.ActiveSeconds ? alarm : patrol.Seen?$"In sight! {GameInput.CrouchName} to hide.":
            patrol.Listening?"Following sound":GameInput.Crouch?"Hidden from sight":GameInput.CrouchName+" / creep";

        Subtitle($"Hall window   /   {Math.Sqrt(dx*dx+dz*dz):0.0} away    /    {timer}    /    {signal}\n"+
            $"Patrol {Math.Abs(patrol.X-pos.x):0.0} across the hall, moving toward the "+(patrol.Direction>0?"door":"wardrobe"));
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    void HorrorTests()
    {
        var root=Page("ENCOUNTER TESTS",612,674);
        Line($"Rolls {Horror.Rolls}   /   Quiet {Horror.Quiet}   /   Major today {Horror.MajorToday} of 2",190,true);
        for(int i=1;i<=8;i++)
        {
            var chosen=(Omen)i;
            ButtonAt(root,chosen.ToString().ToUpperInvariant(),i%2==1?-147:147,134-55*((i-1)/2),280,()=>Preview(chosen,false));
        }
        ButtonAt(root,"HIGH THREAT DREAM",0,-95,447,()=>Preview(Omen.Dream,true));
        ButtonAt(root,"BASE SANITY 15",-147,-152,280,()=>{Record.Trial=true;Run.Stats.Sanity=15;HorrorTests();});
        ButtonAt(root,"CLEAR EVENT",147,-152,280,Withdraw);
        ButtonAt(root,"BACK",0,-237,342,ShowDeveloperPanel);
        void Preview(Omen omen,bool severe)
        {
            Record.Trial=true;
            Horror.Preview(omen,Run,severe);
            observed=Omen.None;
            Resume();
        }
    }
#endif
}
