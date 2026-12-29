using UnityEngine;

public enum Station { Host, Door, Directory, Mail, Board, Counter, Dice, Tarot, Exit, Mop, Spill, Parcel, Phone, Keepsake, Tank }

public sealed class LandingPoint : MonoBehaviour, IInteractable
{
    internal Station Kind;
    internal TaskSite Site;
    internal int Floor;
    internal Resident Person;
    internal Tenement Building;
    internal NeighbourDoor Door;

    public string Prompt => Kind switch
    {
        Station.Host => "Talk to " + (Person == Resident.Elena ? "Elena" : Person.ToString()),
        Station.Door => Door.Prompt,
        Station.Keepsake => "Look at " + Neighbourhood.ObjectName(Person),
        Station.Board => "Building notices",
        Station.Mail => "Check mail",
        Station.Mop => "Take mop",
        Station.Spill => "Clean spill",
        Station.Parcel => "Parcel shelf",
        Station.Phone => "Call box",
        Station.Counter => "Shop",
        Station.Dice => "Dice table",
        Station.Tarot => "Card table",
        Station.Tank => "Feed the ribbon snake",
        Station.Exit => "Entrance",
        _ => "Floor guide"
    };

    public void Interact(SurvivalStats user)
    {
        if (Door && Door.Use(user)) return;
        if (SessionMenu.Current) SessionMenu.Current.Visit(this);
    }
}
