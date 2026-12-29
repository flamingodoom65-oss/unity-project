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

    void Apology(Transform root, Resident who, int y)
    {
        ButtonAt(root,"LEAVE AN APOLOGY",0,y,340,()=>
        {
            bool ok=Run.Home.Apologise(who);
            Note("A SHORT NOTE",ok?"I left a note. I'll give them some space.":"I already apologised today.",
                $"{who}   /   Trust {Run.Home.Reputation(who)}","Try again another time.");
        });
    }

    void Conversation(Resident who,string words=null,string result=null)
    {
        var home=Run.Home;
        var routine=BuildingLife.At(who,Watch);
        File.Observe(who,Day,Watch);
        var root=VisitPage(who.ToString().ToUpperInvariant(),620,656);
        bool child=who==Resident.Luca;
        string company=child ? "With Elena" : $"Trust {home.Reputation(who):+0;-0;0}";
        Line($"{People.Label(who)}    /    {company}    /    {Relationships.Mood(who,Day,Watch)}",188,true);
        Line(routine.Activity,151);
        bool refuses=People.Avoids(who);
        bool warning=File.Hostile==(int)who && Day>=3;
        string greeting=Neighbourhood.Welcome(who,home,Day,Watch);
        if (!child && !refuses && File.ReviewLevel>=2 && !People.Chatted(who) &&
            (File.Assignment==(int)who || (Day+Watch+(int)who)%3==0))
            greeting="The district office has been asking about night shifts. Are you still working late?";
        if (warning) greeting="A warning was slipped under your door. Keep your distance.";
        Paragraph(words ?? greeting,91,true,68);
        Line(result ?? (child?"Elena is here with Luca.": "Social  "+(int)Run.Stats.Social+"    /    Conversation today  "+home.SocialGain+" of 6"),30);
        if(refuses || warning)
        {
            Line("They want some space. I should leave.",-47);
            if(!warning && home.Reputation(who)<0)Apology(root,who,-105);
        }
        else
        {
            ButtonAt(root,People.Chatted(who)?"SMALL TALK":"GREET",-141,-31,268,()=>{
                double before=Run.Stats.Social;
                bool first=home.Chat(who,Run.Stats);
                Conversation(who,Neighbourhood.Talk(who,Day,Watch),
                    first?$"Trust +1    /    Social +{Run.Stats.Social-before:0}":"Already caught up today.");
            });
            ButtonAt(root,child?"FAMILY GIFT":"OFFER GIFT",141,-31,268,()=>Gifts(who));
            if(!child)
            {
                ButtonAt(root,"ASK ABOUT BUILDING",-141,-89,268,()=>Context(who));
                ButtonAt(root,"ASK ABOUT PASS",141,-89,268,()=>AskPass(who));
                ButtonAt(root,"FAVOUR",-141,-147,268,()=>Favour(who));
                ButtonAt(root,"PERSONAL STORY",141,-147,268,()=>Conversation(who,
                    People.Standing[(int)who]==Disposition.Friendly ?
                    Neighbourhood.Line(who,Topic.Later,Day) : Neighbourhood.Line(who,Topic.Talk,Day+1),
                    People.Standing[(int)who]==Disposition.Friendly?"They opened up.":"Some things take time."));
            }
            else ButtonAt(root,"ASK ABOUT THE TRAIN",0,-89,385,()=>Conversation(who,Neighbourhood.Line(who,Topic.Context,Day)));
        }
        if(who==Resident.Nadia) ButtonAt(root,"SHOP",-141,-231,268,()=>Groceries());
        bool table=Run.Home.Rules.Modifiers && !refuses && !warning && routine.Where==Place.Home && (who==Resident.Iris || who==Resident.Darius);
        if(table) ButtonAt(root,who==Resident.Iris?"TAROT":"DICE",-141,-231,268,()=>
        {
            if(who==Resident.Iris) Tarot(); else Dice();
        });
        ButtonAt(root,"LEAVE   /   E OR ESC",table || who==Resident.Nadia?141:0,-231,268,Resume);
    }

    void Gifts(Resident who)
    {
        var root=VisitPage("A SMALL GIFT",572,638);
        bool given=People.Gave(who);
        Product favourite=Neighbourhood.Favourite(who);
        Line(who==Resident.Luca?"Elena accepts on behalf of the family.":who+"   /   One gift per day",161,true);
        Paragraph(given?Neighbourhood.Line(who,Topic.Gift,2):
            "Likes "+Goods.For(favourite).Name.ToLowerInvariant()+". Giving uses one item from your pockets.",102);
        var choices=new[]{Product.Gift,Product.Healthy,Product.Water};
        for(int i=0;i<choices.Length;i++)
        {
            var item=choices[i];
            int qty=Run.Home.Stock.InBag(item);
            string label=Goods.For(item).Name+"   x"+qty+"     /     +"+(item==favourite?10:5)+" trust";
            int y=26-59*i;
            if(qty==0 || given)Line(label,y);
            else ButtonAt(root,"GIVE   /   "+label,0,y,476,()=>{
                int gain=Run.Home.Give(who,item);
                Conversation(who,Neighbourhood.Line(who,Topic.Gift,gain==10?0:gain==5?1:2),
                    gain>0?$"Trust +{gain}    /    One {Goods.For(item).Name.ToLowerInvariant()} given":"Item kept.");
            });
        }
        ButtonAt(root,"BACK",0,-211,310,()=>Conversation(who));
    }

    void Context(Resident who)
    {
        File.Ask(who,false);
        var root=VisitPage("A QUESTION",514,654);
        Paragraph(Neighbourhood.Line(who,Topic.Context,Day),119,true);
        Paragraph(Neighbourhood.Detail(who),50);
        Line("My impression is in the notebook.",-4);
        ButtonAt(root,"ASK POLITELY",-144,-80,271,()=>{
            File.Ask(who,true);
            Conversation(who,Neighbourhood.Explanation(who),"Explanation recorded. This is not proof.");
        });
        ButtonAt(root,"PRY   /   -8 TRUST",144,-80,271,()=>{
            Run.Home.Press(who);
            Conversation(who,Neighbourhood.Line(who,Topic.Boundary,Day),"Trust -8    /    No more conversation today");
        });
        ButtonAt(root,"CHANGE THE SUBJECT",0,-178,358,()=>Conversation(who));
    }

    void Favour(Resident who)
    {
        var root=VisitPage("A FAVOUR",524,646);
        bool free=People.Promise<0 && (People.Helped & (1<<(int)who))==0;
        int floor=1+((int)who+2*(Day%2))%4;
        Line(free?who+"   /   Floor "+floor+" guide":People.Objective,137,true);
        Paragraph(free ? Neighbourhood.Line(who,Topic.Favour,Day) :
            People.Promise>=0 ? Neighbourhood.Line((Resident)People.Promise,Topic.Favour,People.Choice) :
            "You already helped today.",77);
        Line("Use E at the floor guide beside the stairs.",18);
        Line("Finish by the end of tomorrow.   +8 trust   /   Miss it   -4",-31,true);
        if(free) ButtonAt(root,"PROMISE TO HELP",0,-102,366,()=>{
            Run.Home.PromiseHelp(who,Day);
            Conversation(who,"Thank you. I'll leave the slip with you.",People.Objective);
        });
        ButtonAt(root,"BACK",0,-188,312,()=>Conversation(who));
    }
}
