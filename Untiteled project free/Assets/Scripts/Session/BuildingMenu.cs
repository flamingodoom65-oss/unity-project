using UnityEngine;

public sealed partial class SessionMenu
{
    bool visiting;

    Transform VisitPage(string title, int height = 432, int width = 614)
    {
        var root = Page(title,height,width);
        visiting = true;
        return root;
    }

    public void Visit(LandingPoint point)
    {
        building = point.Building;
        building.SetVolume(sounds ? sounds.Gain : .35f);
        int watch = BuildingLife.Watch(Run.Clock);
        var who = point.Person;
        bool here = BuildingLife.Here(who,watch);
        building.PlayVisit(point);
        switch (point.Kind)
        {
            case Station.Board:
                Notices();
                break;
            case Station.Mail:
                if(Run.Home.Jobs.Needed(TaskSite.Post)) WorkAt(TaskSite.Post);
                else Receipts(true);
                break;
            case Station.Counter:
                Groceries();
                break;
            case Station.Mop: WorkAt(TaskSite.Mop); break;
            case Station.Spill: WorkAt(point.Site); break;
            case Station.Phone:
                if(Run.Home.Jobs.Needed(TaskSite.Phone)) WorkAt(TaskSite.Phone);
                else Dispatch();
                break;
            case Station.Parcel: WorkAt(TaskSite.ParcelShelf); break;
            case Station.Tank: Pet(false); break;
            case Station.Exit: Street(); break;
            case Station.Directory: Guide(point.Floor); break;
            case Station.Keepsake:
                File.Inspect(who);
                Note(Neighbourhood.ObjectName(who).ToUpperInvariant(),Neighbourhood.Detail(who),
                    "Recorded as an observation. Ask "+who+" about it.","The notebook beside your laptop keeps your notes.");
                break;
            case Station.Door:
                var choices = new Choices();
                string hours = BuildingLife.Hours(who)+"    /    Now "+Minutes(Run.Clock.SecondsToday);
                bool refuse = People.Avoids(who);
                if (here && !refuse)
                    choices.Add(("ACCEPT INVITATION",()=> { point.Door.OpenInward(); Resume(); }));
                else OfferApology(choices,who);
                choices.Add(("LEAVE   /   E OR ESC",Resume));
                if (here)
                    TalkTo(who,"AT THE DOOR",refuse ? Neighbourhood.Line(who,Neighbourhood.Topic.Cold,Day) :
                        Neighbourhood.Welcome(who,Run.Home,Day,watch),
                        refuse ? "They want some space. I should leave." : "Invited in by "+BuildingLife.Name(who)+".",
                        choices,hours);
                else
                    Dialogue(BuildingLife.Name(who),null,"AT THE DOOR","No answer. Come back during visiting hours.",
                        "People keep their own hours. Check the floor guide.",choices,hours);
                break;
            case Station.Host:
                if (BuildingLife.At(who,watch).Visible) Conversation(who);
                else Resume();
                break;
            case Station.Dice:
            case Station.Tarot:
                if(!Run.Home.Rules.Modifiers)
                    Note("TABLE CLOSED",Run.Home.Mode.ToString(),"No games of chance on this course.","You can still visit the residents.");
                else if(here && !Run.Home.People.Avoids(who) && !(File.Hostile==(int)who && Day>=3))
                {
                    if(point.Kind==Station.Dice) Dice(); else Tarot();
                }
                else if(here) Conversation(who);
                else Note(who==Resident.Darius?"DICE":"TAROT",BuildingLife.Hours(who),
                    "The chair is empty.","The floor guide lists visiting hours.");
                break;
        }
    }

    void Note(string title,string first,string second,string third)
    {
        var root=VisitPage(title);
        Line(first,86,true); Line(second,25); Line(third,-34);
        ButtonAt(root,"CLOSE   /   E OR ESC",0,-143,338,Resume);
    }
}
