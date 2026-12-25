using UnityEngine;

[RequireComponent(typeof(SurvivalStats))]
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] Transform playerCamera;
    [SerializeField, Min(0)] float interactionDistance = 3;
    [SerializeField] SurvivalHud hud;
    SurvivalStats stats;

    void Awake() => stats = GetComponent<SurvivalStats>();

    void LateUpdate()
    {
        IInteractable target = null;
        if (Cursor.lockState == CursorLockMode.Locked && Application.isFocused &&
            Physics.Raycast(playerCamera.position, playerCamera.forward, out var hit,
                interactionDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            target = hit.collider.GetComponentInParent<IInteractable>();

        if (target != null && Input.GetKeyDown(KeyCode.E))
        {
            target.Interact(stats);
            target = null;
        }
        hud.Focus(target?.Prompt);
    }
}
