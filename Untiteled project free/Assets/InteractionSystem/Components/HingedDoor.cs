using UnityEngine;

// The prefab's local origin is the hinge. The collider and all door parts turn together.
[RequireComponent(typeof(BoxCollider))]
public sealed class HingedDoor : MonoBehaviour, IInteractable
{
    [SerializeField] Transform model;
    [SerializeField] string[] parts;
    [SerializeField] SpatialSound latch;
    [SerializeField] AudioClip openSound, closeSound;
    [SerializeField] HomeChange state;
    [SerializeField] float openDegrees = -90f;
    [SerializeField, Min(1)] float degreesPerSecond = 135f;

    BoxCollider panel;
    CapsuleCollider player;
    Quaternion closed, open;
    bool opening, moving;

    public string Prompt => opening ? "Close door" : "Open door";

    void Awake()
    {
        panel = GetComponent<BoxCollider>();
        closed = transform.localRotation;
        open = closed * Quaternion.Euler(0, openDegrees, 0);
        foreach (string part in parts)
        {
            Transform mesh = model.Find(part);
            if (mesh) mesh.SetParent(transform, true);
            else Debug.LogError($"Missing door part {part} on {model.name}", this);
        }
    }

    void Start()
    {
        if (GameSession.Current && GameSession.Current.Run.Home.Changed(state))
        {
            opening = true;
            transform.localRotation = open;
        }
    }

    public void Interact(SurvivalStats user)
    {
        player = user.GetComponent<CapsuleCollider>();
        opening = !opening;
        moving = true;
    }

    void FixedUpdate()
    {
        if (!moving) return;
        var target = opening ? open : closed;
        var next = Quaternion.RotateTowards(transform.localRotation, target,
            degreesPerSecond * Time.fixedDeltaTime);
        var worldRotation = transform.parent.rotation * next;

        // Wait for the player to move clear instead of pushing them through a jamb.
        if (player && Physics.ComputePenetration(panel, transform.position, worldRotation,
            player, player.transform.position, player.transform.rotation, out _, out _)) return;

        // Only play when the door leaves or reaches the strike plate. A blocked
        // door or a change of direction halfway through the swing stays silent.
        bool wasClosed = transform.localRotation == closed;
        transform.localRotation = next;
        moving = next != target;
        if (!moving && GameSession.Current) GameSession.Current.Run.Home.Set(state, opening);
        if (latch && wasClosed != (next == closed))
        {
            var sound = opening ? openSound : closeSound;
            latch.Play(sound ? 1f : (opening ? 1.12f : .91f), sound);
        }
    }
}
