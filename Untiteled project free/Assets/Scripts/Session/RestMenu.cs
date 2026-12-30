using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SurvivalHud;

public sealed partial class SessionMenu
{
    public static SessionMenu Current { get; private set; }
    GameObject modal, wakeNotice;
    TMP_Text rent;
    CheckpointFile file;
    bool transition, restMenuOpen;
    int duration = 6;
    RunState Run => session.Run;

    void SetupCampaign(Transform root)
    {
        file = new CheckpointFile(Application.persistentDataPath);
        rent = hud.Label(root, "", 0, -15, 458, TextAlignmentOptions.Center);
        rent.color = FocusColor;
        ButtonAt(root, "CONTINUE", -113, -283, 214, Continue);
        ButtonAt(root, "QUIT", 113, -283, 214, ConfirmQuit);
        if (!string.IsNullOrEmpty(session.WakeMessage))
        {
            StartCoroutine(WakeNotice(session.WakeMessage));
            session.WakeMessage = null;
        }
    }

    void ClearPage(bool nextIsDialogue=false)
    {
        inspection=null;
        if (inDialogue != nextIsDialogue) SetDialogue(nextIsDialogue);
        if (!modal) return;
        if (notebookPage && sounds && isActiveAndEnabled) sounds.CloseNotebook();
        notebookPage = null;
        restMenuOpen = false;
        visiting = false;
        modal.SetActive(false);
        Destroy(modal);
        modal = null;
    }

    Transform Page(string title, int height = 410, int width = 508)
    {
        ClearPage();
        modal = Panel(title, height, width);
        Show(modal);
        return modal.transform;
    }

    TMP_Text Line(string text, int y, bool accent = false)
    {
        var label = hud.Label(modal.transform, text, 0, y,
            ((RectTransform)modal.transform).sizeDelta.x - 64, TextAlignmentOptions.Center);
        if (accent) label.color = FocusColor;
        return label;
    }

    public void Bed()
    {
        if (sounds) sounds.RustleSheets();
        RestOptions();
    }

    void RestOptions()
    {
        var root = Page("REST", 478, 558);
        restMenuOpen = true;
        double wake = Run.Clock.WorldSeconds + duration * 60;
        int day = (int)(wake / Run.Clock.DayLength) + 1;
        Line($"Wake on Day {day}   /   {Minutes(wake % Run.Clock.DayLength)}", 117, true);
        StepAt(root, "-", -124, 66, 50, () => { duration = Mathf.Max(3, duration-1); RestOptions(); });
        Line($"{duration} minutes", 66);
        StepAt(root, "+", 124, 66, 50, () => { duration = Mathf.Min(6, duration+1); RestOptions(); });
        Line(Run.GoodRest ? $"Good rest   /   +{Run.RestGain:0.##} sanity"
            : "Poor rest   /   1.25x sanity drain until good sleep", 8, true);
        Line("Stamina refills. Hunger and thirst stay put.", -26);
        Line(Run.GoodRest ? Run.Home.RentNotice(Run.Clock.Day) : "Keep hunger and thirst at 10 or higher.", -62);
        Line(file.Exists ? "Sleeping replaces your checkpoint." : "Sleeping creates your first checkpoint.", -111);
        ButtonAt(root, "CANCEL   /   E OR ESC", -117,-178,216,Resume);
        ButtonAt(root, "SLEEP AND SAVE", 117,-178,216, () =>
        {
            if (Run.Home.Horror.DreamAtBed) { SleepWarning(); return; }
            if (!transition) StartCoroutine(Rest());
        });
    }

    Image Curtain()
    {
        var shade = Box(transform, "Fade", 0,0,0,0,Color.black);
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.raycastTarget = true;
        return shade;
    }

    TMP_Text progressText;
    int loadedPercent=-1;
    public void BeginLoading(RunState next)
    {
        transition=true;
        var shade=Curtain();
        var title=hud.Label(shade.transform,next.Home.Mode+"    /    Day "+next.Clock.Day,0,20,540,TextAlignmentOptions.Center);
        title.color=FocusColor;
        progressText=hud.Label(shade.transform,"Loading...",0,-24,452,TextAlignmentOptions.Center);
    }

    IEnumerator Rest()
    {
        transition = true;
        var shade = Curtain();
        for (float t=0; !session.Profile.Reduced && t<1; t+=Time.unscaledDeltaTime*3)
        {
            shade.color = new Color(0,0,0,t);
            yield return null;
        }
        shade.color = Color.black;
        Run.Sleep(duration);
        if (Run.Home.Evicted)
        {
            Destroy(shade.gameObject);
            transition=false;
            yield break;
        }
        string message = Run.GoodRest ? "Rested   /   Checkpoint saved" : "Poor sleep   /   Checkpoint saved";
        try { file.Save(Run); }
        catch (System.Exception ex)
        {
            Debug.LogError("Checkpoint failed. " + ex.Message, this);
            message = "Save failed. This morning is only in memory.";
        }
        session.Wake(Run, message);
    }

    IEnumerator WakeNotice(string message)
    {
        var shade = Curtain();
        for (float t=1; !session.Profile.Reduced && t>0; t-=Time.unscaledDeltaTime*3)
        {
            shade.color = new Color(0,0,0,t);
            yield return null;
        }
        Destroy(shade.gameObject);
        var notice = Box(transform, "Morning", 0, -173, 528, 50, Ink);
        // The fade can finish after a menu has already opened.
        wakeNotice = notice.gameObject;
        notice.transform.SetSiblingIndex(overlay.transform.GetSiblingIndex());
        wakeNotice.SetActive(!session.Run.Paused);
        hud.Art.Corners(notice.rectTransform, 26);
        hud.Label(notice.transform, message, 0,0,480,TextAlignmentOptions.Center).color = FocusColor;
        yield return new WaitForSecondsRealtime(4f);
        Destroy(wakeNotice);
        wakeNotice = null;
    }

    void Continue()
    {
        var root = Page("CONTINUE");
        var saved = file.Load(out bool backup);
        if (saved == null)
        {
            Line(file.Exists ? "Both checkpoint files are unreadable." : "Sleep in the bed to create a checkpoint.", 44);
            ButtonAt(root,"BACK",0,-115,260,()=>Show(options));
            return;
        }
        Line($"{saved.Home.Mode}   /   Day {saved.Clock.Day}   /   {Minutes(saved.Clock.SecondsToday)}   /   ${saved.Home.Cash}",70,true);
        Line(backup ? "Using the backup checkpoint." : "Load the last wake-up?",20);
        Line(saved.Home.Rules.Timed ? "Progress lost. Resume in practice only." : "Unsaved progress will be lost.",-26);
        ButtonAt(root,"BACK",-113,-135,214,()=>Show(options));
        ButtonAt(root,"LOAD",113,-135,214,()=>
        {
            SaveSettings();
            session.Wake(saved, backup ? "Backup loaded" : "Checkpoint loaded");
        });
    }

    void ConfirmQuit()
    {
        var root = Page("QUIT GAME");
        Line(finalNight?"Quit from the landing?":"Progress since your last sleep will be lost.",36,true);
        ButtonAt(root,"BACK",-113,-135,214,()=>{if(finalNight) Lobby(); else Show(options);});
        ButtonAt(root,"QUIT",113,-135,214,()=>
        {
            SaveSettings();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });
    }
}
