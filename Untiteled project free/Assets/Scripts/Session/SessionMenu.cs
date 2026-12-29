using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static SurvivalHud;

// Handle pause before the clock, movement, mouse look or interactions see this frame.
[DefaultExecutionOrder(-600), RequireComponent(typeof(SurvivalHud))]
public sealed partial class SessionMenu : MonoBehaviour
{
    GameSession session;
    SurvivalHud hud;
    PlayerSounds sounds;
    Camera world;
    GameObject overlay, options;
    TMP_Text status, volume, look, fov, distortion;
    int lastSecond = -1;
    bool changed;

    void Start()
    {
        session = GameSession.Current;
        if (!session)
        {
            Debug.LogError("SessionMenu needs an active Game Session root.", this);
            enabled = false;
            return;
        }
        Current = this;
        if (session.Campaign) building=FindFirstObjectByType<Tenement>();
        hud = GetComponent<SurvivalHud>();
        ScaleMenus();
        if (hud.Stats) sounds = hud.Stats.GetComponent<PlayerSounds>();
        // Allow pause and run tools even when the camera is outside the player hierarchy.
        world = hud.Stats ? hud.Stats.GetComponentInChildren<Camera>() : null;
        if (!world) world = Camera.main;

        int height = session.Campaign ? 104 : 50;
        var strip = Box(hud.StatLayer, "Day", -154, -22 - height / 2, 264, height, Ink);
        strip.rectTransform.anchorMin = strip.rectTransform.anchorMax = Vector2.one;
        hud.Art.Corners(strip.rectTransform, 29);
        status = hud.Label(strip.transform, "", 0, height / 2 - 25, 220, TextAlignmentOptions.Center);
        status.color = FocusColor;
        if (session.Campaign) BuildAccount(strip.transform);

        if(session.Campaign) BuildTimer();
        var shade = Box(transform, "Pause", 0, 0, 0, 0, new Color(.01f,.018f,.02f,.72f));
        shade.raycastTarget = true;
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        overlay = shade.gameObject;

        int shift = session.Campaign ? 130 : 0;
        int resumeY = session.Campaign ? -68 : -149;
        options = Panel("PAUSED", 410 + 2 * shift);
        var root = options.transform;
        volume = Setting(root, "MASTER VOLUME", 80 + shift, session.Profile.ChangeVolume);
        look = Setting(root, "MOUSE SENSITIVITY", 24 + shift, session.Profile.ChangeLook);
        fov = Setting(root, "FIELD OF VIEW", -32 + shift, session.Profile.ChangeFov);
        distortion = Setting(root, "PS1 DISTORTION", -88 + shift, session.Profile.ChangeDistortion);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        ButtonAt(root, "RESUME  /  ESC", -113, resumeY, 214, Resume);
        ButtonAt(root, "RUN TOOLS  /  F1", 113, resumeY, 214, ShowDeveloperPanel);
#else
        ButtonAt(root, "RESUME     /     ESC", 0, resumeY, 440, Resume);
#endif
        if (session.Campaign)
        {
            SetupCampaign(root);
            ButtonAt(root,"ENCOUNTERS",-113,-122,214,()=>Accessibility(true));
            ButtonAt(root,"RUN & COLLECTION",113,-122,214,RunMenu);
            ButtonAt(root,"CONTROLS",-113,-176,214,()=>Controls());
            ButtonAt(root,"DISPLAY",113,-176,214,DisplayOptions);
            ButtonAt(root,"NEW RUN",-113,-230,214,NewRunPrompt);
            ButtonAt(root,"CREDITS",113,-230,214,Credits);
        }
        ApplySettings();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        BuildDeveloperPanel();
#endif
        overlay.SetActive(false);
        if(session.Campaign && world && hud.Stats && building)
            Debug.Log($"[Playtest] Ready {Application.version} development={Debug.isDebugBuild} {Screen.width}x{Screen.height} fullscreen={Screen.fullScreen}");
        if(session.Campaign && Book.Waiting && Book.Last!=null)
        {
            ended=Book.Last;
            finalNight=true;
            Lobby();
        }
    }

    void Update()
    {
        if(transition)
        {
            if(progressText && loadedPercent!=session.Progress)
            {
                loadedPercent=session.Progress;
                progressText.text="Loading    /    "+loadedPercent+"%";
            }
            return;
        }
        if(HandleSettingsInput()) return;
        if(session.Campaign)
        {
            UpdateTimer();
            AnimateRelic();
            if(finalNight || requiredChoice) return;
        }
        if (session.Campaign && (CheckTenancy() || CheckHorror())) return;
        if (session.Campaign && GameInput.BagPressed)
        {
            if (inventoryView == InventoryView.Pockets) Resume();
            else if (!GameInput.Blocked) Inventory(false);
            return;
        }
        if (GameInput.UsePressed &&
            (visiting || notebookPage || restMenuOpen || atComputer || inventoryView == InventoryView.Fridge))
        {
            Resume();
            return;
        }
        if (GameInput.PausePressed)
        {
            if (session.Run.Paused) Resume();
            else Show(options);
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        else if (GameInput.DeveloperPressed)
        {
            if (developer.activeInHierarchy) Resume();
            else ShowDeveloperPanel();
        }
#endif
        if (!session.ShowStats) return;
        var clock = session.Run.Clock;
        int second = (int)clock.WorldSeconds;
        if (session.Campaign) UpdateAccount();
        if (lastSecond == second) return;
        lastSecond = second;
        status.text = $"DAY {clock.Day:00}    /    {Minutes(clock.SecondsToday)}";
    }

    static string Minutes(double seconds) => $"{(int)seconds / 60:00}:{(int)seconds % 60:00}";

    void OnApplicationFocus(bool focused)
    {
        if (transition) return;
        if (!focused && previewLeft>0) FinishDisplay(false);
        if (!focused && session && overlay && !session.Run.Paused) Show(options);
        if (!focused && challenge) HoldPuzzle(true);
    }

    void Show(GameObject page)
    {
        session.SetPaused(true);
        if (page != modal)
        {
            ApplySpread();
            SetInventoryView(InventoryView.Closed);
            LeaveComputer();
            ClearPage();
        }
        if (page == options && rent) rent.text = session.Run.Home.RentNotice(session.Run.Clock.Day);
        options.SetActive(page == options);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        developer.SetActive(page == developer);
#endif
        if (wakeNotice) wakeNotice.SetActive(false);
        if (whisper) whisper.SetActive(false);
        if (postAlert) postAlert.SetActive(false);
        if(timer) timer.transform.parent.gameObject.SetActive(false);
        overlay.SetActive(true);
    }

    void Resume()
    {
        ApplySpread();
        SetInventoryView(InventoryView.Closed);
        LeaveComputer();
        ClearPage();
        if(timer) timer.transform.parent.gameObject.SetActive(true);
        overlay.SetActive(false);
        if (wakeNotice) wakeNotice.SetActive(true);
        session.SetPaused(false);
        SaveSettings();
    }

    void OnDestroy() { if (Current == this) Current = null; }

    void OnDisable()
    {
        if (!session || !overlay) return;
        Resume();
    }

    void SaveSettings()
    {
        if (!changed) return;
        session.Profile.Save();
        changed = false;
    }

    GameObject Panel(string title, int height = 410, int width = 508)
    {
        var panel = Box(overlay.transform, title, 0, 0, width, height, new Color(.066f,.047f,.039f,.987f));
        hud.Art.Corners(panel.rectTransform, 62);
        hud.Art.Heading(hud, panel.transform, title, height / 2 - 48, width - 104);
        hud.Art.Stamp(panel.transform, "Divider", 0, height / 2 - 84, width - 68, 28);
        return panel.gameObject;
    }

    TMP_Text Setting(Transform root, string caption, int y, System.Action<int> adjust)
    {
        hud.Label(root, caption, -103, y, 234, TextAlignmentOptions.Left);
        StepAt(root, "-", 50, y, 46, () => Change(-1));
        StepAt(root, "+", 197, y, 46, () => Change(1));
        return hud.Label(root, "", 124, y, 92, TextAlignmentOptions.Center);

        void Change(int step)
        {
            adjust(step);
            changed = true;
            ApplySettings();
        }
    }

    void ApplySettings()
    {
        var profile = session.Profile;
        AudioListener.volume = profile.Volume;
        if (world) world.fieldOfView = profile.FieldOfView;
        volume.text = $"{Mathf.RoundToInt(profile.Volume * 100)}%";
        look.text = $"{Mathf.RoundToInt(profile.LookScale * 100)}%";
        fov.text = profile.FieldOfView.ToString();
        distortion.text = $"{profile.Distortion}%";
    }

    Transform ButtonBase(Transform root, string caption, float x, float y, float width, UnityAction click, bool square)
    {
        var bg = Box(root, caption, x, y, width, 44, Color.white);
        hud.Art.ButtonFrame(bg, square);
        bg.raycastTarget = true;
        var button = bg.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        var colors = button.colors;
        colors.normalColor = new Color(.18f,.122f,.102f);
        colors.highlightedColor = colors.selectedColor = new Color(.405f,.241f,.137f);
        colors.pressedColor = new Color(.26f,.103f,.072f);
        button.colors = colors;
        button.onClick.AddListener(click);
        return bg.transform;
    }

    void StepAt(Transform root, string sign, float x, float y, float width, UnityAction click)
    {
        var face = ButtonBase(root, sign, x, y, width, click, true);
        if (!hud.Art.Icon(face, sign == "+" ? "Plus" : "Minus", 0, 0, 23))
            hud.Label(face, sign, 0, 0, width, TextAlignmentOptions.Center);
    }

    TMP_Text ButtonAt(Transform root, string caption, float x, float y, float width, UnityAction click)
    {
        caption=GameInput.Caption(caption);
        var face = ButtonBase(root, caption, x, y, width, click, false);
        var label = hud.Label(face, caption, 0, 0, width - 28, TextAlignmentOptions.Center);
        if (caption.Length > 1)
        {
            label.fontSizeMin = 13;
            label.fontSizeMax = 17;
            label.enableAutoSizing = true;
        }
        return label;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    GameObject developer;
    TMP_Text timing, meters, preview, detail, statToggle;
    bool showingPreview;

    void ShowDeveloperPanel()
    {
        RefreshDeveloperPanel();
        Show(developer);
    }

    void BuildDeveloperPanel()
    {
        developer = Panel("RUN TOOLS", session.Campaign ? 612 : 410);
        var root = developer.transform;
        timing = hud.Label(root, "", 0, 89, 460, TextAlignmentOptions.Center);
        meters = hud.Label(root, "", 0, 54, 460, TextAlignmentOptions.Center);
        timing.fontSize = meters.fontSize = 15;
        if (session.Campaign)
        {
            detail = hud.Label(root, "", 0, 130, 466, TextAlignmentOptions.Center);
            detail.fontSize = 15;
            detail.color = FocusColor;
        }
        if(session.Campaign)
            hud.Label(root,"Time, refill and test shortcuts disable rewards.",0,175,456,TextAlignmentOptions.Center).fontSize=15;
        ButtonAt(root, "+1 WORLD MIN", -113, 6, 214, () =>
        {
            if(session.Campaign) Record.Trial=true;
            session.Run.Clock.SkipWorldTime(60);
            RefreshDeveloperPanel();
        });
        ButtonAt(root, "REFILL METERS", 113, 6, 214, () =>
        {
            if(session.Campaign) Record.Trial=true;
            foreach (SurvivalStats.Meter meter in System.Enum.GetValues(typeof(SurvivalStats.Meter)))
                hud.Stats.Restore(meter, 100);
            RefreshDeveloperPanel();
        });
        preview = ButtonAt(root, "PREVIEW THIRST AT 5", 0, -45, 440, () =>
        {
            showingPreview = !showingPreview;
            if (showingPreview) hud.Preview(SurvivalStats.Meter.Thirst, 5);
            else hud.ClearPreview();
            preview.text = showingPreview ? "SHOW REAL THIRST" : "PREVIEW THIRST AT 5";
        });
        ButtonAt(root, "RESTART SAME SEED", -113, -96, 214, () => Restart(session.Run.Seed));
        ButtonAt(root, "RESTART NEW SEED", 113, -96, 214, () => Restart(0));
        if (session.Campaign)
        {
            statToggle = ButtonAt(root, "ON-SCREEN STATS", 0, -149, 440, () =>
            {
                session.ToggleStats();
                hud.StatLayer.gameObject.SetActive(session.ShowStats);
                RefreshDeveloperPanel();
            });
        }
        if(session.Campaign && Rules.Modifiers)
        {
            ButtonAt(root,"ENCOUNTER TESTS",-113,-202,214,HorrorTests);
            ButtonAt(root,"PROGRESSION",113,-202,214,ProgressTests);
        }
        ButtonAt(root, "RESUME     /     F1", 0, session.Campaign ? -254 : -149, 440, Resume);
    }

    void Restart(int seed)
    {
        SaveSettings();
        session.Restart(seed);
    }

    void RefreshDeveloperPanel()
    {
        var run = session.Run;
        var v = run.Stats;
        if (statToggle) statToggle.text = session.ShowStats ? "ON-SCREEN STATS    [ ON ]" : "ON-SCREEN STATS    [ OFF ]";
        if (detail) detail.text = $"SAN {v.Sanity:0.#} + {v.Comfort:0.#}    /    SOCIAL {v.Social:0}    /    RISK {run.Home.Desk.Suspicion:0.#}    /    ${run.Home.Cash}";
        timing.text = (session.Campaign && Record.Trial ? "TEST   " : "")+$"SEED  {run.Seed}     /     ACTIVE  {Minutes(run.Clock.ActiveSeconds)}";
        meters.text = $"REAL     STAMINA {v.Stamina:0}     HUNGER {v.Hunger:0}     THIRST {v.Thirst:0}";
    }
#endif
}
