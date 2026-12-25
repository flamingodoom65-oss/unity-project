using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider), typeof(MeshRenderer))]
public class BouncyBall : MonoBehaviour
{
    [Header("Scene references")]
    [SerializeField] private CapsuleCollider player;
    [SerializeField] private Collider platform;

    [Header("Bounce control")]
    [Min(0f), Tooltip("Multiplier for vertical bounce speed. 1 = normal, 0 = no upward bounce.")]
    public float bounceStrength = 1f;

    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float chaseSpeed = 5.2f;
    [SerializeField, Min(0.1f)] private float chaseAcceleration = 14f;
    [SerializeField, Min(0.1f)] private float reboundSpeed = 8.5f;
    [SerializeField, Min(0.1f)] private float reboundUpSpeed = 7.5f;
    [SerializeField, Min(0f)] private float reboundDuration = 1.0f;
    [SerializeField, Min(0.1f)] private float groundHopSpeed = 6.8f;

    [Header("Spawn")]
    [SerializeField, Min(0f)] private float minSpawnDistance = 8f;
    [SerializeField, Min(0.1f)] private float maxSpawnDistance = 18f;
    [SerializeField, Min(0.1f)] private float fallDepth = 4f;

    private const float SpawnClearance = 0.25f;
    private const int SpawnAttempts = 64;

    private Rigidbody body;
    private SphereCollider sphere;
    private MeshRenderer ballRenderer;
    private float radius;
    private Vector3 initialSpawn;
    private float reboundUntil;
    private float nextGroundHop;
    private bool ready;
    private bool waitingForRespawn;

    private void Start()
    {
        body = GetComponent<Rigidbody>();
        sphere = GetComponent<SphereCollider>();
        ballRenderer = GetComponent<MeshRenderer>();

        if (player == null || platform == null || !player.enabled || !platform.enabled)
        {
            Debug.LogError("Bouncy Ball needs the player's capsule and the platform collider.", this);
            gameObject.SetActive(false);
            return;
        }

        // Half the player's actual world-space height is the ball's radius.
        radius = player.bounds.size.y * 0.5f;
        transform.localScale = Vector3.one * (radius / sphere.radius);

        // Share the existing image material rather than importing a copy.
        if (player.TryGetComponent<Renderer>(out var playerRenderer))
            ballRenderer.sharedMaterial = playerRenderer.sharedMaterial;

        // Exclude the ball itself when checking possible spawn points.
        sphere.enabled = false;
        Physics.SyncTransforms();

        if (!TryChooseSpawn(out initialSpawn))
        {
            Debug.LogError("Bouncy Ball could not find a clear spawn on the platform.", this);
            gameObject.SetActive(false);
            return;
        }

        PlaceAtSpawn();
        ready = true;
    }

    private bool TryChooseSpawn(out Vector3 result)
    {
        Bounds bounds = platform.bounds;
        Vector3 playerCenter = player.bounds.center;
        float minX = bounds.min.x + radius + SpawnClearance;
        float maxX = bounds.max.x - radius - SpawnClearance;
        float minZ = bounds.min.z + radius + SpawnClearance;
        float maxZ = bounds.max.z - radius - SpawnClearance;

        if (minX <= maxX && minZ <= maxZ)
        {
            // Prefer a random position near the player so the first encounter
            // happens quickly on the large platform. Fall back to the full area.
            for (int i = 0; i < SpawnAttempts * 2; i++)
            {
                float x;
                float z;

                if (i < SpawnAttempts)
                {
                    float angle = Random.Range(0f, Mathf.PI * 2f);
                    float outerDistance = Mathf.Max(minSpawnDistance, maxSpawnDistance);
                    float distance = Random.Range(minSpawnDistance, outerDistance);
                    x = playerCenter.x + Mathf.Cos(angle) * distance;
                    z = playerCenter.z + Mathf.Sin(angle) * distance;
                }
                else
                {
                    x = Random.Range(minX, maxX);
                    z = Random.Range(minZ, maxZ);
                }

                if (x < minX || x > maxX || z < minZ || z > maxZ)
                    continue;

                // Raycast directly against the platform, not the nearby props.
                Ray ray = new Ray(new Vector3(x, bounds.max.y + radius + 1f, z), Vector3.down);
                if (!platform.Raycast(ray, out RaycastHit hit, bounds.size.y + radius + 2f))
                    continue;

                Vector3 candidate = hit.point + Vector3.up * (radius + SpawnClearance);
                if (hit.normal.y > 0.75f && IsSpawnClear(candidate))
                {
                    result = candidate;
                    return true;
                }
            }
        }

        result = default;
        return false;
    }

    private bool IsSpawnClear(Vector3 position)
    {
        return !Physics.CheckSphere(position, radius + 0.1f, Physics.AllLayers,
            QueryTriggerInteraction.Ignore);
    }

    private void FixedUpdate()
    {
        if (!ready)
            return;

        if (waitingForRespawn)
        {
            // If the player happens to occupy the original spawn, wait for
            // it to clear rather than spawning inside them.
            if (IsSpawnClear(initialSpawn))
                PlaceAtSpawn();
            return;
        }

        if (body.position.y < platform.bounds.min.y - radius - fallDepth)
        {
            BeginRespawn();
            return;
        }

        if (Time.fixedTime < reboundUntil)
            return; // Give the ball time to actually bounce away.

        Vector3 direction = player.bounds.center - body.position;
        direction.y = 0f;
        Vector3 desiredVelocity = direction.normalized * chaseSpeed;

        Vector3 currentVelocity = body.linearVelocity;
        Vector3 currentHorizontal = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
        Vector3 horizontal = Vector3.MoveTowards(currentHorizontal, desiredVelocity,
            chaseAcceleration * Time.fixedDeltaTime);

        // Steer only horizontally; let gravity and collisions handle bouncing.
        body.linearVelocity = new Vector3(horizontal.x, currentVelocity.y, horizontal.z);
    }

    private void OnCollisionEnter(Collision collision)
    {
        HandleContact(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        HandleContact(collision);
    }

    private void HandleContact(Collision collision)
    {
        if (!ready || waitingForRespawn)
            return;

        float bounceScale = Mathf.Max(0f, bounceStrength);

        if (collision.collider == player)
        {
            if (Time.fixedTime < reboundUntil)
                return;

            Vector3 away = body.position - player.bounds.center;
            away.y = 0f;
            if (away.sqrMagnitude < 0.001f)
            {
                away = collision.GetContact(0).normal;
                away.y = 0f;
            }
            if (away.sqrMagnitude < 0.001f)
            {
                away = player.transform.forward;
                away.y = 0f;
            }

            body.linearVelocity = away.normalized * reboundSpeed + Vector3.up * (reboundUpSpeed * bounceScale);
            reboundUntil = Time.fixedTime + reboundDuration;
            return;
        }

        // Higher hops let the ball travel farther before touching the platform.
        if (collision.collider != platform || Time.fixedTime < nextGroundHop)
            return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y <= 0.5f)
                continue;

            Vector3 velocity = body.linearVelocity;
            velocity.y = Mathf.Max(velocity.y, groundHopSpeed * bounceScale);
            body.linearVelocity = velocity;
            nextGroundHop = Time.fixedTime + 0.15f;
            break;
        }
    }

    private void BeginRespawn()
    {
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        sphere.enabled = false;
        ballRenderer.enabled = false;
        body.useGravity = false;
        waitingForRespawn = true;

        if (IsSpawnClear(initialSpawn))
            PlaceAtSpawn();
    }

    private void PlaceAtSpawn()
    {
        body.position = initialSpawn;
        body.rotation = Quaternion.identity;
        body.useGravity = true;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        sphere.enabled = true;
        ballRenderer.enabled = true;
        reboundUntil = 0f;
        nextGroundHop = 0f;
        waitingForRespawn = false;
        body.WakeUp();
    }
}
