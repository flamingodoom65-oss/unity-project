using System;
using System.Collections.Generic;
using UnityEngine;

// A small orthographic portrait in model space. Render once while the original
// vertex colours are available, independent of room lighting, animation and scale.
internal sealed class Headshot
{
    const int Size = 80;
    readonly Color32[] pixels = new Color32[Size * Size];
    readonly float[] depth = new float[Size * Size];

    internal static Texture2D Make(string name, HouseMesh body, HouseMesh sleeve = null)
    {
        var photo = new Headshot();
        body.DrawIn(photo, Vector3.zero);
        if (sleeve != null) sleeve.DrawIn(photo, sleeve.Node.transform.localPosition);
        var image = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };
        photo.FinishFrame();
        image.SetPixels32(photo.pixels);
        image.Apply(false, true);
        return image;
    }

    Headshot()
    {
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            int i = y * Size + x;
            depth[i] = float.PositiveInfinity;
            int dx = x - 34, dy = y - 47;
            int light = Math.Max(0, 62 - (dx * dx + dy * dy) / 37) + ((x ^ y) & 1) * 4;
            pixels[i] = new Color32((byte)(27 + light), (byte)(18 + light * 2 / 3), (byte)(18 + light / 2), 255);
        }
    }

    // Cut the corners under the metal frame and dither the falloff at its edges.
    void FinishFrame()
    {
        for (int i = 0; i < pixels.Length; i++)
        {
            int x = i % Size, y = i / Size;
            int dx = x - Size / 2, dy = y - Size / 2;
            if (Math.Abs(dx) + Math.Abs(dy) > Size - 10)
            {
                pixels[i] = default;
                continue;
            }
            float light = 1.07f - (dx * dx + dy * dy) / 6100f;
            float grain = ((x ^ y) & 1) * 4;
            var c = pixels[i];
            pixels[i] = new Color32(Channel(c.r * light + grain), Channel(c.g * light + grain),
                Channel(c.b * light + grain), 255);
        }
    }

    // Residents face local -X. Turn the face slightly towards the text.
    static Vector3 Project(Vector3 p)
    {
        float away = .93f * p.x - .37f * p.z;
        float up = p.y - 2.84f;
        return new Vector3(Size * (.49f - (.37f * p.x + .93f * p.z) / 1.30f),
            Size * (.50f + (up + .09f * away) / 1.30f), away - .09f * up);
    }

    internal void Draw(List<Vector3> vertices, List<Color32> colours, List<int> indices, Vector3 offset)
    {
        for (int i = 0; i < indices.Count; i += 3)
        {
            Vector3 a = vertices[indices[i]] + offset;
            Vector3 b = vertices[indices[i+1]] + offset;
            Vector3 c = vertices[indices[i+2]] + offset;
            if (Math.Max(a.y, Math.Max(b.y, c.y)) < 2.10f) continue;
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            float light = .51f + .72f * Math.Max(0, -.67f * n.x + .6f * n.y + .44f * n.z);
            Color32 rgb = colours[indices[i]];
            // HouseMesh uses alpha for surface codes, not opacity.
            var tint = new Color32(Channel(rgb.r * light), Channel(rgb.g * light), Channel(rgb.b * light), 255);
            Triangle(Project(a), Project(b), Project(c), tint);
        }
    }

    static byte Channel(float value) => (byte)Math.Min(255, value);
    static int Low(float a, float b, float c) => Math.Max(0, (int)Math.Min(a, Math.Min(b, c)));
    static int High(float a, float b, float c) => Math.Min(Size - 1, (int)Math.Max(a, Math.Max(b, c)));

    void Triangle(Vector3 a, Vector3 b, Vector3 c, Color32 tint)
    {
        Vector3 u = b - a, v = c - a;
        float area = u.x * v.y - u.y * v.x;
        if (Math.Abs(area) < .0001f) return;
        int left = Low(a.x, b.x, c.x), right = High(a.x, b.x, c.x);
        int bottom = Low(a.y, b.y, c.y), top = High(a.y, b.y, c.y);
        for (int y = bottom; y <= top; y++)
        for (int x = left; x <= right; x++)
        {
            float dx = x + .5f - a.x, dy = y + .5f - a.y;
            float s = (dx * v.y - dy * v.x) / area;
            float t = (dy * u.x - dx * u.y) / area;
            if (s < -.00001f || t < -.00001f || s + t > 1.00001f) continue;
            int i = y * Size + x;
            float z = a.z + s * u.z + t * v.z;
            if (z >= depth[i]) continue;
            depth[i] = z;
            pixels[i] = tint;
        }
    }
}
