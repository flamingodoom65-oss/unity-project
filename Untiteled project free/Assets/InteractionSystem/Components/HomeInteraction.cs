using UnityEngine;

public sealed class HomeInteraction : MonoBehaviour, IInteractable
{
    enum Use { Bed, Fridge }
    [SerializeField] Use use;

    public string Prompt => use == Use.Bed ? "Sleep" : "Fridge";
    public void Interact(SurvivalStats user)
    {
        if (!SessionMenu.Current) return;
        if (use == Use.Bed) SessionMenu.Current.Bed();
        else SessionMenu.Current.Inventory(true);
    }
}
