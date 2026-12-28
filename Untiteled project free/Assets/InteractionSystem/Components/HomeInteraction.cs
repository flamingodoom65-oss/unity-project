using UnityEngine;

public sealed class HomeInteraction : MonoBehaviour, IInteractable
{
    enum Use { Bed, Fridge, Computer, Notebook }
    [SerializeField] Use use;

    public string Prompt => use switch
    {
        Use.Bed => "Sleep",
        Use.Fridge => "Fridge",
        Use.Notebook => "Read notebook",
        _ => "Computer"
    };

    public void Interact(SurvivalStats user)
    {
        if (!SessionMenu.Current) return;
        if (use == Use.Bed) SessionMenu.Current.Bed();
        else if (use == Use.Fridge) SessionMenu.Current.Inventory(true);
        else if (use == Use.Notebook) SessionMenu.Current.Notebook();
        else SessionMenu.Current.Computer();
    }
}
