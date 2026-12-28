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
        int watch = BuildingLife.Watch(Run.Clock);
        var who = point.Person;
        bool here = BuildingLife.Here(who,watch);
        point.Building.Play(point.Kind,who);
        switch (point.Kind)
        {
            case Station.Board:
                Note("NOTICES",Run.Home.RentNotice(Run.Clock.Day),
                    "Mail and deliveries   /   Ground floor","The stairs are at the end of the hall.");
                break;
            case Station.Mail:
                Note("MAIL","No letters waiting.",Run.Home.RentNotice(Run.Clock.Day),"Return parcels to the shop counter.");
                break;
            case Station.Counter:
                Note("GROCERIES","Meals   $5 or $8      /      Water   $4",BuildingLife.Hours(who),"The fridge also accepts grocery orders.");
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
                Line(BuildingLife.Hours(who),90,true);
                Line(here ? BuildingLife.Greeting(who,watch) : "No answer. Come back during visiting hours.",35);
                if (here && point.Kind == Station.Door)
                    ButtonAt(root,"ACCEPT INVITATION",0,-36,338,()=> { point.gameObject.SetActive(false); Resume(); });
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
