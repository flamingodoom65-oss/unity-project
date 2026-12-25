using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerSounds : MonoBehaviour
{
    [Range(0f, 1f)] public float sfxVolume = .35f;
    [SerializeField] AudioClip walk, run, jump, crouch;

    AudioSource feet, actions;
    Vector3 previous;
    float stride;
    bool alternate;

    void Awake()
    {
        feet = CreateSource();
        actions = CreateSource();
        previous = transform.position;
    }

    AudioSource CreateSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.volume = sfxVolume;
        return source;
    }

    void Update()
    {
        if (feet.volume != sfxVolume)
            feet.volume = actions.volume = sfxVolume;
    }

    public void Step(Vector3 position, bool movingOnGround, bool running, bool low)
    {
        Vector3 delta = position - previous;
        previous = position;
        delta.y = 0;
        if (!movingOnGround || delta.sqrMagnitude < .000001f || delta.sqrMagnitude > 1f)
        {
            stride = 0;
            return;
        }

        // Trigger from actual travel so pushing against a wall stays quiet.
        float length = low ? 2.4f : running ? 3.2f : 3.35f;
        stride += delta.magnitude / length;
        if (stride < .5f) return;
        stride -= 1f;
        alternate = !alternate;
        feet.pitch = alternate ? .965f : 1.035f;
        AudioClip step = running ? run : walk;
        feet.volume = sfxVolume;
        if (step) feet.PlayOneShot(step, low ? .45f : .85f);
    }

    public void Jump()
    {
        feet.Stop();
        Play(jump);
    }

    public void ChangeStance() => Play(crouch, .65f);

    public void Play(AudioClip clip, float gain = 1f)
    {
        if (clip) actions.PlayOneShot(clip, gain);
    }
}
