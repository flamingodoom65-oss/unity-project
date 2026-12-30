using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static SurvivalHud;

// The sprite sheets are sliced at import. Reuse those sprites across all pages of this HUD.
internal sealed class HudArt
{
    readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    readonly Dictionary<char, Sprite> glyphs = new Dictionary<char, Sprite>();

    internal HudArt()
    {
        foreach (var sprite in Resources.LoadAll<Sprite>("Room13UI"))
        {
            string name = sprite.name;
            sprites.Add(name, sprite);
            if (name.StartsWith("Glyph_")) glyphs.Add(name[name.Length - 1], sprite);
            else if (name == "Diamond") glyphs.Add('/', sprite);
        }
    }

    internal Sprite Get(string name) => sprites.TryGetValue(name, out var sprite) ? sprite : null;

    internal Image Stamp(Transform parent, string name, float x, float y, float width, float height)
    {
        var sprite = Get(name);
        if (!sprite) return null;
        var image = Box(parent, name, x, y, width, height, Color.white);
        image.sprite = sprite;
        return image;
    }

    internal bool Icon(Transform parent, string name, float x, float y, float size)
    {
        var icon = Stamp(parent, name, x, y, size, size);
        if (!icon) return false;
        icon.preserveAspect = true;
        return true;
    }

    internal void Corners(RectTransform panel, float size)
    {
        Corner("UpperLeft", 0, 1);
        Corner("UpperRight", 1, 1);
        Corner("UpperLeft", 0, 0);
        Corner("UpperRight", 1, 0);

        void Corner(string name, int x, int y)
        {
            var corner = Stamp(panel, name, (.5f - x) * size, (.5f - y) * size, size, size);
            if (!corner) return;
            corner.rectTransform.anchorMin = corner.rectTransform.anchorMax = new Vector2(x,y);
            if (y == 0) corner.rectTransform.localScale = new Vector3(1,-1,1);
        }
    }

    internal void ButtonFrame(Image background, bool square)
    {
        var rect = background.rectTransform;
        if (square)
        {
            Stamp(rect, "Square", 0, 0, rect.sizeDelta.x, rect.sizeDelta.y);
            return;
        }
        // The inset receives the button's colour transitions. The metal rim stays bright.
        background.sprite = Get("ButtonInset");
        background.type = Image.Type.Sliced;
        var rim = Stamp(rect, "ButtonRim", 0, 0, rect.sizeDelta.x, rect.sizeDelta.y);
        if (rim) rim.type = Image.Type.Sliced;
    }

    internal void Heading(SurvivalHud hud, Transform parent, string title, float y, float width)
    {
        // Treat the slash between two sections as an ornamental separator.
        string text = title.Replace("   /   ", " / ");
        float units = 0;
        foreach (char c in text)
        {
            if (c != ' ' && !glyphs.ContainsKey(c))
            {
                var fallback = hud.Label(parent, title, 0, y, width, TextAlignmentOptions.Center);
                fallback.fontSize = 26;
                fallback.color = FocusColor;
                return;
            }
            units += Advance(c);
        }

        float size = Mathf.Min(34, width / units);
        float x = -units * size * .5f;
        foreach (char c in text)
        {
            float advance = Advance(c) * size;
            if (c != ' ')
            {
                float height = c == '/' ? size * .57f : size;
                Stamp(parent, glyphs[c].name, x + advance * .5f, y, advance - size * .065f, height);
            }
            x += advance;
        }

        float Advance(char c)
        {
            if (c == ' ') return .45f;
            if (c == '/') return .64f;
            var rect = glyphs[c].rect;
            return .065f + .86f * rect.width / rect.height;
        }
    }
}
