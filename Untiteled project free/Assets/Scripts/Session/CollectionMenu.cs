using UnityEngine;
using static SurvivalHud;

public sealed partial class SessionMenu
{
    RectTransform inspection;
    Vector2 origin;
    int inspected;
    float inspectTime;

    static Color Pigment(int color)=>new Color(((color>>16)&255)/255f,((color>>8)&255)/255f,(color&255)/255f);

    void WardMark(Transform parent)
    {
        inspection=Box(parent,"Protection",0,30,1,1,Ink).rectTransform;
        origin=new Vector2(0,30);
        inspected=-1;
        inspectTime=0;
        Box(inspection,"Silver",0,0,12,68,FocusColor);
        Box(inspection,"Silver",0,13,48,12,FocusColor);
    }

    void StampItem(Transform parent,int id,int y)
    {
        inspection=Box(parent,"Miniature",0,y,1,1,Ink).rectTransform;
        origin=new Vector2(0,y);
        inspectTime=0;
        inspected=id;
        Souvenirs.Draw(id,(x,row,w,color)=>Box(inspection,"Enamel",
            (x-5+(w-1)*.5f)*11,row*11,w*11,11,Pigment(color)));
    }

    void AnimateRelic()
    {
        if(!inspection) return;
        if(Input.GetMouseButtonDown(1))
        {
            inspectTime=0;
            if(inspected==20 && Book.Has(20) && sounds) sounds.Telephone();
        }
        if(session.Profile.Reduced) return;
        inspectTime+=Time.unscaledDeltaTime;
        float t=inspectTime, rise=4*Mathf.Sin(2*t), angle=3*Mathf.Sin(t*2.7f);
        switch(inspected)
        {
            case -1: rise=12*Mathf.Sin(t*3);angle=0;break;
            case 8: rise=17*System.Math.Abs(Mathf.Sin(t*4));angle=t*92;break;
            case 9: angle=9*Mathf.Sin(t*3);break;
            case 10: angle=t*225;rise=0;break;
            case 14: angle=-t*125;break;
            case 16: rise=19*System.Math.Abs(Mathf.Sin(t*3)); angle=-t*171.887f;break;
        }
        inspection.anchoredPosition=new Vector2(origin.x,origin.y+rise);
        inspection.localRotation=Quaternion.Euler(0,0,angle);
    }

    void Collection()
    {
        var root=Page("COLLECTION",640,678);
        int owned=0;
        for(int i=0;i<CollectionBook.Count;i++) if(Book.Has(i)) owned++;
        Line($"Owned {owned} of {CollectionBook.Count}    /    Boxes {Book.Boxes.Count}    /    Stamps {Book.Stamps}",196,true);
        ButtonAt(root,"OPEN BOXES",0,121,440,BoxPreview);
        ButtonAt(root,"DISPLAY PIECES",0,59,440,()=>Inspect(0));
        ButtonAt(root,"ACHIEVEMENTS",0,-3,440,()=>Badges(0));
        ButtonAt(root,"BEDROOM WALL",0,-65,440,Wall);
        if(session.CollectionSaved)
            Paragraph("Keepsakes follow you between runs.\nThey have no effect on your meters, the case or your odds.",-147);
        else ButtonAt(root,"PROFILE UNSAVED   /   RETRY",0,-147,440,()=>{session.SaveCollection();Collection();});
        ButtonAt(root,"BACK",0,-241,310,()=>{ if(finalNight) Lobby(); else RunMenu(); });
    }

    void BoxPreview()
    {
        var root=Page("REWARD BOX",622,678);
        int tier=Book.Boxes.Count>0?Book.Boxes[0]:-1;
        if(tier<0)
        {
            Cut(root,(int)Card.Star,0,99,10,FocusColor);
            Paragraph("No boxes waiting. Reach Day 7 or solve the pass mystery,\nthen finish the run. Each run can earn one box.",-9,true,112);
        }
        else
        {
            Line(RunReport.Ranks[tier]+"    /    "+Book.Boxes.Count+" waiting",179,true);
            for(int i=0;i<4;i++)
                Line($"{CollectionBook.Rarities[i]}     /     {CollectionBook.Odds(tier,i)}%",118-i*37,i==3);
            Paragraph("Once you own every piece in a rarity, each repeat gives a stamp.\nTrade three stamps for any missing box item.",-72,false,80);
            ButtonAt(root,"OPEN ONE",0,-157,350,()=>
            {
                int id=Book.Open();
                if(id== -1) { BoxPreview();return; }
                session.SaveCollection();
                Cue(Station.Parcel);
                var sheet=Page(id>=0?"NEW KEEPSAKE":"STAMP",560,634);
                if(id>=0) StampItem(sheet,id,62);
                else Cut(sheet,(int)Card.Star,0,65,11,FocusColor);
                Line(id>=0?CollectionBook.Names[id]+"   /   "+CollectionBook.Rarities[CollectionBook.Rarity(id)]:
                    "Rarity complete. Stamps held   "+Book.Stamps,-49,true);
                if(!session.CollectionSaved) Line("Save failed. Retry from Collection.",-94);
                if(id>=0) ButtonAt(sheet,"INSPECT AND PLACE",0,-141,370,()=>Inspect(id));
                ButtonAt(sheet,"BACK",0,-204,310,BoxPreview);
            });
        }
        ButtonAt(root,"BACK",0,-234,320,Collection);
    }

    void Badges(int page)
    {
        var root=Page("ACHIEVEMENTS",652,688);
        Line($"Page {page+1} of 3    /    Select a reward to inspect it",201,true);
        for(int n=0;n<4;n++)
        {
            int i=page*4+n, id=i+CollectionBook.Drops;
            string face=Book.Has(id)?"EARNED":"LOCKED";
            ButtonAt(root,CollectionBook.Badges[i]+"   /   "+face,0,143-92*n,518,()=>Inspect(id));
            Line(CollectionBook.Goals[i],101-92*n).fontSize=16;
        }
        ButtonAt(root,"PREVIOUS",-191,-254,173,()=>Badges((page+2)%3));
        ButtonAt(root,"BACK",0,-254,173,Collection);
        ButtonAt(root,"NEXT",191,-254,173,()=>Badges((page+1)%3));
    }

    void Inspect(int id)
    {
        var root=Page("DISPLAY PIECES",658,690);
        int count=CollectionBook.Count;
        Line($"{id+1} of {count}    /    {CollectionBook.Names[id]}    /    {CollectionBook.Rarities[CollectionBook.Rarity(id)]}",206,true);
        StepAt(root,"-",-201,92,54,()=>Inspect((id+count-1)%count));
        StepAt(root,"+",201,92,54,()=>Inspect((id+1)%count));
        StampItem(root,id,88);
        if(Book.Has(id) && (id==20 || !session.Profile.Reduced)) Line(id==20?"Right-click to hear the line":"Right-click to replay the animation",6).fontSize=14;
        int placed=System.Array.IndexOf(Book.Slots,id+1);
        if(Book.Has(id))
        {
            Line(placed<0?"Select a bedroom display.":"On display   /   "+CollectionBook.Walls[placed],-30,true);
            for(int n=0;n<3;n++)
            {
                int index=n;
                ButtonAt(root,CollectionBook.Walls[n].ToUpperInvariant(),(n-1)*182,-94,165,()=>
                {
                    if(Book.Place(index,id)) session.SaveCollection();
                    Inspect(id);
                });
            }
            if(placed>=0) ButtonAt(root,"REMOVE",0,-157,344,()=>{Book.Place(placed,-1);session.SaveCollection();Inspect(id);});
        }
        else
        {
            Paragraph(id>=CollectionBook.Drops?"Locked   /   "+CollectionBook.Goals[id-CollectionBook.Drops]:
                "Preview only. Find this in a box or redeem three stamps.",-58,true);
            if(id<CollectionBook.Drops && Book.Stamps>=3)
                ButtonAt(root,"TRADE THREE STAMPS",0,-148,377,()=>{ if(Book.Redeem(id)) session.SaveCollection();Inspect(id); });
        }
        ButtonAt(root,"BACK",-140,-248,254,Collection);
        ButtonAt(root,id>=16?"ACHIEVEMENTS":"BEDROOM WALL",140,-248,254,()=>
        {
            if(id>=16) Badges((id-16)/4);else Wall();
        });
    }

    void Wall()
    {
        var root=Page("BEDROOM WALL",606,658);
        Paragraph("Three framed miniatures on the bedroom wall.\nReplacing a piece returns it to your collection.",147,true,88);
        for(int n=0;n<3;n++)
        {
            int slot=n,id=Book.Slots[n]-1;
            ButtonAt(root,CollectionBook.Walls[slot]+"   /   "+(id<0?"Empty":CollectionBook.Names[id]),0,50-60*n,466,
                ()=>Inspect(id<0?0:id));
        }
        ButtonAt(root,"RESTORE EMPTY WALL",0,-143,400,()=>
        {
            for(int n=0;n<3;n++) Book.Place(n,-1);
            session.SaveCollection();
            Wall();
        });
        ButtonAt(root,"BACK",0,-222,314,Collection);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    void ProgressTests()
    {
        var root=Page("PROGRESSION",648,666);
        Paragraph("These tests change this run and disable its rewards.\nUse a fresh run for normal play.",177,true);
        ButtonAt(root,"MASTERY 80   /   ADD $800",0,105,458,()=>
        {
            Record.Trial=true;
            Work.Mastery=System.Math.Max(80,Work.Mastery);
            Run.Home.Post(Day,800,"Playtest");
            ShowDeveloperPanel();
        });
        ButtonAt(root,"WARD AND HIGH THREAT DREAM",0,49,458,()=>
        {
            Record.Trial=true;
            if(Bag.InBag(Product.Ward)==0) Bag.Special[0]=1;
            Bag.WardEquipped=true;
            Horror.Preview(Omen.Dream,Run,true);
            observed=Omen.None;
            Resume();
        });
        ButtonAt(root,"DISTRICT SUMMONS",0,-7,458,()=>
        {
            Record.Trial=true;
            Work.Suspicion=91;
            File.Review(91,Day);
            Record.StandDownUntil=0;
            Record.SummonsDay=Day;
            Record.Warned=false;
            Record.Evidence="Test notice";
            Resume();
        });
        ButtonAt(root,"DAY 30",-119,-64,218,()=>AdvanceTo(30));
        ButtonAt(root,"DAY 100",119,-64,218,()=>AdvanceTo(100));
        ButtonAt(root,"PREVIEW EVICTION",-119,-123,218,()=>{ Record.Trial=true;End(Ending.Eviction); });
        ButtonAt(root,"STREET",119,-123,218,()=>{ Record.Trial=true;Street(); });
        ButtonAt(root,"BACK",0,-234,342,ShowDeveloperPanel);
        void AdvanceTo(int target)
        {
            Record.Trial=true;
            if(Day<target)
            {
                Run.Home.Post(Day,1200,"Rent playtest");
                Run.Clock.SkipWorldTime((target-Day)*Run.Clock.DayLength-Run.Clock.SecondsToday);
            }
            Resume();
        }
    }
#endif
}
