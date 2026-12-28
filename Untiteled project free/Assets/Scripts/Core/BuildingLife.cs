// Serialized IDs. The first seven are the adults supported by the original job saves.
public enum Resident { Nadia, Darius, Mara, Elena, Victor, Alex, Iris, Luca }
public enum Place { Home, Hall, Post, Shop, Street, Work, Asleep }

public readonly struct Routine
{
    public readonly Place Where;
    public readonly string Activity;
    public bool Visible => Where != Place.Work && Where != Place.Asleep;
    public Routine(Place where, string activity) { Where = where; Activity = activity; }
}

public static class BuildingLife
{
    public const int Adults = 7;
    public static bool Adult(Resident person) => (uint)person < Adults;
    public static string Name(Resident person) => person == Resident.Elena ? "Elena & Luca" : person.ToString();
    public static int Watch(RunClock time) => (int)(12 * time.SecondsToday / time.DayLength);
    public static bool Here(Resident who, int watch) => At(who,watch).Where == Place.Home;

    // Home also means the shopkeeper's counter and the two public parlours.
    public static Routine At(Resident who, int watch)
    {
        Routine home(string action) => new Routine(Place.Home,action);
        var asleep = new Routine(Place.Asleep,"Lights out");
        switch (who)
        {
            case Resident.Mara:
                if (watch == 0) return new Routine(Place.Hall,"Sketching the stairwell fern");
                if (watch == 1) return new Routine(Place.Street,"Back from the flower market");
                if (watch < 9) return home(watch < 5 ? "Sketching by the window" : "Reading a field guide");
                return asleep;
            case Resident.Victor:
                if (watch == 0) return new Routine(Place.Post,"Sorting the morning post");
                if (watch < 8) return home(watch < 3 ? "Reading his letters" : "Tuning the weather band");
                return asleep;
            case Resident.Alex:
                if (watch == 0) return home("Packing lunch");
                if (watch == 1) return new Routine(Place.Hall,"Leaving for the office");
                if (watch < 4) return new Routine(Place.Work,"At the office");
                if (watch == 4) return new Routine(Place.Street,"Back from the office");
                if (watch < 11) return home(watch < 8 ? "Simmering stock" : "Folding paper puzzles");
                return asleep;
            case Resident.Elena:
            case Resident.Luca:
                bool child = who == Resident.Luca;
                if (watch < 2) return home(child ? "Drawing a train" : "Packing school lunches");
                if (watch == 2) return new Routine(Place.Hall,child ? "Walking with Mum" : "Walking Luca to school");
                if (watch < 5) return new Routine(Place.Work,child ? "At school" : "On shift");
                if (watch == 5) return new Routine(Place.Shop,child ? "Shopping with Mum" : "Collecting groceries");
                if (watch < 10) return home(child ? "Building a toy station" : "Checking homework");
                return asleep;
            case Resident.Nadia:
                if (watch < 9) return home(watch < 3 ? "Checking deliveries" : watch < 6 ? "Counting change" : "Reading at the till");
                return watch == 9 ? new Routine(Place.Post,"Posting invoices") : asleep;
            case Resident.Darius:
                if (watch == 2) return new Routine(Place.Shop,"Buying snacks for the table");
                return watch >= 3 && watch < 11 ? home(watch < 6 ? "Balancing the ledger" : "Polishing dice") : asleep;
            case Resident.Iris:
                if (watch == 3) return new Routine(Place.Hall,"Collecting candle stubs");
                return watch >= 4 ? home(watch < 8 ? "Mending the deck" : "Tending the candles") : asleep;
            default: return asleep;
        }
    }

    public static string Hours(Resident who) => who switch
    {
        Resident.Nadia => "00-09   /   Self-service all night",
        Resident.Darius => "03-11   /   Takes the first shift off",
        Resident.Mara => "02-09   /   Morning walk",
        Resident.Elena or Resident.Luca => "00-02 and 06-10   /   Split shifts",
        Resident.Victor => "01-08   /   Collects the morning post",
        Resident.Alex => "00-01 and 05-11   /   Office hours",
        _ => "04-12   /   Candles after 08"
    };

    public static string Greeting(Resident who, int watch) => who switch
    {
        Resident.Nadia => watch < 3 ? "Give me a second. Milk goes behind the water." : "Leave the basket here. Keep your receipt.",
        Resident.Darius => watch < 6 ? "Counting up last night. Pull up a chair." : "The green felt used to be a billiard table.",
        Resident.Mara => "The plant by the lift died. I still draw it.",
        Resident.Elena => watch < 2 ? "We're just heading out." : "Shoes by the door. Luca's doing homework.",
        Resident.Luca => watch < 2 ? "Want to see my train?" : "The express stops here for sandwiches.",
        Resident.Victor => "It only picks up the station if I stand here.",
        Resident.Alex => "The timer broke. Tell me if you smell burning.",
        _ => watch < 8 ? "Cut the deck where the corners are worn." : "Look at the wax. Whose face is that?"
    };
}
