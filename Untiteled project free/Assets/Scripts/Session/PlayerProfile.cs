using UnityEngine;

// Preferences persist between launches. Never store active run data in PlayerPrefs.
public sealed class PlayerProfile
{
    const string Prefix = "Untitled.Profile.";
    public float Volume { get; private set; } = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Volume", 1f));
    public float LookScale { get; private set; } = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Look", 1f), .2f, 2f);
    public int Distortion { get; private set; } = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Distortion", 100), 0, 100);
    public int FieldOfView { get; private set; } = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Fov", 60), 50, 100);

    public void ChangeVolume(int steps) => Volume = Mathf.Clamp01(Volume + .05f * steps);
    public void ChangeLook(int steps) => LookScale = Mathf.Clamp(LookScale + .1f * steps, .2f, 2f);
    public void ChangeDistortion(int steps) => Distortion = Mathf.Clamp(Distortion + 25 * steps, 0, 100);
    public void ChangeFov(int steps) => FieldOfView = Mathf.Clamp(FieldOfView + 5 * steps, 50, 100);

    public void Save()
    {
        PlayerPrefs.SetFloat(Prefix + "Volume", Volume);
        PlayerPrefs.SetFloat(Prefix + "Look", LookScale);
        PlayerPrefs.SetInt(Prefix + "Fov", FieldOfView);
        PlayerPrefs.SetInt(Prefix + "Distortion", Distortion);
        PlayerPrefs.Save();
    }
}
