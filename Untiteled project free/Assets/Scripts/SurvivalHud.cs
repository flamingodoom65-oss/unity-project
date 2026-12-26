using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SurvivalHud : MonoBehaviour
{
    [SerializeField] SurvivalStats stats;
    [SerializeField] TMP_FontAsset font;
    public SurvivalStats Stats => stats;
    SurvivalStats.Meter? previewMeter;
    int previewValue;

    // Presentation only. Interactions and simulation always use SurvivalStats.Value.
    public void Preview(SurvivalStats.Meter meter, int value)
    {
        previewMeter = meter;
        previewValue = Mathf.Clamp(value, 0, 100);
    }

    public void ClearPreview() => previewMeter = null;

    static readonly Color Ink = new Color(.047f,.043f,.035f,.86f);
    internal static readonly Color FocusColor = new Color(.97f,.84f,.55f);
    readonly Image[] marks = new Image[5];
    readonly Image[] bars = new Image[4];
    readonly TMP_Text[] numbers = new TMP_Text[4];
    readonly int[] last = { -1, -1, -1, -1 };
    readonly TMP_Text[] captions = new TMP_Text[4];
    readonly string[] names = { "STAMINA", "HUNGER", "THIRST", "SANITY" };
    TMP_Text extra, bag;
    int lastCount = -1;
    bool isolationWarning;
    int rows, lastComfort = -1, lastSocial = -1, lastLock = -1;
    GameObject hint;
    TMP_Text action;
    string current;

    void Awake()
    {
        // A placed prefab pair can also work in a new single-player scene.
        if (!stats) stats = FindFirstObjectByType<SurvivalStats>();
        if (!stats)
        {
            Debug.LogError("Survival HUD needs a player with SurvivalStats.", this);
            enabled = false;
            return;
        }

        rows = GameSession.Current && GameSession.Current.Campaign ? 4 : 3;
        int height = rows == 4 ? 190 : 120;
        var panel = Box(transform, "Vitals", 158, 25 + height / 2, 268, height, Ink);
        Box(panel.transform, "Brass edge", -133, 0, 2, height, FocusColor);
        var rect = panel.rectTransform;
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        Row(rect, 0, "STAMINA", new Color(.69f,.76f,.48f));
        Row(rect, 1, "HUNGER", new Color(.91f,.62f,.35f));
        Row(rect, 2, "THIRST", new Color(.49f,.73f,.74f));

        if (rows == 4)
        {
            Row(rect, 3, "SANITY", new Color(.76f,.64f,.83f));
            extra = Label(rect, "", 0, -74, 232, TextAlignmentOptions.Left);
            extra.fontSize = 15;
            extra.color = FocusColor;
            var pocket = Box(rect, "Pockets", 0, 120, 268, 38, Ink);
            bag = Label(pocket.transform, "", 0, 0, 244, TextAlignmentOptions.Left);
            bag.fontSize = 15;
        }

        for (int i = 0; i < 4; i++)
        {
            Vector2 dir = i < 2 ? Vector2.right : Vector2.up;
            Vector2 pos = dir * (i % 2 == 0 ? 9 : -9);
            Mark(i, pos, 2 + dir.x * 6, 2 + dir.y * 6);
        }
        Mark(4, Vector2.zero, 3, 3);
        hint = Box(transform, "Interaction", 0,-55,196,40,Ink).gameObject;
        var key = Box(hint.transform, "Key", -75,0,26,26,FocusColor);
        Label(key.transform, "E", 0,0,26, TextAlignmentOptions.Center).color = Ink;
        action = Label(hint.transform, "", 18,0,150, TextAlignmentOptions.Center);
        hint.SetActive(false);
    }

    void Mark(int i, Vector2 pos, float w, float h)
    {
        var outline = Box(transform, "Outline", pos.x,pos.y,w+2,h+2,Ink);
        marks[i] = Box(outline.transform, "Reticle", 0,0,w,h,Color.white);
    }

    void Row(Transform parent, int i, string name, Color color)
    {
        float y = (rows == 4 ? 72 : 40) - i * 36;
        captions[i] = Label(parent, name,-35,y,162,TextAlignmentOptions.Left);
        numbers[i] = Label(parent, "",91,y,50,TextAlignmentOptions.Right);
        var track = Box(parent, name + " track",0,y-14,232,5,new Color(1,1,1,.16f));
        bars[i] = Box(track.transform, "Fill",0,0,232,5,color);
        bars[i].rectTransform.pivot = new Vector2(0,.5f);
        bars[i].rectTransform.anchoredPosition = new Vector2(-116,0);
    }

    void Update()
    {
        int locked = (int)System.Math.Ceiling(stats.Current.LockSeconds);
        if (extra)
        {
            var home = GameSession.Current.Run.Home;
            int count = home.Stock.Count;
            bool warning = home.IsolatedDays >= 8 || home.Isolation;
            if (lastCount != count || isolationWarning != warning)
            {
                lastCount = count;
                isolationWarning = warning;
                bag.text = warning ? $"[I]  {count}     !  ISOLATION" : $"[I]   POCKETS      /      {count} ITEMS";
                bag.color = warning ? FocusColor : Color.white;
            }
            int comfort = (int)System.Math.Ceiling(stats.Current.Comfort);
            int social = (int)stats.Current.Social;
            if (comfort != lastComfort || social != lastSocial)
            {
                extra.text = $"COMFORT +{comfort}      SOCIAL {social}";
                lastComfort = comfort;
                lastSocial = social;
            }
        }
        for (int i = 0; i < rows; i++)
        {
            var meter = (SurvivalStats.Meter)i;
            float actual = meter == previewMeter ? previewValue : stats.Value(meter);
            int value = actual < Vitals.Critical ? (int)actual : (int)System.Math.Ceiling(actual);
            if (value == last[i] && (i != 0 || locked == lastLock)) continue;
            if (i == 0) lastLock = locked;
            bool warning = value <= Vitals.Warning;
            bool critical = value < Vitals.Critical;
            captions[i].text = i == 0 && locked > 0 ? $"REST  {locked}s"
                : (warning ? "!  " : "") + names[i];
            captions[i].color = numbers[i].color = critical ? new Color(1,.42f,.34f)
                : warning ? FocusColor : Color.white;
            last[i] = value;
            bars[i].rectTransform.localScale = new Vector3(value / 100f,1,1);
            numbers[i].SetText("{0}", value);
        }
    }

    public void Focus(string prompt)
    {
        if (prompt == current) return;
        current = prompt;
        bool active = !string.IsNullOrEmpty(prompt);
        hint.SetActive(active);
        action.text = prompt ?? "";
        foreach (var mark in marks) mark.color = active ? FocusColor : Color.white;
    }

    internal TMP_Text Label(Transform parent, string text, float x, float y, float width, TextAlignmentOptions align)
    {
        var label = Element<TextMeshProUGUI>(parent, "Label",x,y,width,26);
        label.font = font;
        label.fontSize = 17;
        label.color = new Color(.96f,.92f,.8f);
        label.fontStyle = FontStyles.Bold;
        label.alignment = align;
        label.text = text;
        return label;
    }

    internal static Image Box(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var image = Element<Image>(parent,name,x,y,w,h);
        image.color = color;
        return image;
    }

    static T Element<T>(Transform parent, string name, float x, float y, float w, float h) where T : Graphic
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent,false);
        var widget = go.AddComponent<T>();
        widget.raycastTarget = false;
        widget.rectTransform.sizeDelta = new Vector2(w,h);
        widget.rectTransform.anchoredPosition = new Vector2(x,y);
        return widget;
    }
}
