using UnityEngine;

// A fixed point in the room. These sources follow the session's pause and master volume.
[DisallowMultipleComponent]
public sealed class SpatialSound : MonoBehaviour
{
    [SerializeField] AudioClip clip;
    [SerializeField, Range(0, 1)] float volume = .2f;
    [SerializeField, Min(2)] float range = 8f;
    [SerializeField] bool loop;

    AudioSource source;

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 1.6f;
        source.maxDistance = range;
        source.dopplerLevel = 0f;
        source.loop = loop;
        source.volume = volume;
        source.clip = clip;
    }

    void OnEnable()
    {
        if (loop && clip) source.Play();
    }

    void OnDisable() => source.Stop();

    public void Play(float pitch)
    {
        if (!clip || !isActiveAndEnabled) return;
        source.pitch = pitch;
        source.Play();
    }
}
