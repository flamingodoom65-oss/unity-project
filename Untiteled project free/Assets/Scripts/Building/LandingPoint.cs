using UnityEngine;

public enum Station { Host, Door, Directory, Mail, Board, Counter, Dice, Tarot, Exit }

public sealed class LandingPoint : MonoBehaviour, IInteractable
{
    internal Station Kind;
    internal Resident Person;
    internal Tenement Building;

    public string Prompt => Kind switch
    {
        Station.Host => "Talk to " + (Person == Resident.Elena ? "Elena" : Person.ToString()),
        Station.Door => "Knock / " + BuildingLife.Name(Person),
        Station.Board => "Building notices",
        Station.Mail => "Check mail",
        Station.Counter => "Shop",
        Station.Dice => "Dice table",
        Station.Tarot => "Card table",
        Station.Exit => "Entrance",
        _ => "Floor guide"
    };

    public void Interact(SurvivalStats user)
    {
        if (SessionMenu.Current) SessionMenu.Current.Visit(this);
    }
}
