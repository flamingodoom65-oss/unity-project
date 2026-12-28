public static partial class Neighbourhood
{
    public static string ObjectName(Resident who) => who switch
    {
        Resident.Mara => "sketchbook", Resident.Victor => "shortwave radio",
        Resident.Elena => "toy station", _ => "stockpot"
    };

    public static string Detail(Resident who) => who switch
    {
        Resident.Mara => "Every study of the fern includes my door in the background.",
        Resident.Victor => "His dial is marked with the same four times every day.",
        Resident.Elena => "The toy station has a timetable for every flat.",
        Resident.Alex => "A kitchen timer is wired to a light above the stove.",
        Resident.Nadia => "She keeps a second copy of every receipt.",
        Resident.Darius => "There are columns of initials in his ledger.",
        _ => "Seven lines in her notebook. Each has a different symbol."
    };
    public static string Explanation(Resident who) => who switch
    {
        Resident.Mara => "The door frame is straight. It helps me get the angles right.",
        Resident.Victor => "Marine forecasts. My sister still takes the ferry.",
        Resident.Elena => "Luca runs a train service for everyone's shopping bags.",
        Resident.Alex => "I wear headphones. The lamp tells me when to skim the stock.",
        Resident.Nadia => "Without a second copy I have to pay for every lost parcel.",
        Resident.Darius => "Our darts league. We still owe Victor a trophy.",
        _ => "Seven ways to mend a torn card. I collect old decks."
    };
}
