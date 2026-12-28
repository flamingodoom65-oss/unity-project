using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SurvivalStats), typeof(CapsuleCollider))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] float speed = 7.5f;
    [SerializeField] float sprintMultiplier = 1.5f;
    [SerializeField, Min(.1f)] float jumpHeight = 2f;
    [SerializeField, Min(.1f)] float timeToApex = .36f;
    [SerializeField, Min(1)] float fallMultiplier = 1.35f;
    [SerializeField, Range(.4f, .9f)] float crouchRatio = .47f;
    [SerializeField, Range(.1f, 1f)] float crouchSpeed = .5f;

    const float Grace = .11f;
    const float GroundNormal = .65f;
    float jumpUntil = -1, groundedUntil = -1;
    Rigidbody body;
    SurvivalStats stats;
    PlayerSounds sounds;
    bool onFloor;
    CapsuleCollider capsule;
    PhysicsMaterial slide;
    Vector3 standingScale;
    float standingHeight;
    Vector2 move;
    bool sprint, wantsCrouch, crouched;
    readonly Collider[] overhead = new Collider[16];
    readonly Vector3[] walls = new Vector3[8];
    int wallCount;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.sleepThreshold = 0f;
        stats = GetComponent<SurvivalStats>();
        sounds = GetComponent<PlayerSounds>();
        capsule = GetComponent<CapsuleCollider>();
        standingScale = transform.localScale;
        standingHeight = capsule.bounds.size.y;

        // Put friction control on the player so new scenery needs no setup.
        slide = new PhysicsMaterial("Player slide")
        {
            staticFriction = 0f,
            dynamicFriction = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum
        };
        capsule.sharedMaterial = slide;
    }

    void OnDestroy()
    {
        if (slide) Destroy(slide);
    }

    void Update()
    {
        if (GameInput.Blocked)
        {
            move = Vector2.zero;
            wantsCrouch = crouched;
            sprint = false;
            jumpUntil = -1;
            return;
        }
        move = GameInput.Move;
        wantsCrouch = GameInput.Crouch;
        bool run = !wantsCrouch && !crouched && GameInput.Sprint;
        sprint = stats.UpdateSprint(run && move != Vector2.zero, Time.deltaTime);
        if (GameInput.JumpPressed) jumpUntil = Time.time + Grace;
    }

    void FixedUpdate()
    {
        UpdateStance();
        float multiplier = crouched ? crouchSpeed : sprint ? sprintMultiplier : 1f;
        Vector3 velocity = (transform.right * move.x + transform.forward * move.y)
            * speed * multiplier;

        // Remove only the part pressing into a wall. Keep lateral and vertical motion.
        for (int i = 0; i < wallCount; i++)
            velocity -= walls[i] * Mathf.Min(0, Vector3.Dot(velocity, walls[i]));
        wallCount = 0;
        velocity.y = VerticalSpeed(body.linearVelocity.y);
        body.linearVelocity = velocity;
        if (sounds) sounds.Step(body.position, onFloor && move != Vector2.zero, sprint, crouched);
        onFloor = false;
    }

    float VerticalSpeed(float vertical)
    {
        float dt = Time.fixedDeltaTime;
        float gravity = 2f * jumpHeight / (timeToApex * timeToApex);
        if (Time.time <= jumpUntil && Time.time <= groundedUntil)
        {
            // Half-step correction for the physics integrator.
            vertical = gravity * (timeToApex + .5f * dt);
            jumpUntil = groundedUntil = -1;
            onFloor = false;
            if (sounds) sounds.Jump();
        }
        if (vertical <= 0f) gravity *= fallMultiplier;
        // Unity applies its own gravity after FixedUpdate.
        return vertical - (gravity + Physics.gravity.y) * dt;
    }

    void UpdateStance()
    {
        if (wantsCrouch == crouched || (!wantsCrouch && !CanStand())) return;
        float height = wantsCrouch ? standingHeight * crouchRatio : standingHeight;
        float shift = (height - capsule.bounds.size.y) * .5f;
        // The centered capsule, player mesh and child camera move together.
        Vector3 scale = standingScale;
        scale.y *= height / standingHeight;
        transform.localScale = scale;
        body.position += Vector3.up * shift;
        crouched = wantsCrouch;
        if (sounds) sounds.ChangeStance();
    }

    bool CanStand()
    {
        Bounds bounds = capsule.bounds;
        float radius = bounds.extents.x;
        Vector3 top = bounds.center + Vector3.up * (bounds.extents.y - radius);
        Vector3 goal = top + Vector3.up * (standingHeight - bounds.size.y);
        int count = Physics.OverlapCapsuleNonAlloc(top, goal, radius - .005f, overhead,
            Physics.AllLayers, QueryTriggerInteraction.Ignore);
        if (count == overhead.Length) return false;
        for (int i = 0; i < count; i++)
            if (overhead[i].attachedRigidbody != body) return false;
        return true;
    }

    void OnCollisionEnter(Collision hit) => CheckContacts(hit);
    void OnCollisionStay(Collision hit) => CheckContacts(hit);

    void CheckContacts(Collision hit)
    {
        if (hit.gameObject.TryGetComponent<BouncyBall>(out _)) return;
        for (int i = 0; i < hit.contactCount; i++)
        {
            Vector3 normal = hit.GetContact(i).normal;
            if (normal.y > GroundNormal)
            {
                // Climbing a flight has upward speed even with both feet on the ramp.
                if (Vector3.Dot(body.linearVelocity, normal) <= .1f)
                {
                    groundedUntil = Time.time + Grace;
                    onFloor = true;
                }
            }
            else if (normal.y > -GroundNormal && wallCount < walls.Length)
            {
                normal.y = 0;
                walls[wallCount++] = normal.normalized;
            }
        }
    }
}
