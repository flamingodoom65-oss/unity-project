using UnityEngine;

// Preferences persist between launches. Never store active run data in PlayerPrefs.
public sealed class PlayerProfile
{
    const string Prefix = "Untitled.Profile.";
    public float Volume { get; private set; } = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Volume", 1f));
    public int Effects { get; private set; } = Mathf.Clamp(PlayerPrefs.GetInt(Prefix+"Effects",100),0,100);
    public void ChangeEffects(int steps)=>Effects=Mathf.Clamp(Effects+10*steps,0,100);
    public float LookScale { get; private set; } = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Look", 1f), .2f, 2f);
    public int Distortion { get; private set; } = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Distortion", 100), 0, 100);
    public int FieldOfView { get; private set; } = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Fov", 60), 50, 100);

    public bool Reduced { get; private set; } = PlayerPrefs.GetInt(Prefix+"Reduced",0)==1;
    public bool Captions { get; private set; } = PlayerPrefs.GetInt(Prefix+"Captions",1)==1;
    public int Timing { get; private set; } = Mathf.Clamp(PlayerPrefs.GetInt(Prefix+"Timing",1),0,2);
    public void ToggleReduced()=>Reduced=!Reduced;
    public void ToggleCaptions()=>Captions=!Captions;
    public void CycleTiming()=>Timing=(Timing+1)%3;

    public void ChangeVolume(int steps) => Volume = Mathf.Clamp01(Volume + .05f * steps);
    public void ChangeLook(int steps) => LookScale = Mathf.Clamp(LookScale + .1f * steps, .2f, 2f);
    public void ChangeDistortion(int steps) => Distortion = Mathf.Clamp(Distortion + 25 * steps, 0, 100);
    public void ChangeFov(int steps) => FieldOfView = Mathf.Clamp(FieldOfView + 5 * steps, 50, 100);

    public void Save()
    {
        PlayerPrefs.SetInt(Prefix+"Effects",Effects);
        PlayerPrefs.SetFloat(Prefix + "Volume", Volume);
        PlayerPrefs.SetFloat(Prefix + "Look", LookScale);
        PlayerPrefs.SetInt(Prefix + "Fov", FieldOfView);
        PlayerPrefs.SetInt(Prefix + "Distortion", Distortion);
        PlayerPrefs.SetInt(Prefix+"Reduced",Reduced?1:0);
        PlayerPrefs.SetInt(Prefix+"Captions",Captions?1:0);
        PlayerPrefs.SetInt(Prefix+"Timing",Timing);
        PlayerPrefs.Save();
    }
}
