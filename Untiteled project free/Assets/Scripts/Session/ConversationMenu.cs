using UnityEngine;
using Topic = Neighbourhood.Topic;

public sealed partial class SessionMenu
{
    int Day => Run.Clock.Day;
    int Watch => BuildingLife.Watch(Run.Clock);
    CaseFile File => Run.Home.Case;
    Relationships People => Run.Home.People;

    void Paragraph(string text,int y,bool accent=false,int height=56)
    {
        var label=Line(text,y,accent);
        label.rectTransform.sizeDelta=new Vector2(((RectTransform)modal.transform).sizeDelta.x-96,height);
        label.fontSizeMin=14;
        label.fontSizeMax=18;
        label.enableAutoSizing=true;
    }

    void Guide(int floor)
    {
        var root=VisitPage("FLOOR GUIDE",632,684);
        Line($"You are on Floor {floor}    /    {Minutes(Run.Clock.SecondsToday)}    /    Facing stairs, left goes up",188,true);
        string[] labels={
            "4   Iris    /    04-12      -      Call box",
            "3   Mara    02-09        Victor    01-08",
            "3   Alex    00-01, 05-11        Elena & Luca    00-02, 06-10",
            "2   Darius    /    03-11      -      Dice room",
            "1   Nadia    /    00-09      -      Notices and mailboxes"
        };
        for(int i=0;i<labels.Length;i++)Line(labels[i],143-36*i);
        Line((Run.Home.Rules.Guided ? $"Manager   {File.Manager}    /    " : "")+People.Objective,-56,true);
        if(People.Floor==floor)
        {
            var person=(Resident)People.Promise;
            Line(Neighbourhood.Line(person,Topic.Favour,People.Choice),-100);
            ButtonAt(root,"PIN THE NOTE   /   +8 TRUST",0,-159,416,()=>{
                if(Run.Home.FinishHelp(floor,Run.Stats)) Cue(Station.Directory);
                Note("NOTE POSTED","A new slip hangs on the guide.",person+"   /   Trust "+Run.Home.Reputation(person),
                    "The favour is complete.");
            });
        }
        else Paragraph("A field pass has gone missing. Read the Floor 1 notice.\nYour notebook is next to the laptop.",-131);
        ButtonAt(root,"CLOSE   /   E OR ESC",0,-244,348,Resume);
    }

    void OfferApology(Choices choices, Resident who)
    {
        if (Run.Home.Reputation(who)>=0) return;
        choices.Add(("LEAVE AN APOLOGY", ()=>
        {
            bool ok=Run.Home.Apologise(who);
            Dialogue("A short note",null,"AT THE DOOR",
                ok?"I left a note. I'll give them some space.":"I already apologised today.",
                "Try again another time.",new Choices { ("CLOSE   /   E OR ESC",Resume) },
                $"{who}   /   Trust {Run.Home.Reputation(who)}");
        }));
    }

    void Conversation(Resident who,string words=null,string result=null)
    {
        var home=Run.Home;
        var routine=BuildingLife.At(who,Watch);
        File.Observe(who,Day,Watch);
        var choices=new Choices();
        bool child=who==Resident.Luca;
        bool refuses=People.Avoids(who);
        bool warning=File.Hostile==(int)who && Day>=3;
        string greeting=Neighbourhood.Welcome(who,home,Day,Watch);
        if (!child && !refuses && File.ReviewLevel>=2 && !People.Chatted(who) &&
            (File.Assignment==(int)who || (Day+Watch+(int)who)%3==0))
            greeting="The district office has been asking about night shifts. Are you still working late?";

        if(refuses || warning)
        {
            words ??= Neighbourhood.Line(who,Topic.Cold,Day);
            result ??= warning ? "A warning was slipped under your door. Keep your distance." :
                "They want some space. I should leave.";
            if(!warning) OfferApology(choices,who);
        }
        else
        {
            words ??= greeting;
            result ??= child ? "Elena is here with Luca." :
                $"Social  {(int)Run.Stats.Social}    /    Conversation today  {home.SocialGain} of 6";
            choices.Add((People.Chatted(who)?"SMALL TALK":"GREET",()=>{
                double before=Run.Stats.Social;
                bool first=home.Chat(who,Run.Stats);
                Conversation(who,Neighbourhood.Talk(who,Day,Watch),
                    first?$"Trust +1    /    Social +{Run.Stats.Social-before:0}":"Already caught up today.");
            }));
            choices.Add((child?"FAMILY GIFT":"OFFER GIFT",()=>Gifts(who,words)));
            if(!child)
            {
                choices.Add(("ASK ABOUT BUILDING",()=>Context(who)));
                choices.Add(("ASK ABOUT PASS",()=>AskPass(who)));
                choices.Add(("FAVOUR",()=>Favour(who,words)));
                choices.Add(("PERSONAL STORY",()=>Conversation(who,
                    People.Standing[(int)who]==Disposition.Friendly ?
                    Neighbourhood.Line(who,Topic.Later,Day) : Neighbourhood.Line(who,Topic.Talk,Day+1),
                    People.Standing[(int)who]==Disposition.Friendly?"They opened up.":"Some things take time.")));
            }
            else choices.Add(("ASK ABOUT THE TRAIN",()=>Conversation(who,Neighbourhood.Line(who,Topic.Context,Day))));
        }
        if(who==Resident.Nadia) choices.Add(("SHOP",()=>Groceries()));
        if(home.Rules.Modifiers && !refuses && !warning && routine.Where==Place.Home)
        {
            if(who==Resident.Iris) choices.Add(("TAROT",()=>Tarot()));
            if(who==Resident.Darius) choices.Add(("DICE",()=>Dice()));
        }
        choices.Add(("LEAVE   /   E OR ESC",Resume));
        TalkTo(who,"TALK",words,result,choices);
    }

    void Gifts(Resident who,string words)
    {
        bool given=People.Gave(who);
        Product favourite=Neighbourhood.Favourite(who);
        var choices=new Choices();
        foreach(var item in new[]{Product.Gift,Product.Healthy,Product.Water})
        {
            int qty=Run.Home.Stock.InBag(item);
            string label=Goods.For(item).Name+"   x"+qty+"     /     +"+(item==favourite?10:5)+" trust";
            if(qty==0 || given) choices.Add((label,null));
            else choices.Add(("GIVE   /   "+label,()=>{
                int gain=Run.Home.Give(who,item);
                Conversation(who,Neighbourhood.Line(who,Topic.Gift,gain==10?0:gain==5?1:2),
                    gain>0?$"Trust +{gain}    /    One {Goods.For(item).Name.ToLowerInvariant()} given":"Item kept.");
            }));
        }
        choices.Add(("BACK",()=>Conversation(who,words)));
        string info=who==Resident.Luca?"Elena accepts on behalf of the family.":"One gift per day";
        TalkTo(who,"A SMALL GIFT",given?Neighbourhood.Line(who,Topic.Gift,2):words,
            given?"Already given a gift today.":"Likes "+Goods.For(favourite).Name.ToLowerInvariant()+
                ". Giving uses one item from your pockets.",choices,info);
    }

    void Context(Resident who)
    {
        File.Ask(who,false);
        var choices=new Choices();
        choices.Add(("ASK POLITELY",()=>{
            File.Ask(who,true);
            Conversation(who,Neighbourhood.Explanation(who),"Explanation recorded. This is not proof.");
        }));
        choices.Add(("PRY   /   -8 TRUST",()=>{
            Run.Home.Press(who);
            Conversation(who,Neighbourhood.Line(who,Topic.Boundary,Day),"Trust -8    /    No more conversation today");
        }));
        choices.Add(("CHANGE THE SUBJECT",()=>Conversation(who)));
        TalkTo(who,"A QUESTION",Neighbourhood.Line(who,Topic.Context,Day),
            "Notebook   /   "+Neighbourhood.Detail(who),choices);
    }

    void Favour(Resident who,string words)
    {
        var choices=new Choices();
        bool free=People.Promise<0 && (People.Helped & (1<<(int)who))==0;
        int floor=1+((int)who+2*(Day%2))%4;
        if(free) choices.Add(("PROMISE TO HELP",()=>{
            Run.Home.PromiseHelp(who,Day);
            Conversation(who,"Thank you. I'll leave the slip with you.",People.Objective);
        }));
        choices.Add(("BACK",()=>Conversation(who,words)));
        // A pending request from someone else belongs in the journal, not this speaker's line.
        if(free) words=Neighbourhood.Line(who,Topic.Favour,Day);
        else if(People.Promise==(int)who) words=Neighbourhood.Line(who,Topic.Favour,People.Choice);
        string info=free?$"Floor {floor} guide   /   by the end of tomorrow":People.Objective;
        string hint=free || People.Promise>=0 ?
            $"Use {GameInput.UseName} at the floor guide beside the stairs.   /   +8 trust if delivered, -4 if missed" :
            "You already helped today.";
        TalkTo(who,"A FAVOUR",words,hint,choices,info);
    }
}
