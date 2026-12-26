using System;

// Skipping world time advances the calendar without generating missed gameplay ticks.
public sealed class RunClock
{
    public double DayLength { get; }
    public double ActiveSeconds { get; private set; }
    public double WorldSeconds { get; private set; }
    public int Day { get; private set; } = 1;
    public double SecondsToday => WorldSeconds - (Day - 1) * DayLength;

    public event Action<int> DayStarted;
    public event Action<int> ActiveMinuteCompleted;

    public RunClock(double dayLength)
    {
        if (dayLength < 1 || double.IsNaN(dayLength) || double.IsInfinity(dayLength))
            throw new ArgumentOutOfRangeException(nameof(dayLength));
        DayLength = dayLength;
    }

    internal void Restore(double world, double active)
    {
        WorldSeconds = world;
        ActiveSeconds = active;
        Day = (int)(world / DayLength) + 1;
    }

    public void Tick(double seconds)
    {
        if (seconds <= 0) return;
        // Split large steps so listeners see each minute on the right day.
        while (seconds > 0)
        {
            int nextMinute = (int)(ActiveSeconds / 60) + 1;
            double remaining = nextMinute * 60.0 - ActiveSeconds;
            double step = Math.Min(remaining, seconds);
            ActiveSeconds += step;
            SkipWorldTime(step);
            if (step == remaining) ActiveMinuteCompleted?.Invoke(nextMinute);
            seconds -= step;
        }
    }

    public void SkipWorldTime(double seconds)
    {
        if (seconds <= 0) return;
        double target = WorldSeconds + seconds;
        while (target >= Day * DayLength)
        {
            WorldSeconds = Day * DayLength;
            Day++;
            DayStarted?.Invoke(Day);
        }
        WorldSeconds = target;
    }
}
