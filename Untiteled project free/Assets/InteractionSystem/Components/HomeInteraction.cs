using UnityEngine;

public sealed class HomeInteraction : MonoBehaviour, IInteractable
{
    enum Use { Bed }
    [SerializeField] Use use;

    public string Prompt => "Sleep";
    public void Interact(SurvivalStats user)
    {
        if (use == Use.Bed && SessionMenu.Current) SessionMenu.Current.Bed();
    }
}
