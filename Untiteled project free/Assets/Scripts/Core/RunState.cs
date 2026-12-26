using System;

// A run owns its data across scene changes. Player preferences live outside it.
public sealed class RunState
{
    public int Seed { get; }
    public RunClock Clock { get; }
    public Random Roles { get; }
    public Random Events { get; }
    public Random Cosmetics { get; }
    public bool Paused { get; set; }
    public Vitals Stats { get; private set; }

    public RunState(int seed, double dayLength = 720)
    {
        Seed = seed;
        Clock = new RunClock(dayLength);
        var seeds = new Random(seed);
        Roles = new Random(seeds.Next());
        Events = new Random(seeds.Next());
        Cosmetics = new Random(seeds.Next());
    }

    public Vitals BindStats(float stamina, float hunger, float thirst) =>
        Stats ??= new Vitals(stamina, hunger, thirst);

    public void Tick(double seconds)
    {
        if (!Paused) Clock.Tick(seconds);
    }
}

public sealed class Vitals
{
    public float Stamina, Hunger, Thirst;
    public bool Exhausted;

    public Vitals(float stamina, float hunger, float thirst)
    {
        Stamina = stamina;
        Hunger = hunger;
        Thirst = thirst;
    }
}
