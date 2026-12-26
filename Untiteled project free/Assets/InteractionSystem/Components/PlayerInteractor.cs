using UnityEngine;

[RequireComponent(typeof(SurvivalStats))]
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] Transform playerCamera;
    [SerializeField, Min(0)] float interactionDistance = 3;
    [SerializeField] SurvivalHud hud;
    SurvivalStats stats;

    void Awake()
    {
        stats = GetComponent<SurvivalStats>();
        if (!hud) hud = FindFirstObjectByType<SurvivalHud>();
    }

    void LateUpdate()
    {
        IInteractable target = null;
        if (!GameInput.Blocked && Cursor.lockState == CursorLockMode.Locked && Application.isFocused &&
            Physics.Raycast(playerCamera.position, playerCamera.forward, out var hit,
                interactionDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            target = hit.collider.GetComponentInParent<IInteractable>();

        if (target != null && GameInput.UsePressed)
        {
            target.Interact(stats);
            target = null;
        }
        if (hud) hud.Focus(target?.Prompt);
    }
}
