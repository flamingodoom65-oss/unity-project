using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Limit import fixes to this instance. Never change the FBX or its shared materials.
[DefaultExecutionOrder(-100)]
public sealed class Room13Interior : MonoBehaviour
{
    [SerializeField] Transform model;
    [SerializeField] Shader litShader;
    readonly Dictionary<Material, Material> converted = new();

    void Awake()
    {
        // The source has a full-size point light inside the fridge.
        foreach (var light in model.GetComponentsInChildren<Light>(true))
            light.enabled = false;

        // Some Unity import settings leave embedded FBX materials on Standard.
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
                if (!source || source.HasProperty("_BaseMap") || !source.HasProperty("_MainTex"))
                    continue;

                if (!converted.TryGetValue(source, out var lit))
                {
                    lit = new Material(litShader) { name = source.name + " (Room 13)" };
                    lit.SetTexture("_BaseMap", source.mainTexture);
                    lit.SetTextureScale("_BaseMap", source.mainTextureScale);
                    lit.SetTextureOffset("_BaseMap", source.mainTextureOffset);
                    if (source.HasProperty("_Color")) lit.SetColor("_BaseColor", source.color);
                    lit.SetFloat("_Smoothness", .14f);
                    converted.Add(source, lit);
                }
                slots[i] = lit;
                changed = true;
            }
            if (changed) renderer.sharedMaterials = slots;
        }
    }

    void OnDestroy()
    {
        foreach (var material in converted.Values) Destroy(material);
    }
}
