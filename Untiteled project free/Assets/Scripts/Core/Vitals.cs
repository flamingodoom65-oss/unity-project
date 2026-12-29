using System;

[Serializable]
public sealed class Vitals
{
    public double Stamina, Hunger, Thirst, Sanity = 100, Comfort, Social = 50;
    public double LockSeconds, SprintSeconds, PauseDrain, DoseCooldown;
    [NonSerialized] internal Household House;
    public double Calm, Fright;
    bool Has(Card c) => House!=null && House.Cards.Active(c);
    public bool PoorSleep;
    public const int Warning = 35, Critical = 10;
    public double EffectiveSanity => Clamp(Sanity + Comfort + Calm - Fright - (Has(Card.Devil)?15:0));
    public double SleepModifier => PoorSleep ? 1.25 : 1;

    public Vitals() : this(100, 100, 100) { }

    public bool Valid() => Stamina == Clamp(Stamina) && Hunger == Clamp(Hunger)
        && Thirst == Clamp(Thirst) && Sanity == Clamp(Sanity) && Social == Clamp(Social)
        && Calm>=0 && Calm<=100 && Fright>=0 && Fright<=10
        && Comfort >= 0 && Comfort <= 25 && LockSeconds >= 0 && LockSeconds <= 20
        && PauseDrain>=0 && PauseDrain<=60 && DoseCooldown>=0 && DoseCooldown<=600
        && SprintSeconds >= 0 && SprintSeconds < 2;

    public Vitals(float stamina, float hunger, float thirst)
    {
        Stamina = Clamp(stamina);
        Hunger = Clamp(hunger);
        Thirst = Clamp(thirst);
    }

    public static double Clamp(double value) => Math.Max(0, Math.Min(100, value));

    // Integrate only the part of this frame actually spent below the threshold.
    static double CriticalTime(double value, double drain, double dt)
    {
        if (value < Critical) return dt;
        return drain > 0 ? Math.Max(0, dt - (value - Critical) / drain) : 0;
    }

    public void Advance(double dt, double hungerRate = 7d/60, double thirstRate = 9d/60)
    {
        if (dt <= 0) return;
        if (Has(Card.Empress)) thirstRate=0;
        if (Has(Card.Tower)) hungerRate*=1.5;
        Calm=Math.Max(0,Calm-dt/60);
        Fright=Math.Max(0,Fright-dt/12);
        double pressure = CriticalTime(Hunger, hungerRate, dt) * .5
                        + CriticalTime(Thirst, thirstRate, dt);
        if(PauseDrain>0)
        {
            double covered=Math.Min(dt,PauseDrain);
            pressure-=CriticalTime(Hunger,hungerRate,covered)*.5+CriticalTime(Thirst,thirstRate,covered);
            PauseDrain-=covered;
        }
        DoseCooldown=Math.Max(0,DoseCooldown-dt);
        Sanity = Clamp(Sanity - pressure * SleepModifier / 60);
        Hunger = Clamp(Hunger - hungerRate * dt);
        Thirst = Clamp(Thirst - thirstRate * dt);
        Comfort = Math.Max(0, Comfort - dt / 60);
        House?.Record.Observe(this);
    }

    public bool Sprint(bool requested, double dt, double drain = 100d/14, double recovery = 5)
    {
        if (dt <= 0) return false;
        if (!requested || LockSeconds > 0 || Stamina <= 0)
        {
            LockSeconds = Math.Max(0, LockSeconds - dt);
            Stamina = Clamp(Stamina + recovery * dt);
            return false;
        }

        double used = drain > 0 ? Math.Min(dt, Stamina / drain) : dt;
        Stamina = Clamp(Stamina - used * drain);
        SprintSeconds += used;
        int cost = (int)((SprintSeconds + .00001) / 2);
        SprintSeconds = Math.Max(0, SprintSeconds - 2 * cost);
        if (!Has(Card.Empress)) Thirst = Clamp(Thirst - cost);
        if (Stamina < .0001)
        {
            Stamina = 0;
            LockSeconds = 20;
            if (!Has(Card.Empress)) Thirst = Clamp(Thirst - 5);
        }
        House?.Record.Observe(this);
        return true;
    }
}
