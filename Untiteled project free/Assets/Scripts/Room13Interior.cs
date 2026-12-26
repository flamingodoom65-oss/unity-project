using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Only change this instance of the apartment. One material per imported material.
[DefaultExecutionOrder(-100)]
public sealed class Room13Interior : MonoBehaviour
{
    [SerializeField] Transform model;
    [SerializeField] Shader litShader;
    [SerializeField] Shader roomShader;
    readonly Dictionary<Material, Material> converted = new();

    void Awake()
    {
        // The source has a full-size point light inside the fridge.
        foreach (var light in model.GetComponentsInChildren<Light>(true))
            light.enabled = false;

        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
        {
            // These two bathroom props alone contain over 630k source vertices.
            // Keep them visible without drawing them again for each point-light shadow map.
            if (renderer.name is "Mesh1.0" or "Mesh_0")
                renderer.shadowCastingMode = ShadowCastingMode.Off;

            var slots = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < slots.Length; i++)
            {
                var source = slots[i];
                if (!source) continue;
                if (!converted.TryGetValue(source, out var replacement))
                {
                    replacement = ConvertMaterial(source);
                    converted.Add(source, replacement);
                }
                if (!replacement) continue;
                slots[i] = replacement;
                changed = true;
            }
            if (changed) renderer.sharedMaterials = slots;
        }
    }

    Material ConvertMaterial(Material source)
    {
        bool urp = source.HasProperty("_BaseMap");
        if (!urp && !source.HasProperty("_MainTex")) return null;

        // Leave glass, cutouts and emissive details on their original URP shaders.
        bool opaque = source.renderQueue <= (int)RenderQueue.GeometryLast &&
            !source.IsKeywordEnabled("_ALPHATEST_ON") && !source.IsKeywordEnabled("_EMISSION");
        bool retro = opaque && roomShader && roomShader.isSupported;
        if (!retro && urp) return null;

        // Legacy Standard materials still need a URP fallback.
        var result = new Material(retro ? roomShader : litShader) { name = source.name + " (Room 13)" };
        string map = urp ? "_BaseMap" : "_MainTex";
        string tint = urp ? "_BaseColor" : "_Color";
        result.SetTexture("_BaseMap", source.GetTexture(map));
        result.SetTextureScale("_BaseMap", source.GetTextureScale(map));
        result.SetTextureOffset("_BaseMap", source.GetTextureOffset(map));
        if (source.HasProperty(tint)) result.SetColor("_BaseColor", source.GetColor(tint));
        if (source.HasProperty("_Cull")) result.SetFloat("_Cull", source.GetFloat("_Cull"));
        if (!retro) result.SetFloat("_Smoothness", .14f);
        return result;
    }

    void OnDestroy()
    {
        foreach (var material in converted.Values)
            if (material) Destroy(material);
    }
}
