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

    internal static readonly Color Ink = new Color(.056f,.039f,.034f,.88f);
    internal HudArt Art { get; private set; }
    internal RectTransform StatLayer { get; private set; }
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
    TMP_Text action, useHint;
    Image useSprite;
    internal void UpdateBinding()
    {
        bool art=useSprite && GameInput.UseName=="E";
        if(useSprite) useSprite.gameObject.SetActive(art);
        useHint.gameObject.SetActive(!art);
        useHint.text="PRESS  "+GameInput.UseName;
        lastCount=-1;
    }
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

        Art = new HudArt();
        // Toggle both stat panels without hiding the reticle, interaction prompts or menus.
        var session = GameSession.Current;
        StatLayer = (RectTransform)new GameObject("Stats", typeof(RectTransform)).transform;
        StatLayer.SetParent(transform, false);
        StatLayer.anchorMin = Vector2.zero;
        StatLayer.anchorMax = Vector2.one;
        StatLayer.sizeDelta = Vector2.zero;
        StatLayer.gameObject.SetActive(!session || session.ShowStats);
        rows = session && session.Campaign ? 4 : 3;
        int height = rows == 4 ? 278 : 182;
        var panel = Box(StatLayer, "Vitals", 175, 22 + height / 2, 306, height, Ink);
        var rect = panel.rectTransform;
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        Art.Corners(rect, 34);
        Row(rect, SurvivalStats.Meter.Stamina, "Olive", Color.white);
        Row(rect, SurvivalStats.Meter.Hunger, "Ruby", Color.white);
        Row(rect, SurvivalStats.Meter.Thirst, "Crystal", new Color(.50f,.82f,.92f));
        if (rows == 4)
        {
            Row(rect, SurvivalStats.Meter.Sanity, "Crystal", new Color(.86f,.69f,.94f));
            Art.Stamp(rect, "Divider", 0, -84, 264, 16);
            extra = Label(rect, "", 0, -101, 266, TextAlignmentOptions.Center);
            extra.fontSize = 15;
            extra.color = FocusColor;
            bag = Label(rect, "", 0, -121, 266, TextAlignmentOptions.Center);
            bag.fontSize = 15;
        }

        for (int i = 0; i < 4; i++)
        {
            Vector2 dir = i < 2 ? Vector2.right : Vector2.up;
            Vector2 pos = dir * (i % 2 == 0 ? 9 : -9);
            Mark(i, pos, 2 + dir.x * 6, 2 + dir.y * 6);
        }
        Mark(4, Vector2.zero, 3, 3);
        var prompt = Box(transform, "Interaction", 0, -86, 226, 86, Ink);
        hint = prompt.gameObject;
        Art.Corners(prompt.rectTransform, 24);
        useSprite=Art.Stamp(prompt.transform,"PressE",0,13,184,39);
        useHint=Label(prompt.transform,"",0,13,195,TextAlignmentOptions.Center);
        useHint.color=FocusColor;
        UpdateBinding();
        action = Label(prompt.transform, "", 0, -22, 200, TextAlignmentOptions.Center);
        hint.SetActive(false);
    }

    void Mark(int i, Vector2 pos, float w, float h)
    {
        var outline = Box(transform, "Outline", pos.x,pos.y,w+2,h+2,Ink);
        marks[i] = Box(outline.transform, "Reticle", 0,0,w,h,Color.white);
    }

    void Row(RectTransform parent, SurvivalStats.Meter meter, string fill, Color tint)
    {
        int i = (int)meter;
        float y = parent.sizeDelta.y / 2 - 40 - i * 51;
        Art.Icon(parent, meter.ToString(), -117, y, 47);
        captions[i] = Label(parent, names[i], -1, y+13, 142, TextAlignmentOptions.Left);
        numbers[i] = Label(parent, "", 95, y+13, 48, TextAlignmentOptions.Right);

        // Only the gem is clipped. The frame and its pointed ends stay fixed at low values.
        var track = Box(parent, names[i] + " track", 25, y-10, 158, 11, new Color(.065f,.045f,.043f));
        bars[i] = Box(track.transform, "Fill", 0, 0, 162, 13, tint);
        bars[i].sprite = Art.Get(fill);
        bars[i].type = Image.Type.Filled;
        bars[i].fillMethod = Image.FillMethod.Horizontal;
        Art.Stamp(parent, "MeterRim", 25, y-10, 228, 35);
    }

    internal static int MeterNumber(float value) =>
        value < Vitals.Critical ? (int)value : (int)System.Math.Ceiling(value);

    void Update()
    {
        if (!StatLayer.gameObject.activeInHierarchy) return;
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
                bag.text = warning ? $"[{GameInput.BagName}]  {count}     !  ISOLATION" : $"[{GameInput.BagName}]   POCKETS      /      {count} ITEMS";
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
            if (meter==SurvivalStats.Meter.Thirst && stats.Campaign && !GameSession.Current.Profile.Reduced &&
                GameSession.Current.Run.Home.Horror.Cook && GameSession.Current.Run.Home.Horror.Uncertain)
            {
                if(last[i]!=-2)
                {
                    captions[i].text="THIRST ?";
                    numbers[i].text="--";
                    bars[i].fillAmount=0;
                    last[i]=-2;
                }
                continue;
            }
            int value = MeterNumber(actual);
            if (value == last[i] && (i != 0 || locked == lastLock)) continue;
            if (i == 0) lastLock = locked;
            bool warning = value <= Vitals.Warning;
            bool critical = value < Vitals.Critical;
            captions[i].text = i == 0 && locked > 0 ? $"REST  {locked}s"
                : (warning ? "!  " : "") + names[i];
            captions[i].color = numbers[i].color = critical ? new Color(1,.42f,.34f)
                : warning ? FocusColor : Color.white;
            last[i] = value;
            bars[i].fillAmount = value / 100f;
            numbers[i].SetText("{0}", value);
        }
    }

    internal void ShowReticle(bool visible)
    {
        if (!visible) Focus(null);
        foreach (var mark in marks)
            if (mark) mark.transform.parent.gameObject.SetActive(visible);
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
