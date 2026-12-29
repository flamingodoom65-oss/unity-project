using System;

// Small deterministic game streams. Each checkpoint records the next draw directly.
public sealed class RunRandom
{
    public uint State { get; private set; }

    public RunRandom(uint state) => State = state == 0 ? 1u : state;

    public int Next()
    {
        uint x = State;
        x ^= x << 13;
        x ^= x >> 17;
        x ^= x << 5;
        State = x;
        return (int)(x >> 1);
    }
}

public sealed class RunState
{
    public int Seed { get; }
    public RunClock Clock { get; }
    public RunRandom Roles { get; private set; }
    public RunRandom Events { get; private set; }
    public RunRandom Work { get; private set; }
    public RunRandom Cosmetics { get; private set; }
    public RunRandom Chance { get; private set; }
    public bool Paused { get; set; }
    public Vitals Stats { get; private set; }
    public Household Home { get; private set; } = new Household();

    public RunState(int seed, double dayLength = 720, bool testHostile = false)
    {
        Seed = seed;
        Clock = new RunClock(dayLength);
        var seeds = new Random(seed);
        Roles = new RunRandom((uint)seeds.Next());
        Events = new RunRandom((uint)seeds.Next());
        Cosmetics = new RunRandom((uint)seeds.Next());
        Work = new RunRandom((uint)seeds.Next());
        Chance = new RunRandom((uint)seeds.Next());
        Home.Case=CaseFile.Draw(Roles,testHostile);
        Home.Record.Id=Guid.NewGuid().ToString("N");
        Clock.ActiveMinuteCompleted += _ => Home.Horror.Minute(this);
        Clock.DayStarted += day => Home.StartDay(day, Stats);
    }

    internal RunState(Checkpoint data) : this(data.Seed, data.DayLength)
    {
        Clock.Restore(data.World, data.Active);
        Roles = new RunRandom(data.Roles);
        Events = new RunRandom(data.Events);
        Cosmetics = new RunRandom(data.Cosmetics);
        if (data.Work != 0) Work = new RunRandom(data.Work);
        if (data.Chance!=0) Chance = new RunRandom(data.Chance);
        Home = data.Home;
        if (data.Version==1)
        {
            // Legacy runs never drew roles. Continue their recorded stream exactly once.
            Home.Case=CaseFile.Draw(Roles);
            Home.Case.Review(Home.Desk.Suspicion,Clock.Day);
        }
        // A pre-building checkpoint may carry debt without a deadline.
        if (Home.Arrears>0 && Home.EvictionDay==0)
        {
            Home.EvictionDay=Clock.Day+1;
            Home.NoticeRead=0;
        }
        if(string.IsNullOrEmpty(Home.Record.Id))
        {
            // Derive a stable identity for saves written before run IDs existed.
            Home.Record.Id="legacy-"+Seed;
            Home.Record.PartialHistory=true;
            Home.Record.RentLate=Clock.Day>=30;
            Home.Record.Played=Home.Cards.Seen!=0 || Home.Desk.Mastery>0;
            Home.Record.Risk(1,Home.Desk.Suspicion,Clock.Day,"Earlier district record");
        }
        Stats = data.Stats;
        Home.Record.Observe(Stats);
        Stats.House = Home;
    }

    public Vitals BindStats(float stamina, float hunger, float thirst)
    {
        Stats ??= new Vitals(stamina, hunger, thirst);
        Stats.House=Home;
        Home.Record.Observe(Stats);
        return Stats;
    }

    public void Tick(double seconds)
    {
        if (Paused) return;
        Home.Record.Observe(Stats);
        Clock.Tick(seconds);
        Home.Horror.Expire(Clock.ActiveSeconds);
    }

    public bool GoodRest => Stats.Hunger >= Vitals.Critical && Stats.Thirst >= Vitals.Critical;
    public double RestGain => GoodRest && Home.LastRestDay != Clock.Day
        ? Math.Min(2, 100 - Stats.Sanity) : 0;

    public void Sleep(int minutes)
    {
        if (minutes < 3 || minutes > 6) throw new ArgumentOutOfRangeException(nameof(minutes));
        Home.Record.Observe(Stats);
        Home.Horror.Finish("Restored by sleep.");
        Stats.PoorSleep = !GoodRest;
        Stats.Sanity += RestGain;
        if (GoodRest) Home.LastRestDay = Clock.Day;
        Stats.Stamina = 100;
        Stats.LockSeconds = 0;
        Clock.SkipWorldTime(minutes * 60);
    }
}
