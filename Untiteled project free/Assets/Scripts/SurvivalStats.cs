using UnityEngine;
using UnityEngine.Serialization;

public class SurvivalStats : MonoBehaviour
{
    public enum Meter { Stamina, Hunger, Thirst }

    [FormerlySerializedAs("stamina"), SerializeField, Range(0,100)] float initialStamina = 100;
    [FormerlySerializedAs("hunger"), SerializeField, Range(0,100)] float initialHunger = 100;
    [FormerlySerializedAs("thirst"), SerializeField, Range(0,100)] float initialThirst = 100;
    [Header("Points per second")]
    [Min(0)] public float staminaDrain = 9.5f, hungerDrain = 1.9f, thirstDrain = 2.85f;
    [Min(0)] public float staminaRecovery = 2.5f;

    Vitals values;
    GameSession session;

    void Awake()
    {
        session = GameSession.Current;
        values = session
            ? session.Run.BindStats(initialStamina, initialHunger, initialThirst)
            : new Vitals(initialStamina, initialHunger, initialThirst);
    }

    void OnEnable()
    {
        if (session) session.ActiveTick += DrainNeeds;
    }

    void OnDisable()
    {
        if (session) session.ActiveTick -= DrainNeeds;
    }

    void Update()
    {
        // Isolated player tests may run without a session clock.
        if (!session) DrainNeeds(Time.deltaTime);
    }

    void DrainNeeds(float dt)
    {
        values.Hunger = Mathf.Max(0, values.Hunger - hungerDrain * dt);
        values.Thirst = Mathf.Max(0, values.Thirst - thirstDrain * dt);
    }

    public bool UpdateSprint(bool wantsSprint, float dt)
    {
        if (values.Stamina <= 0) values.Exhausted = true;
        if (values.Stamina >= 10) values.Exhausted = false;
        bool running = wantsSprint && !values.Exhausted;
        values.Stamina = Mathf.Clamp(values.Stamina + (running ? -staminaDrain : staminaRecovery) * dt, 0, 100);
        return running;
    }

    public float Value(Meter meter) => meter switch
    {
        Meter.Hunger => values.Hunger,
        Meter.Thirst => values.Thirst,
        _ => values.Stamina
    };

    public void Restore(Meter meter, float amount)
    {
        float value = Mathf.Clamp(Value(meter) + amount, 0, 100);
        switch (meter)
        {
            case Meter.Hunger: values.Hunger = value; break;
            case Meter.Thirst: values.Thirst = value; break;
            case Meter.Stamina: values.Stamina = value; break;
        }
    }
}
