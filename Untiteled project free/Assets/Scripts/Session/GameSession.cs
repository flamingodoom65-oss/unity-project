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
    public string Recovery => archive?.Recovery ?? "";
    public bool CollectionSaved { get; private set; } = true;
    public void SaveCollection() => CollectionSaved=archive!=null && archive.Save(Collection);
    int originalSync,originalRate;
    public DisplayChoice Video { get; private set; }
    public void ApplyVideo(DisplayChoice choice)
    {
        Video=choice;
        choice.Apply(originalSync,originalRate);
    }
    public PlayerProfile Profile { get; private set; }
    public FrameSample Frames { get; }=new FrameSample();
    public event System.Action<float> ActiveTick;
    AsyncOperation loading;
    public bool Loading => loading!=null && !loading.isDone;
    public int Progress => Loading ? Mathf.RoundToInt(100f*loading.progress) : 100;
    public bool InputBlocked => Loading || Run.Paused || Time.frameCount == resumeFrame;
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
        originalSync=QualitySettings.vSyncCount;
        originalRate=Application.targetFrameRate;
        DisplayChoice.RestoreWindow();
        ApplyVideo(DisplayChoice.Current);
        GameInput.Load();
        Profile = new PlayerProfile();
        if(campaign)
        {
            archive=new CollectionFile(Application.persistentDataPath);
            Collection=archive.Load();
            WakeMessage=archive.Recovery;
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
        Frames.Add(Time.unscaledDeltaTime);
        ActiveTick?.Invoke(Time.deltaTime);
        Run.Tick(Time.deltaTime,Time.unscaledDeltaTime);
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

    public void Restart(int seed)
    {
        if(Run.Home.Mode==RunMode.Basic) { Wake(NewRun(seed),"");return; }
        int course=ModeRules.Course(Run.Seed);
        NewTenancy(Run.Home.Mode,seed==0 ? (course+1)%ModeRules.Courses : course);
    }
#endif

    public void NewTenancy(RunMode mode=RunMode.Basic,int course=0)
    {
        if(mode==RunMode.Basic)
            Wake(NewRun(0),Collection!=null && !Collection.NoEchoes && Collection.Completed.Count>0 ?
                "Not again. I remember this ceiling." : "");
        else
            Wake(new RunState(ModeRules.Seed(course),mode:mode),mode==RunMode.Speedrun ?
                "Find the pass notice on Floor 1." : "The manager is listed in your notebook.");
    }

    public void Wake(RunState next, string message)
    {
        if(Loading) return;
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        loading=UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene.buildIndex);
        // The activation frame may include disk and scene setup time.
        loading.completed+=_=>resumeFrame=Time.frameCount;
        if(SessionMenu.Current) SessionMenu.Current.BeginLoading(next);
        SetPaused(false);
        if(Collection!=null && Collection.Waiting)
        {
            Collection.Waiting=false;
            SaveCollection();
        }
        WakeMessage = message;
        Run = next;
        Run.Home.Horror.Enabled=campaign && Run.Home.Rules.Modifiers;
        // The next scene binds its player to this run during Awake.
    }

    void OnDestroy()
    {
        if (Current != this) return;
        SetPaused(false);
        AudioListener.volume = originalVolume;
        QualitySettings.vSyncCount=originalSync;
        Application.targetFrameRate=originalRate;
        Current = null;
    }
}
