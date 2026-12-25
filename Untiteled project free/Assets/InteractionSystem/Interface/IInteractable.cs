public interface IInteractable
{
    string Prompt { get; }
    void Interact(SurvivalStats user);
}
