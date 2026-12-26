using UnityEngine;

public sealed class LightSwitch : MonoBehaviour, IInteractable
{
    [SerializeField] Light lamp;
    public string Prompt => lamp.enabled ? "Light off" : "Light on";

    public void Interact(SurvivalStats user) => lamp.enabled = !lamp.enabled;
}
