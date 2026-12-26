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
    readonly Image[] bars = new Image[3];
    readonly TMP_Text[] numbers = new TMP_Text[3];
    readonly int[] last = { -1, -1, -1 };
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

        var panel = Box(transform, "Vitals", 158, 85, 268, 120, Ink);
        Box(panel.transform, "Brass edge", -133, 0, 2, 120, FocusColor);
        var rect = panel.rectTransform;
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        Row(rect, 0, "STAMINA", new Color(.69f,.76f,.48f));
        Row(rect, 1, "HUNGER", new Color(.91f,.62f,.35f));
        Row(rect, 2, "THIRST", new Color(.49f,.73f,.74f));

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
        float y = 40 - i * 36;
        Label(parent, name,-56,y,120,TextAlignmentOptions.Left);
        numbers[i] = Label(parent, "",91,y,50,TextAlignmentOptions.Right);
        var track = Box(parent, name + " track",0,y-14,232,5,new Color(1,1,1,.16f));
        bars[i] = Box(track.transform, "Fill",0,0,232,5,color);
        bars[i].rectTransform.pivot = new Vector2(0,.5f);
        bars[i].rectTransform.anchoredPosition = new Vector2(-116,0);
    }

    void Update()
    {
        for (int i = 0; i < bars.Length; i++)
        {
            var meter = (SurvivalStats.Meter)i;
            int value = meter == previewMeter ? previewValue : Mathf.RoundToInt(stats.Value(meter));
            if (value == last[i]) continue;
            last[i] = value;
            bars[i].rectTransform.localScale = new Vector3(value / 100f,1,1);
            numbers[i].SetText("{0}", value);
            numbers[i].color = value <= 20 ? new Color(1,.46f,.4f) : Color.white;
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
