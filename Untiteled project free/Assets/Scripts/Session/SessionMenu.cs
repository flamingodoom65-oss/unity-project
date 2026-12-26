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
        hud = GetComponent<SurvivalHud>();
        // Allow pause and run tools even when the camera is outside the player hierarchy.
        world = hud.Stats ? hud.Stats.GetComponentInChildren<Camera>() : null;
        if (!world) world = Camera.main;

        var strip = Box(transform, "Day", -131, -46, 214, 40, new Color(.05f,.04f,.035f,.86f));
        strip.rectTransform.anchorMin = strip.rectTransform.anchorMax = Vector2.one;
        status = hud.Label(strip.transform, "", 0, 0, 208, TextAlignmentOptions.Center);
        status.color = FocusColor;

        var shade = Box(transform, "Pause", 0, 0, 0, 0, new Color(.01f,.018f,.02f,.72f));
        shade.raycastTarget = true;
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        overlay = shade.gameObject;

        int shift = session.Campaign ? 52 : 0;
        options = Panel("PAUSED", 410 + 2 * shift);
        var root = options.transform;
        volume = Setting(root, "MASTER VOLUME", 80 + shift, session.Profile.ChangeVolume);
        look = Setting(root, "MOUSE SENSITIVITY", 24 + shift, session.Profile.ChangeLook);
        fov = Setting(root, "FIELD OF VIEW", -32 + shift, session.Profile.ChangeFov);
        distortion = Setting(root, "PS1 DISTORTION", -88 + shift, session.Profile.ChangeDistortion);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        ButtonAt(root, "RESUME  /  ESC", -113, -149, 214, Resume);
        ButtonAt(root, "RUN TOOLS  /  F1", 113, -149, 214, ShowDeveloperPanel);
#else
        ButtonAt(root, "RESUME     /     ESC", 0, -149, 440, Resume);
#endif
        if (session.Campaign) SetupCampaign(root);
        ApplySettings();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        BuildDeveloperPanel();
#endif
        overlay.SetActive(false);
    }

    void Update()
    {
        if (transition) return;
        if (session.Campaign && GameInput.BagPressed && !GameInput.Blocked)
        {
            Inventory(false);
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
        if (!focused && session && overlay && !session.Run.Paused) Show(options);
    }

    void Show(GameObject page)
    {
        session.SetPaused(true);
        if (page != modal)
        {
            Run.Home.Desk.Abandon();
            ClearPage();
        }
        if (page == options && rent) rent.text = session.Run.Home.RentNotice(session.Run.Clock.Day);
        options.SetActive(page == options);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        developer.SetActive(page == developer);
#endif
        overlay.SetActive(true);
    }

    void Resume()
    {
        Run.Home.Desk.Abandon();
        ClearPage();
        overlay.SetActive(false);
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
        var panel = Box(overlay.transform, title, 0, 0, width, height, new Color(.078f,.081f,.073f,.99f));
        var root = panel.transform;
        Box(root, "Edge", 0, height / 2 - 2, width, 4, FocusColor);
        var heading = hud.Label(root, title, 0, height / 2 - 52, width - 68, TextAlignmentOptions.Left);
        heading.fontSize = 26;
        heading.color = FocusColor;
        Box(root, "Rule", 0, height / 2 - 88, width - 68, 1, new Color(1,1,1,.21f));
        return panel.gameObject;
    }

    TMP_Text Setting(Transform root, string caption, int y, System.Action<int> adjust)
    {
        hud.Label(root, caption, -103, y, 234, TextAlignmentOptions.Left);
        ButtonAt(root, "-", 50, y, 46, () => Change(-1));
        ButtonAt(root, "+", 197, y, 46, () => Change(1));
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

    TMP_Text ButtonAt(Transform root, string caption, float x, float y, float width, UnityAction click)
    {
        var bg = Box(root, caption, x, y, width, 44, Color.white);
        bg.raycastTarget = true;
        var button = bg.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        var colors = button.colors;
        colors.normalColor = new Color(.20f,.22f,.19f);
        colors.highlightedColor = colors.selectedColor = new Color(.38f,.31f,.18f);
        colors.pressedColor = new Color(.26f,.20f,.10f);
        button.colors = colors;
        button.onClick.AddListener(click);
        return hud.Label(bg.transform, caption, 0, 0, width - 6, TextAlignmentOptions.Center);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    GameObject developer;
    TMP_Text timing, meters, preview, detail;
    bool showingPreview;

    void ShowDeveloperPanel()
    {
        RefreshDeveloperPanel();
        Show(developer);
    }

    void BuildDeveloperPanel()
    {
        developer = Panel("RUN TOOLS", session.Campaign ? 534 : 410);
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
        ButtonAt(root, "+1 WORLD MIN", -113, 6, 214, () =>
        {
            session.Run.Clock.SkipWorldTime(60);
            RefreshDeveloperPanel();
        });
        ButtonAt(root, "REFILL METERS", 113, 6, 214, () =>
        {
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
        ButtonAt(root, "RESUME     /     F1", 0, -149, 440, Resume);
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
        if (detail) detail.text = $"SAN {v.Sanity:0.#} + {v.Comfort:0.#}    /    SOCIAL {v.Social:0}    /    RISK {run.Home.Desk.Suspicion:0.#}    /    ${run.Home.Cash}";
        timing.text = $"SEED  {run.Seed}     /     ACTIVE  {Minutes(run.Clock.ActiveSeconds)}";
        meters.text = $"REAL     STAMINA {v.Stamina:0}     HUNGER {v.Hunger:0}     THIRST {v.Thirst:0}";
    }
#endif
}
