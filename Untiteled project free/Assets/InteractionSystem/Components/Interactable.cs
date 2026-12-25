using UnityEngine;

public class Interactable : MonoBehaviour, IInteractable
{
    [SerializeField] string prompt = "Eat apple";
    [SerializeField] SurvivalStats.Meter meter = SurvivalStats.Meter.Hunger;
    [SerializeField, Min(0)] float amount = 20;
    public string Prompt => prompt;

    public void Interact(SurvivalStats user)
    {
        user.Restore(meter, amount);
        gameObject.SetActive(false);
    }
}
