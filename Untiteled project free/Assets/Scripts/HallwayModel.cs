using UnityEngine;

// Resolve the mesh from the imported model, independent of Unity's local mesh ID.
[ExecuteAlways, RequireComponent(typeof(MeshFilter))]
public sealed class HallwayModel : MonoBehaviour
{
    [SerializeField] string modelName;

    void OnEnable()
    {
        if (string.IsNullOrEmpty(modelName)) return;
        var model = Resources.Load<GameObject>(modelName);
        var source = model ? model.GetComponentInChildren<MeshFilter>(true) : null;
        if (!source || !source.sharedMesh)
        {
            Debug.LogWarning($"Could not load {modelName}. Keeping the fallback mesh.", this);
            return;
        }
        var filter = GetComponent<MeshFilter>();
        if (filter.sharedMesh != source.sharedMesh)
            filter.sharedMesh = source.sharedMesh;
    }
}
