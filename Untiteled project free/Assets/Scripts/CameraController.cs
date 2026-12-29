using UnityEngine;

public class CameraController : MonoBehaviour
{
    public float sensitivity = 400f;

    // Ignore tiny residual input without affecting normal mouse movement.
    private const float MouseDeadZone = 0.02f;

    private Transform player;
    private float xRotation;
    private float yaw;

    void Start()
    {
        if (!GameSession.Current || !GameSession.Current.Run.Paused) Cursor.lockState = CursorLockMode.Locked;
        player = transform.parent;
        xRotation = Mathf.Clamp(Mathf.DeltaAngle(0f, transform.localEulerAngles.x), -90f, 90f);
        yaw = player.eulerAngles.y;

        // Physics contacts must not rotate the player/camera. Mouse look still
        // controls the player's facing direction explicitly below.
        if (player.TryGetComponent<Rigidbody>(out var body))
        {
            body.angularVelocity = Vector3.zero;
            body.freezeRotation = true;
        }
    }

    void Update()
    {
        if (GameInput.Blocked || !Application.isFocused || Cursor.lockState != CursorLockMode.Locked)
            return;

        Vector2 look = GameInput.Look;
        float mouseX = look.x;
        float mouseY = look.y;

        if (Mathf.Abs(mouseX) < MouseDeadZone)
            mouseX = 0f;
        if (Mathf.Abs(mouseY) < MouseDeadZone)
            mouseY = 0f;

        float lookScale = sensitivity / 60f; // Mouse deltas already include frame time.

        if (GameSession.Current) lookScale *= GameSession.Current.Profile.LookScale;
        xRotation = Mathf.Clamp(xRotation - mouseY * lookScale, -90f, 90f);
        yaw = Mathf.Repeat(yaw + mouseX * lookScale, 360f);

        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        // Use the stored mouse-controlled yaw instead of accumulating rotation
        // from the player's current (potentially physics-affected) transform.
        player.rotation = Quaternion.Euler(0f, yaw, 0f);
    }
}
