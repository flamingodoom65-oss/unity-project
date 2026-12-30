using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static SurvivalHud;

public sealed partial class SessionMenu
{
    sealed class Choices : List<(string caption, UnityAction action)> { }
    static readonly Color DialogueInk = new Color(.066f,.047f,.039f,.968f);
    static readonly Color Bronze = new Color(.54f,.36f,.20f,.75f);
    bool inDialogue;
    float previousShade;

    void SetDialogue(bool active)
    {
        inDialogue = active;
        var shade = overlay.GetComponent<Image>();
        var tint = shade.color;
        if (active) previousShade = tint.a;
        tint.a = active ? .18f : previousShade;
        shade.color = tint;
        hud.ShowReticle(!active);
        hud.StatLayer.gameObject.SetActive(!active && session.ShowStats);
    }

    void TalkTo(Resident who, string topic, string words, string feedback, Choices choices, string info = null)
    {
        info ??= People.Label(who) + "   /   " + (who == Resident.Luca ? "With Elena" :
            $"Trust {Run.Home.Reputation(who):+0;-0;0}") + "   /   " + Relationships.Mood(who,Day,Watch) +
            "   /   " + BuildingLife.At(who,Watch).Activity;
        Dialogue(who.ToString(), building ? building.PortraitOf(who) : null, topic, words, feedback, choices, info);
    }

    void Dialogue(string speaker, Texture2D portrait, string topic, string words, string feedback, Choices choices, string info)
    {
        ClearPage(nextIsDialogue: true);
        modal = new GameObject("Dialogue", typeof(RectTransform));
        var root = (RectTransform)modal.transform;
        root.SetParent(overlay.transform, false);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.sizeDelta = Vector2.zero;
        visiting = true;
        Show(modal);
        DialogueOptions(root, topic, choices);
        SpeechBox(root, speaker, portrait, words, feedback, info);
    }

    // Centre the dock in the space above the speech box. Eight options fit
    // even at the largest HUD scale (700 canvas units high).
    void DialogueOptions(Transform root, string topic, Choices choices)
    {
        const float width = 356, row = 48;
        float height = 84 + row * choices.Count;
        var dock = Box(root, "Choices", width / 2, 98, width, height, DialogueInk).rectTransform;
        dock.anchorMin = dock.anchorMax = new Vector2(0,.5f);
        hud.Art.Corners(dock, 39);
        float top = height / 2;
        hud.Art.Heading(hud, dock, topic, top - 32, width - 80);
        hud.Art.Stamp(dock, "Divider", 0, top - 56, width - 48, 19);
        for (int i = 0; i < choices.Count; i++)
        {
            var (caption, action) = choices[i];
            float y = top - 88 - row * i;
            if (action != null) ButtonAt(dock, caption, 0, y, width - 38, action);
            else hud.Label(dock, caption, 0, y, width - 38, TextAlignmentOptions.Center).color = new Color(.71f,.64f,.55f);
        }
    }

    void SpeechBox(Transform root, string speaker, Texture2D portrait, string words, string feedback, string info)
    {
        var box = Box(root, "Speech", 0, 106, -40, 180, DialogueInk).rectTransform;
        box.anchorMin = Vector2.zero;
        box.anchorMax = Vector2.right;
        hud.Art.Corners(box, 46);
        if (portrait)
        {
            var frame = Box(box, "Portrait", 103, 0, 148, 148, Ink).rectTransform;
            frame.anchorMin = frame.anchorMax = new Vector2(0,.5f);
            var head = new GameObject("Headshot", typeof(RectTransform)).AddComponent<RawImage>();
            head.transform.SetParent(frame, false);
            head.raycastTarget = false;
            head.texture = portrait;
            head.rectTransform.sizeDelta = new Vector2(122,122);
            hud.Art.Stamp(frame, "Square", 0, 0, 156, 156);
        }

        float left = portrait ? 198 : 44;
        var name = hud.Label(box, speaker, left + 132, 54, 264, TextAlignmentOptions.Left);
        name.rectTransform.anchorMin = name.rectTransform.anchorMax = new Vector2(0,.5f);
        name.rectTransform.sizeDelta = new Vector2(264,36);
        name.fontSizeMin = 18;
        name.fontSizeMax = name.fontSize = 26;
        name.enableAutoSizing = true;
        name.color = FocusColor;
        TextRow(info, left + 270, 54, 36, 17, TextAlignmentOptions.Right).color = new Color(.81f,.72f,.60f);
        var rule = Box(box, "Rule", (left - 44)/2, 31, -left - 44, 1, Bronze).rectTransform;
        Stretch(rule);
        TextRow(words, left, -5, 68, 25, TextAlignmentOptions.Left);
        if (!string.IsNullOrEmpty(feedback))
        {
            var marker = hud.Art.Stamp(box, "Diamond", left + 8, -58, 16, 16);
            if (marker) marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(0,.5f);
            TextRow(feedback, left + 24, -58, 36, 17, TextAlignmentOptions.Left).color = FocusColor;
        }

        TMP_Text TextRow(string text, float inset, float y, float height, float size, TextAlignmentOptions alignment)
        {
            float width = -inset - 44;
            var row = hud.Label(box, text, (inset - 44)/2, y, width, alignment);
            Stretch(row.rectTransform);
            row.rectTransform.sizeDelta = new Vector2(width, height);
            row.fontSizeMin = 14;
            row.fontSizeMax = row.fontSize = size;
            row.enableAutoSizing = true;
            return row;
        }

        void Stretch(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0,.5f);
            rect.anchorMax = new Vector2(1,.5f);
        }
    }
}
