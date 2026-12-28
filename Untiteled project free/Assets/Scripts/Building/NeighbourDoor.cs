using UnityEngine;

// A visitor can always leave, even when the host's shift ends mid-visit.
[RequireComponent(typeof(BoxCollider), typeof(LandingPoint))]
public sealed class NeighbourDoor : MonoBehaviour
{
    const float Speed = 135f;
    const float HoldSeconds = 4f;
    const float ClearSeconds = .4f;
    enum Motion { Shut, Opening, Open, Closing }

    LandingPoint point;
    BoxCollider panel;
    CapsuleCollider player;
    PlayerSounds sounds;
    AudioSource source;
    Motion motion;
    bool fromInside;
    float angle, clearTime;

    // On Floor 3 every flat is on the +X side of the hall. Use the fixed frame,
    // not the rotating panel, to tell which side of the threshold the player is on.
    Vector3 FromHinge => transform.parent.InverseTransformPoint(player.transform.position) - transform.localPosition;
    bool Inside => player && FromHinge.x > 0;

    public string Prompt => motion switch
    {
        Motion.Shut when !Inside => "Knock / " + point.Person,
        Motion.Open or Motion.Opening => "Close door",
        _ => "Open door"
    };

    void Awake()
    {
        panel = GetComponent<BoxCollider>();
        point = GetComponent<LandingPoint>();
        source = SpatialSound.CreateSource(gameObject, 11f);
    }

    // The invitation pauses the listener. Only the knock plays through that pause.
    internal void Knock() => Play(point.Building.doorKnock, true);

    void Play(AudioClip clip, bool duringMenu = false)
    {
        if (!clip) return;
        source.ignoreListenerPause = duringMenu;
        source.volume = (sounds ? sounds.sfxVolume : .35f) * .65f;
        source.clip = clip;
        source.Play();
    }

    // Only a new arrival from the hall needs the visiting-hours menu.
    internal bool Use(SurvivalStats user)
    {
        player = user.GetComponent<CapsuleCollider>();
        sounds = user.GetComponent<PlayerSounds>();
        if (motion == Motion.Shut)
        {
            if (!Inside) return false;
            fromInside = true;
            motion = Motion.Opening;
        }
        else motion = motion == Motion.Closing ? Motion.Opening : Motion.Closing;
        return true;
    }

    internal void OpenInward()
    {
        fromInside = false;
        motion = Motion.Opening;
    }

    bool InSweep(Vector3 offset)
    {
        // Allow for the capsule and handle all the way around the free edge.
        float margin = player.bounds.extents.x + .23f;
        float reach = panel.size.z * .5f - panel.center.z + margin;
        float depth = fromInside ? -offset.x : offset.x;
        return depth > -margin && offset.z < margin &&
            depth * depth + offset.z * offset.z < reach * reach;
    }

    void FixedUpdate()
    {
        if (motion == Motion.Shut) return;
        if (motion == Motion.Open)
        {
            if (player && InSweep(FromHinge))
            {
                clearTime = 0;
                return;
            }
            clearTime += Time.fixedDeltaTime;
            if (clearTime < (Inside != fromInside ? ClearSeconds : HoldSeconds)) return;
            motion = Motion.Closing;
        }

        bool opening = motion == Motion.Opening;
        float target = opening ? 90f : 0f;
        float next = Mathf.MoveTowards(angle,target,Speed * Time.fixedDeltaTime);
        var rotation = Quaternion.Euler(0,fromInside ? next : -next,0);
        if (player && Physics.ComputePenetration(panel,transform.position,transform.parent.rotation * rotation,
            player,player.transform.position,player.transform.rotation,out _,out _))
        {
            // Someone stepped back into the closing door. Give them room again.
            if (!opening) motion = Motion.Opening;
            return;
        }

        // A blocked swing or a reversal in mid-air never hits the latch.
        if (angle == 0 && next > 0) Play(point.Building.doorOpen);
        else if (angle > 0 && next == 0) Play(point.Building.doorClose);
        transform.localRotation = rotation;
        angle = next;
        if (angle != target) return;
        motion = opening ? Motion.Open : Motion.Shut;
        clearTime = 0;
    }
}
