public static partial class Neighbourhood
{
    public static Product Favourite(Resident who) => who switch
    {
        Resident.Mara or Resident.Alex or Resident.Iris => Product.Water,
        Resident.Elena or Resident.Nadia => Product.Healthy,
        _ => Product.Gift
    };

    // Stable keys for translation and future voice work. Within a set the day picks a
    // starting line, so opening the same menu repeatedly cannot reroll a reaction.
    public enum Topic { Hello, Warm, Cold, Talk, Gift, Context, Later, Boundary, Favour, Echo }

    public static string Line(Resident who,Topic topic,int index)
    {
        var lines=Voices[(int)who][(int)topic];
        return lines[index%lines.Length];
    }

    public static string Welcome(Resident who, Household home,int day,int watch)
    {
        var standing=home.People.Standing[(int)who];
        var topic=standing==Disposition.Friendly ? Topic.Warm : standing==Disposition.Angry ? Topic.Cold : Topic.Hello;
        if(who==Resident.Luca && topic==Topic.Cold) topic=Topic.Hello;
        // The current mood changes the line without altering long-term standing.
        return Line(who,topic,day-1+watch/3+(day+(int)who*3+watch/2)%5);
    }

    public static string Talk(Resident who,int day,int watch)
    {
        if (day>=7 && watch>=8) return Line(who,Topic.Echo,day);
        if (day>=5 && day%2==1) return Line(who,Topic.Later,day/2);
        return Line(who,Topic.Talk,day-1+watch/4);
    }

    // Neutral, friendly, angry, small talk, gift, context, later, boundary, favour, atmosphere.
    static readonly string[][][] Voices =
    {
        // Nadia / Practical, counting aloud under her breath.
        new[]
        {
            new[] { "Put the basket here.", "Give me half a minute.", "Mind the wet patch by the milk.", "Did the lift wake you too?", "I'm listening. I'm also counting." },
            new[] { "There you are. How was work?", "I kept the good bread back for you.", "Tell me something that isn't a price.", "I was hoping you'd come down.", "Pull that stool over. Take the weight off." },
            new[] { "Cash or card. That's all today.", "The counter is open. I'm busy.", "No questions about my books.", "You can still use the till.", "I'd like some quiet, please." },
            new[] { "My dad ran this place before the flats went up.", "Hot food beats a biscuit on a long shift.", "I keep a novel behind the scales.", "Darius pays in coins. I count them twice.", "The bakery van still comes on Sundays." },
            new[] { "I'll eat before the rush. Thank you.", "That's thoughtful. Here, take your bag back.", "One is plenty. Save it for yourself." },
            new[] { "We sign for each crate, even the empty ones.", "An invoice tells you where a thing went.", "The postman uses a different book from mine." },
            new[] { "I finally finished that novel. Terrible ending.", "The driver asked after you this morning.", "Next week I might shut early for once." },
            new[] { "I don't discuss other people's shopping.", "You've seen the till. Leave my notes alone." },
            new[] { "Pin up my delivery times.", "Put up a card asking for empty crates." },
            new[] { "I sold that same dented tin yesterday.", "Sometimes I know your total before you do." },
        },
        // Darius / Big laugh that stops when the ledger opens.
        new[]
        {
            new[] { "House rules are on the wall.", "Watch your cuffs on the felt.", "I was just putting tea on.", "Mind the dice under your feet.", "Sit. Or don't. Your call." },
            new[] { "My lucky spectator!", "Your chair's still warm.", "Help me settle a bet about soup.", "I saved you a corner piece.", "Finally, someone who laughs at my jokes." },
            new[] { "We're closed to you today.", "Go on. Leave the book alone.", "Don't make this another argument.", "I need a break from you.", "You know where the stairs are." },
            new[] { "I can roll sixes all night in my sleep.", "I miss the old darts league.", "My sauce takes all morning.", "Biscuits are the only safe bet here.", "That table used to be twice this long." },
            new[] { "Proper table snacks. Perfect.", "I'll share it with the regulars.", "You're spoiling us. Keep that one." },
            new[] { "A pencil mark isn't a debt.", "Only the captain has the key to that cabinet.", "The chalk is for keeping score." },
            new[] { "I taught Nadia to shuffle. Big mistake.", "We had a full table again last night.", "I still haven't paid for that trophy." },
            new[] { "Ask before touching my scorebook.", "My guests deserve their privacy." },
            new[] { "Post the darts practice sheet.", "Pin up a notice about my lost die." },
            new[] { "That die keeps landing on the same crack.", "I could swear we already finished this hand." },
        },
        // Mara / Quiet, with a precise dry delivery.
        new[]
        {
            new[] { "Oh. I thought that was the post.", "Give me a second to close this.", "Sorry, there's soil everywhere.", "Is my sleeve green again?", "I can talk for a bit." },
            new[] { "Come see the new leaf.", "I drew you. Mostly your shoes.", "I was saving you a seat.", "I like the quiet when you're here.", "I have a joke. It's very short." },
            new[] { "Please give me some space.", "I don't want company right now.", "I'm keeping the chain on.", "I need a quiet day.", "Can we talk another time?" },
            new[] { "The market sends the bent stems home with me.", "I sketch the stairs before anyone wakes up.", "I put a little water aside for cuttings.", "The fern has survived three landlords.", "I draw hands when I can't sleep." },
            new[] { "Fresh water. My cuttings will thank you.", "Oh. You thought of me?", "One present was lovely. Keep the next." },
            new[] { "I draw the same corner in different light.", "Pencil washes off a door. Ink doesn't.", "I keep a date on every page." },
            new[] { "The fern's got a new shoot. Against all odds.", "I finally drew a face I like.", "I think I'll try the roof next week." },
            new[] { "Please don't turn the page.", "I said I didn't want to show you that." },
            new[] { "Put up my plant exchange card.", "Pin up a sketch of the missing plant pot." },
            new[] { "I have two drawings dated tomorrow.", "I keep drawing a door that isn't there." },
        },
        // Elena / Quick and warm, direct about family boundaries.
        new[]
        {
            new[] { "Keys, bag, lunch. What have I missed?", "I've got a minute before work.", "Watch out for the little train.", "I'm still in my work shoes.", "Is the tap running upstairs again?" },
            new[] { "You're a welcome sight.", "Come warm your hands.", "I have a story from the shop for you.", "Thanks for looking out for us.", "Sit down before I give you a chore." },
            new[] { "We need the evening to ourselves.", "I'm not opening up today.", "I asked you for some privacy.", "Leave it for another time.", "Please don't wait around." },
            new[] { "I put my keys in the fridge last night.", "A proper meal is a rare luxury after work.", "We take the long way back from school.", "The blue bag is for groceries.", "I used to mend clocks with my father." },
            new[] { "That's dinner sorted. Thank you.", "How kind. I'll put it away.", "We've got enough for today." },
            new[] { "The train stops wherever the bags are.", "Every key is for something at work.", "I write everything down or it gets forgotten." },
            new[] { "I'm on mornings again next week.", "We finally found the missing wheel.", "I got one whole afternoon off." },
            new[] { "Please don't look through our things.", "Family business stays here." },
            new[] { "Post the lost mitten notice.", "Pin up the school bake sale card." },
            new[] { "That kitchen clock loses the same minute.", "I remember this rain from last week." },
        },
        // Victor / Low voice, a beat before the punchline.
        new[]
        {
            new[] { "There goes the aerial again.", "Did you catch the forecast?", "You missed the news.", "Mind the cord, will you?", "Good. Another pair of ears." },
            new[] { "My favourite interruption.", "I'll turn it down for you.", "Sit near the good speaker.", "Got time for a story about a ferry?", "The old set sounds better with company." },
            new[] { "Can't hear a word with all this noise.", "You again. Not today.", "Give an old man a break.", "Leave my post alone.", "I'd rather listen to the static." },
            new[] { "I collect the post before the rush.", "Biscuits go best with the shipping news.", "I used to patch the pipes in this place.", "The north wind whistles in the letter slot.", "My sister still sends postcards." },
            new[] { "The crisp kind! You've got taste.", "Didn't have to do that. Thanks.", "One will do. Doctor's orders." },
            new[] { "The radio clock runs four minutes slow.", "Letters get sorted twice on this street.", "A forecast at dawn is good until noon." },
            new[] { "My sister made the crossing after all.", "The postman knows my name now.", "They've stopped reading the tides." },
            new[] { "That's my mail. Hands off.", "Don't touch the dial again." },
            new[] { "Post the ferry timetable.", "Put up my radio repair card." },
            new[] { "I know the news before they read it.", "The same gull calls at the end of every forecast." },
        },
        // Alex / Polite, succinct, noticeably more relaxed over food.
        new[]
        {
            new[] { "Just getting the lid back on.", "Sorry, long commute.", "Is the light flickering again?", "Can you smell onions in the hall?", "I'm between timers." },
            new[] { "You made it in time for soup.", "Come help me name this recipe.", "I kept you the crossword.", "Good to see a familiar face.", "I was wondering how your week went." },
            new[] { "I'm off the clock.", "Please respect my time.", "I'm not having visitors.", "I've got nothing else to say.", "Let's leave it there." },
            new[] { "The bus driver knows my stop now.", "A bottle of water saves the walk to work.", "Stock gets better the second day.", "I fold paper birds on the bus.", "I work in a room full of broken printers." },
            new[] { "Perfect for the commute. Thanks.", "Cheers. I'll put it by my bag.", "I've got one already. Hold on to that." },
            new[] { "I set a timer for every batch.", "The bag is full of dull office forms.", "I eat late when the bus breaks down." },
            new[] { "I entered a puzzle contest at work.", "I've started walking home again.", "The soup finally tastes like my mum's." },
            new[] { "My case stays closed.", "Don't go through my work things." },
            new[] { "Pin up the revised bus times.", "Post my crossword club invitation." },
            new[] { "The bus ticket has yesterday's date again.", "I made this soup last night. Where did it go?" },
        },
        // Iris / Deliberate, soft, with a hint of amusement.
        new[]
        {
            new[] { "Come in out of the draught.", "Mind the soft wax.", "The table is clear.", "Leave the cards face down.", "I was wondering who'd knock." },
            new[] { "The room warms when you arrive.", "Sit with me for a while.", "I set aside a crooked candle for you.", "You have a gift for arriving on time.", "I've missed our silences." },
            new[] { "No readings today.", "I need the room to myself.", "You've had your answer.", "Enough questions.", "Let the candles cool." },
            new[] { "Wax comes out with brown paper.", "I keep water beside an open flame.", "That deck belonged to a tram conductor.", "I bind books when the room is quiet.", "My rings used to be curtain hooks." },
            new[] { "Good. A little safety for the candles.", "I'll find a home for it.", "A second gift can wait." },
            new[] { "Symbols help me sort the repairs.", "The backs are printed in pairs.", "A bent corner can mean a hundred things." },
            new[] { "One last card to mend.", "I sold my blue deck to a sailor.", "I've run out of gold thread again." },
            new[] { "Only I turn these pages.", "You may ask. You may not pry." },
            new[] { "Post a request for scrap paper.", "Pin up my candle return list." },
            new[] { "Something has moved the candle back.", "That fold in your sleeve looks familiar." },
        },
        // Luca / Bright and distracted, always with Elena.
        new[]
        {
            new[] { "The train's early!", "Do you like red engines?", "Mum says I can say hello.", "I can count the steps now.", "Look at my ticket!" },
            new[] { "I saved you a window seat.", "You're the conductor today!", "You can pick the next stop.", "My train knows you.", "I drew you a ticket." },
            new[] { "Hi.", "I'm drawing.", "I'm with Mum.", "Hello.", "It's playtime." },
            new[] { "The blue train goes to the moon.", "I made a platform out of boxes.", "Biscuits look just like wheels.", "I like drawing windows.", "Mum packs my pencils in a tin." },
            new[] { "Mum and I can share these!", "Thanks! I'll show Mum.", "We already got one today." },
            new[] { "The next stop is the kitchen.", "I put stars on the roof.", "Mum has a ticket too." },
            new[] { "I drew another carriage.", "The express has a new bell.", "I can spell station now." },
            new[] { "Time for homework.", "I'm playing with Mum." },
            new[] { "My train has a new route.", "The blue engine needs a rest." },
            new[] { "The train goes round and round.", "I know this part of the story." },
        },
    };
}
