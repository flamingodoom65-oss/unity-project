using UnityEngine;

public sealed class LightSwitch : MonoBehaviour, IInteractable
{
    [SerializeField] Light lamp;
    public string Prompt => lamp.enabled ? "Light off" : "Light on";

    [SerializeField] HomeChange state;

    void Start()
    {
        if (GameSession.Current && GameSession.Current.Run.Home.Changed(state)) lamp.enabled = false;
    }

    public void Interact(SurvivalStats user)
    {
        lamp.enabled = !lamp.enabled;
        if (user && user.TryGetComponent<PlayerSounds>(out var sounds)) sounds.SwitchLight(lamp.enabled);
        if (GameSession.Current) GameSession.Current.Run.Home.Set(state, !lamp.enabled);
    }
}
