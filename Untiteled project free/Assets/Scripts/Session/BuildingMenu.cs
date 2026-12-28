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
        building.SetVolume(sounds ? sounds.sfxVolume : .35f);
        int watch = BuildingLife.Watch(Run.Clock);
        var who = point.Person;
        bool here = BuildingLife.Here(who,watch);
        point.Building.Play(point.Kind==Station.Counter ? Station.Door : point.Kind,who);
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
            case Station.Phone: WorkAt(TaskSite.Phone); break;
            case Station.Parcel: WorkAt(TaskSite.ParcelShelf);
                break;
            case Station.Exit:
                Note("FRONT ENTRANCE","The outer lock is stuck again.","For building services, check the noticeboard.","Please keep the stair door clear.");
                break;
            case Station.Directory:
                Note("TENANT GUIDE","4   Iris   /   Tarot      -      3   Apartments",
                    "2   Darius   /   Dice      -      1   Nadia   /   Groceries","Facing the stairs, left goes up and right goes down.");
                break;
            default:
                var root = VisitPage(BuildingLife.Name(who).ToUpperInvariant());
                Line(BuildingLife.Hours(who)+"    /    Now "+Minutes(Run.Clock.SecondsToday),90,true);
                Line(here ? BuildingLife.Greeting(who,watch) : "No answer. Come back during visiting hours.",35);
                if (here && point.Kind == Station.Door)
                    ButtonAt(root,"ACCEPT INVITATION",0,-36,338,()=> { point.gameObject.SetActive(false); Resume(); });
                else if(point.Kind == Station.Host && who==Resident.Nadia)
                    ButtonAt(root,"SHOP",0,-36,326,()=>Groceries());
                else Line(point.Kind == Station.Dice ? "Two dice lie on a wine-stained square of felt."
                    : point.Kind == Station.Tarot ? "The backs are worn to pale crescents." : "Visiting hours use the building clock.",-32);
                ButtonAt(root,"LEAVE   /   E OR ESC",0,-143,338,Resume);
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
