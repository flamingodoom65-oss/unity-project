using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Camera)), DisallowMultipleComponent]
public sealed class RetroDisplay : MonoBehaviour
{
    [SerializeField] Shader displayShader;
    [SerializeField, Range(180, 540)] int verticalPixels = 240;
    [SerializeField, Range(0, 1)] float dithering = .78f;
    [SerializeField, Range(0, 1)] float vignette = .32f;
    [SerializeField, Range(0, 1)] float grade = .65f;
    [SerializeField, Range(0, 1)] float vertexSnap = .55f;
    [SerializeField, Range(0, 1)] float affineWarp = .28f;

    Camera world;
    RenderTexture frame, original;
    GameObject output;
    RawImage screen;
    Material palette;

    void OnEnable()
    {
        if (!displayShader || !displayShader.isSupported) return;
        world = GetComponent<Camera>();
        original = world.targetTexture;
        palette = new Material(displayShader);
        // Keep the existing overlay HUD and prompts at native resolution.
        output = new GameObject("Retro output", typeof(Camera));
        output.transform.SetParent(transform, false);
        var clear = output.GetComponent<Camera>();
        clear.cullingMask = 0;
        clear.clearFlags = CameraClearFlags.SolidColor;
        clear.backgroundColor = Color.black;
        clear.allowHDR = clear.allowMSAA = false;
        clear.depth = world.depth + 1;
        var canvas = new GameObject("World pixels", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -100;
        screen = new GameObject("Frame", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        screen.transform.SetParent(canvas.transform, false);
        screen.raycastTarget = false;
        screen.material = palette;
        screen.rectTransform.anchorMin = Vector2.zero;
        screen.rectTransform.anchorMax = Vector2.one;
        screen.rectTransform.offsetMin = screen.rectTransform.offsetMax = Vector2.zero;
        LateUpdate();
    }

    void LateUpdate()
    {
        if (!palette) return;
        var session=GameSession.Current;
        int detail=session?DisplayChoice.Rows[session.Video.Pixels]:0;
        int height = detail>0?detail:Mathf.Clamp(verticalPixels,180,540);
        int width = Mathf.Max(1, Mathf.RoundToInt(height * (float)Screen.width / Mathf.Max(1, Screen.height)));
        if (!frame || frame.width != width || frame.height != height)
        {
            var old = frame;
            frame = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                name = "Retro world", antiAliasing = 1
            };
            frame.Create();
            world.targetTexture = frame;
            screen.texture = frame;
            if (old) Destroy(old);
        }
        // Leave contrast, brightness, pixel resolution and the native HUD alone.
        float strength = GameSession.Current ? GameSession.Current.Profile.Distortion * .01f : 1f;
        if(session && session.Profile.Reduced) strength=0;
        if(session && !session.Profile.Reduced && session.Run.Home.Horror.Patrol && session.Run.Home.Horror.Warped)
        {
            // A slow bend in the world pass only. The monitor UI and journal stay fixed.
            strength*=1.24f+.22f*Mathf.Sin((float)session.Run.Clock.ActiveSeconds*2f);
        }
        palette.SetVector("_Look", new Vector4(dithering * strength, vignette, grade, 0));
        Shader.SetGlobalVector("_HallRetro",
            new Vector4(width, height, vertexSnap * strength, affineWarp * strength));
    }

    void OnDisable()
    {
        if (world && world.targetTexture == frame) world.targetTexture = original;
        if (palette) Shader.SetGlobalVector("_HallRetro", Vector4.zero);
        if (screen)
        {
            var overlay = screen.transform.parent.gameObject;
            overlay.SetActive(false);
            Destroy(overlay);
        }
        if (output) { output.SetActive(false); Destroy(output); }
        if (frame) Destroy(frame);
        if (palette) Destroy(palette);
        frame = null;
        palette = null;
    }
}
