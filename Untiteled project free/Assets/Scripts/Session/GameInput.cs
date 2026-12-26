using UnityEngine;

// Keep the existing desktop bindings in one place. Menu keys work even while paused.
public static class GameInput
{
    public static bool BagPressed => Input.GetKeyDown(KeyCode.I);
    public static bool PausePressed => Input.GetKeyDown(KeyCode.Escape);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public static bool DeveloperPressed => Input.GetKeyDown(KeyCode.F1);
#endif
    public static bool Blocked => Time.timeScale == 0 ||
        (GameSession.Current && GameSession.Current.InputBlocked);

    public static Vector2 Move => new Vector2(Axis(KeyCode.D, KeyCode.A),
        Axis(KeyCode.W, KeyCode.S)).normalized;
    public static bool Sprint => Input.GetKey(KeyCode.LeftShift);
    public static bool Crouch => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
    public static bool JumpPressed => Input.GetKeyDown(KeyCode.Space);
    public static bool UsePressed => Input.GetKeyDown(KeyCode.E);
    public static Vector2 Look => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));

    static int Axis(KeyCode positive, KeyCode negative) =>
        (Input.GetKey(positive) ? 1 : 0) - (Input.GetKey(negative) ? 1 : 0);
}
