using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SurvivalHud;
using Meter = SurvivalStats.Meter;

public sealed partial class SessionMenu
{
    RectTransform notebookPage;
    static readonly Color Pen = new Color(.135f, .105f, .094f);
    static readonly Color RedPen = new Color(.54f, .095f, .055f);
    static readonly Color FaintRule = new Color(.11f, .22f, .31f, .32f);

    public void Notebook()
    {
        Sheet("JOURNAL");
        var clock=Run.Clock;
        var stats=Run.Stats;
        var home=Run.Home;
        Vital(Meter.Stamina, 198);
        Vital(Meter.Hunger, 143);
        Vital(Meter.Thirst, 88);
        Vital(Meter.Sanity, 33);
        Reading("Suspicion", -22, home.Desk.Suspicion, home.Desk.Suspicion >= 75);

        Entry("Comfort", $"+{System.Math.Ceiling(stats.Comfort)}", -77, false);
        Entry("Social", $"{(int)stats.Social}", -77, true);
        Entry($"Pockets  [{GameInput.BagName}]", $"{home.Stock.Count}", -121, false);
        Entry("Cash", $"${home.Cash}", -121, true);
        Rule(-99, FaintRule);
        Rule(-143, FaintRule);
        Write(home.RentNotice(clock.Day), 0, -165, 424, 17, home.Arrears > 0 ? RedPen : Pen);
        bool warning=home.Isolation || home.IsolatedDays>=8;
        if (warning)
            Write(home.Isolation ? "Isolation" : "At risk of isolation", -117, -201, 194, 16, RedPen);
        ButtonAt(notebookPage,Rules.Modifiers?"STATUS & CARDS":"STATUS",warning?104:0,-202,warning?218:287,()=>Truth(false));

        ButtonAt(notebookPage,"PEOPLE",-161,-254,127,Directory);
        ButtonAt(notebookPage,"CASE FILE",0,-254,176,CaseNotes);
        ButtonAt(notebookPage,"CLOSE",161,-254,128,Resume);
    }

    void Sheet(string title)
    {
        bool turning=notebookPage;
        notebookPage=null;
        ClearPage();
        if (!turning && sounds) sounds.OpenNotebook();
        var paper = Box(overlay.transform, "Notebook", 0, 0, 560, 700, Color.white);
        paper.sprite = hud.Art.Get("NotebookPage");
        if (!paper.sprite) paper.color = new Color(.93f, .84f, .70f);
        modal = paper.gameObject;
        notebookPage = paper.rectTransform;
        Show(modal);
        FitNotebook();

        // The modal pauses time. Take a fresh reading each time, ignoring F1 previews.
        var clock = Run.Clock;
        hud.Art.Heading(hud, notebookPage, title, 265, 224);
        Write($"DAY {clock.Day:00}", -166, 264, 104, 17, RedPen);
        Write(Minutes(clock.SecondsToday), 166, 264, 104, 17, RedPen);
        var margin = new Color(.61f, .13f, .09f, .53f);
        if (title=="JOURNAL") Box(notebookPage, "Margin", -151, 90, 1.5f, 280, margin);
        Rule(230, margin);
        Rule(226, margin);
    }

    void Vital(Meter meter, int y)
    {
        int value = MeterNumber(hud.Stats.Value(meter));
        int rest = meter == Meter.Stamina ? (int)System.Math.Ceiling(Run.Stats.LockSeconds) : 0;
        Reading(meter.ToString(), y, value, value <= Vitals.Warning || rest > 0, rest);
    }

    void Reading(string name, int y, double value, bool warning, int rest = 0)
    {
        var ink = warning ? RedPen : Pen;
        hud.Art.Icon(notebookPage, name, -184, y, 44);
        Write(name, -68, y, 130, 21, ink, TextAlignmentOptions.Left);
        if (rest > 0)
            Write($"Rest {rest}s", 43, y, 102, 16, RedPen);
        else
        {
            var line = Box(notebookPage, name + " line", 43, y, 96, 7, new Color(.22f,.13f,.06f,.18f));
            var stroke = Box(line.transform, name + " reading", 0, 0, 96, 8, ink);
            line.sprite = stroke.sprite = hud.Art.Get("Crystal");
            stroke.type = Image.Type.Filled;
            stroke.fillMethod = Image.FillMethod.Horizontal;
            stroke.fillAmount = (float)value / 100f;
        }
        Write($"{value:0.#}", 129, y, 60, 22, ink, TextAlignmentOptions.Right);
        Write("/ 100", 189, y, 52, 16, Pen);
        Rule(y - 27, FaintRule);
    }

    void Entry(string label, string value, int y, bool right)
    {
        int x = right ? 115 : -115;
        Write(label, x - 43, y, 112, 17, Pen, TextAlignmentOptions.Left);
        Write(value, x + 47, y, 104, 18, Pen, TextAlignmentOptions.Right);
    }

    void Rule(int y, Color color) => Box(notebookPage, "Rule", 0, y, 444, 1.5f, color);

    void Write(string text, int x, int y, int width, int size, Color ink,
        TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var label = hud.Label(notebookPage, text, x, y, width, align);
        label.fontStyle = FontStyles.Bold | FontStyles.Italic;
        label.color = ink;
        label.fontSize = size;
        label.fontSizeMin = 13;
        label.fontSizeMax = size;
        label.enableAutoSizing = true;
    }

    void OnRectTransformDimensionsChange()
    {
        if (notebookPage) FitNotebook();
    }

    void FitNotebook()
    {
        var canvas = ((RectTransform)transform).rect;
        float scale = Mathf.Min(canvas.width / 580f, canvas.height / 720f);
        if (scale > 0) notebookPage.localScale = Vector3.one * Mathf.Min(1, scale);
    }
}
