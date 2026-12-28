// The first minute of the apartment clock is the start of the morning shift.
public enum Resident { Nadia, Darius, Mara, Elena, Victor, Alex, Iris }

public static class BuildingLife
{
    static readonly string[] Names = { "Nadia", "Darius", "Mara", "Elena & Luca", "Victor", "Alex", "Iris" };
    public static string Name(Resident person) => Names[(int)person];
    public static int Watch(RunClock time) => (int)(12 * time.SecondsToday / time.DayLength);
    public static bool Here(Resident who, int watch) => who switch
    {
        Resident.Nadia => watch < 9,
        Resident.Darius => watch >= 3 && watch < 11,
        Resident.Mara => watch >= 2 && watch < 9,
        Resident.Elena => watch < 2 || (watch >= 6 && watch < 10),
        Resident.Victor => watch >= 1 && watch < 8,
        Resident.Alex => watch == 0 || (watch >= 5 && watch < 11),
        Resident.Iris => watch >= 4,
        _ => false
    };
    public static string Hours(Resident who) => who switch
    {
        Resident.Nadia => "00-09   /   Self-service all night",
        Resident.Darius => "03-11   /   Takes the first shift off",
        Resident.Mara => "02-09   /   Morning walk",
        Resident.Elena => "00-02 and 06-10   /   Split shifts",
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
        Resident.Victor => "It only picks up the station if I stand here.",
        Resident.Alex => "The timer broke. Tell me if you smell burning.",
        _ => watch < 8 ? "Cut the deck where the corners are worn." : "Look at the wax. Whose face is that?"
    };
}
