using UnityEngine;

// Both playable scenes have a session root. Never keep references to scene objects here.
[DefaultExecutionOrder(-500)]
public sealed class GameSession : MonoBehaviour
{
    [SerializeField] bool campaign;
    public bool Campaign => campaign;

    // Retain this debug preference across scene reloads, outside the player's save.
    internal bool ShowStats { get; private set; }
    [SerializeField, Min(1)] float secondsPerDay = 720f;
    [SerializeField, Min(0), Tooltip("Zero picks a random seed for each new run.")]
    int fixedSeed;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [SerializeField, Tooltip("Test the optional 5% adult hostility warning on new seeds.")]
    bool testHostile;
#endif

    public static GameSession Current { get; private set; }
    public string WakeMessage { get; set; }
    public RunState Run { get; private set; }
    public CollectionBook Collection { get; private set; }
    CollectionFile archive;
    public bool CollectionSaved { get; private set; } = true;
    public void SaveCollection() => CollectionSaved=archive!=null && archive.Save(Collection);
    public PlayerProfile Profile { get; private set; }
    public event System.Action<float> ActiveTick;
    public bool InputBlocked => Run.Paused || Time.frameCount == resumeFrame;
    int resumeFrame = -1;
    float previousScale, originalVolume;
    bool previousAudioPause;

    void Awake()
    {
        if (Current && Current != this)
        {
            Destroy(gameObject);
            return;
        }
        Current = this;
        ShowStats = !campaign;
        DontDestroyOnLoad(gameObject);
        originalVolume = AudioListener.volume;
        Profile = new PlayerProfile();
        if(campaign)
        {
            archive=new CollectionFile(Application.persistentDataPath);
            Collection=archive.Load();
        }
        AudioListener.volume = Profile.Volume;
        Run = NewRun(fixedSeed);
        Run.Home.Horror.Enabled=campaign;
    }

    RunState NewRun(int seed)
    {
        if (seed == 0) seed = new System.Random().Next(1, int.MaxValue);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        return new RunState(seed, Mathf.Max(1f, secondsPerDay), testHostile);
#else
        return new RunState(seed, Mathf.Max(1f, secondsPerDay));
#endif
    }

    void Update()
    {
        if (Current != this || InputBlocked || Time.deltaTime <= 0f) return;
        ActiveTick?.Invoke(Time.deltaTime);
        Run.Tick(Time.deltaTime);
    }

    public void SetPaused(bool paused)
    {
        if (Run.Paused == paused) return;
        Run.Paused = paused;
        if (paused)
        {
            previousScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }
        else
        {
            // Suppress the key or mouse motion used to close the menu.
            resumeFrame = Time.frameCount;
            Time.timeScale = previousScale;
            AudioListener.pause = previousAudioPause;
        }
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    internal void ToggleStats() => ShowStats = !ShowStats;

    public void Restart(int seed) => Wake(NewRun(seed), "");
#endif

    public void NewTenancy() => Wake(NewRun(0),Collection!=null && !Collection.NoEchoes &&
        Collection.Completed.Count>0 ? "Not again. I remember this ceiling." : "");

    public void Wake(RunState next, string message)
    {
        SetPaused(false);
        if(Collection!=null && Collection.Waiting)
        {
            Collection.Waiting=false;
            SaveCollection();
        }
        WakeMessage = message;
        Run = next;
        Run.Home.Horror.Enabled=campaign;
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        UnityEngine.SceneManagement.SceneManager.LoadScene(scene.buildIndex);
    }

    void OnDestroy()
    {
        if (Current != this) return;
        SetPaused(false);
        AudioListener.volume = originalVolume;
        Current = null;
    }
}
