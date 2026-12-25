using UnityEngine;

public class SurvivalStats : MonoBehaviour
{
    public enum Meter { Stamina, Hunger, Thirst }
    [Range(0,100)] public float stamina = 100, hunger = 100, thirst = 100;
    [Min(0)] public float staminaDrain = 10, hungerDrain = 2, thirstDrain = 3;
    bool exhausted;

    public bool Tick(bool wantsSprint, float dt)
    {
        if (stamina <= 0) exhausted = true;
        if (stamina >= 10) exhausted = false;
        bool running = wantsSprint && !exhausted;
        stamina = Mathf.Clamp(stamina + (running ? -1f : .25f) * staminaDrain * dt, 0, 100);
        hunger = Mathf.Max(0, hunger - hungerDrain * dt);
        thirst = Mathf.Max(0, thirst - thirstDrain * dt);
        return running;
    }

    public float Value(Meter meter) => meter switch
    {
        Meter.Hunger => hunger,
        Meter.Thirst => thirst,
        _ => stamina
    };

    public void Restore(Meter meter, float amount)
    {
        float value = Mathf.Clamp(Value(meter) + amount, 0, 100);
        switch (meter)
        {
            case Meter.Hunger: hunger = value; break;
            case Meter.Thirst: thirst = value; break;
            case Meter.Stamina: stamina = value; break;
        }
    }
}
