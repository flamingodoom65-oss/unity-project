using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerSounds : MonoBehaviour
{
    [Range(0f, 1f)] public float sfxVolume = .35f;
    public float Gain => sfxVolume * (GameSession.Current ? GameSession.Current.Profile.Effects*.01f : 1f);
    [SerializeField] AudioClip walk, run, jump, crouch, eat, drink;
    [SerializeField] AudioClip applePickup, waterPickup;

    [SerializeField] AudioClip bedSheets, computerOn, computerOff, notebookOpen, notebookClose;
    [SerializeField] AudioClip lightOn, lightOff, fridgeOpen, fridgeClose;
    [SerializeField] AudioClip pocketsOpen, pocketsClose;

    AudioSource feet, actions, interactions, items;
    FootstepSurface surface;
    Vector3 previous;
    float stride;
    bool alternate;

    void Awake()
    {
        feet = CreateSource();
        actions = CreateSource();
        previous = transform.position;
    }

    AudioSource CreateSource(bool ignorePause = false)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.ignoreListenerPause = ignorePause;
        source.spatialBlend = 0;
        source.volume = Gain;
        return source;
    }

    void Update()
    {
        if (feet.volume == Gain) return;
        feet.volume = actions.volume = Gain;
        if (interactions) interactions.volume = Gain;
        if (items) items.volume = Gain;
        if (echo) echo.volume = Gain;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<FootstepSurface>(out var floor)) surface = floor;
    }

    void OnTriggerExit(Collider other)
    {
        if (surface && other.gameObject == surface.gameObject) surface = null;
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
        AudioClip step = surface && surface.isActiveAndEnabled ? surface.Step(alternate) : null;
        bool surfaceRun = step && running;
        if (!step) step = running ? run : walk;
        feet.pitch = (alternate ? .965f : 1.035f) * (surfaceRun ? 1.12f : 1f);
        feet.volume = Gain;
        if (step) feet.PlayOneShot(step, low ? .45f : surfaceRun ? 1f : .85f);
    }

    public void OmenCue(Omen kind)
    {
        var clip=kind switch
        {
            Omen.Gamma => computerOff, Omen.TheCook => fridgeOpen,
            Omen.TheShadow or Omen.Dream => bedSheets, Omen.HoleCake => notebookClose,
            Omen.Mummy => crouch, Omen.Knock => walk, _ => lightOff
        };
        if(!clip) return;
        if(!echo) echo=CreateSource(true);
        echo.volume=Gain;
        echo.pitch=kind==Omen.Mummy ? .51f : .68f;
        echo.PlayOneShot(clip,.48f);
    }
    AudioSource echo;
    AudioClip ring;

    // A soft, narrow-band telephone ringback for the collectible phone.
    // Generate it once on first inspection without adding a streaming dependency.
    public void Telephone()
    {
        if(!ring)
        {
            const int rate=11025;
            var samples=new float[rate];
            for(int i=0;i<rate;i++)
            {
                float t=(i%(rate/2))/(float)rate;
                if(t>=.32f) continue;
                float edge=Mathf.Min(1f,Mathf.Min(t,.32f-t)*75);
                samples[i]=.15f*edge*(Mathf.Sin(2*3.141593f*411*t)+Mathf.Sin(2*3.141593f*438*t));
            }
            ring=AudioClip.Create("Lobby receiver",rate,1,rate,false);
            ring.SetData(samples,0);
        }
        if(!echo) echo=CreateSource(true);
        echo.Stop();
        echo.volume=Gain;
        echo.pitch=1;
        echo.PlayOneShot(ring,.66f);
    }

    void OnDestroy() { if(ring) Destroy(ring); }
    public void RustleSheets() => PlayInteraction(bedSheets);
    public void OpenNotebook() => PlayInteraction(notebookOpen);
    public void CloseNotebook() => PlayInteraction(notebookClose);
    public void SwitchLight(bool on) => Play(on ? lightOn : lightOff);
    public void FridgeDoor(bool open) => PlayInteraction(open ? fridgeOpen : fridgeClose);
    public void Pockets(bool open) => PlayInteraction(open ? pocketsOpen : pocketsClose);
    public void ComputerPower(bool on) => PlayInteraction(on ? computerOn : computerOff);

    void PlayInteraction(AudioClip clip)
    {
        if (!clip || !isActiveAndEnabled) return;
        if (!interactions) interactions = CreateSource(ignorePause: true);
        // A quick exit replaces any opening sound that is still playing.
        interactions.Stop();
        interactions.clip = clip;
        interactions.Play();
    }

    public void Jump()
    {
        feet.Stop();
        Play(jump);
    }

    public void Pickup(Supply item)
    {
        if (item == Supply.Healthy) PlayItem(applePickup);
        else if (item == Supply.Water) PlayItem(waterPickup);
    }

    public void Consume(Supply item) => PlayItem(item == Supply.Water ? drink : eat);

    void PlayItem(AudioClip clip)
    {
        if (!clip || !isActiveAndEnabled) return;
        // The fridge pauses gameplay audio. Its door must not interrupt item sounds.
        if (!items) items = CreateSource(ignorePause: true);
        items.PlayOneShot(clip, 1f);
    }

    public void ChangeStance() => Play(crouch, .65f);

    public void Play(AudioClip clip, float gain = 1f)
    {
        if (clip) actions.PlayOneShot(clip, gain);
    }
}
