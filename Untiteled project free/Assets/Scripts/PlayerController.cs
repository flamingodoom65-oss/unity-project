using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SurvivalStats))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] float speed = 7.5f;
    [SerializeField] float sprintMultiplier = 1.5f;
    [SerializeField, Min(0)] float jumpHeight = 1.65f;
    [SerializeField, Min(1)] float fallMultiplier = 1.7f;

    const float Grace = .11f;
    float jumpUntil = -1, groundedUntil = -1;
    Rigidbody body;
    SurvivalStats stats;
    Vector2 move;
    bool sprint;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.sleepThreshold = 0f; // Keep ground contact callbacks active while standing still.
        stats = GetComponent<SurvivalStats>();
    }

    void Update()
    {
        move = new Vector2(Axis(KeyCode.D, KeyCode.A), Axis(KeyCode.W, KeyCode.S)).normalized;
        sprint = stats.Tick(Input.GetKey(KeyCode.LeftShift) && move != Vector2.zero, Time.deltaTime);
        if (Input.GetKeyDown(KeyCode.Space)) jumpUntil = Time.time + Grace;
    }

    static int Axis(KeyCode positive, KeyCode negative) =>
        (Input.GetKey(positive) ? 1 : 0) - (Input.GetKey(negative) ? 1 : 0);

    void FixedUpdate()
    {
        Vector3 velocity = (transform.right * move.x + transform.forward * move.y)
            * speed * (sprint ? sprintMultiplier : 1f);
        velocity.y = body.linearVelocity.y;
        if (Time.time <= jumpUntil && Time.time <= groundedUntil)
        {
            velocity.y = Mathf.Sqrt(-2f * Physics.gravity.y * jumpHeight);
            jumpUntil = groundedUntil = -1;
        }
        else if (velocity.y < 0)
            velocity.y += Physics.gravity.y * (fallMultiplier - 1) * Time.fixedDeltaTime;
        body.linearVelocity = velocity;
    }

    void OnCollisionEnter(Collision hit) => CheckGround(hit);
    void OnCollisionStay(Collision hit) => CheckGround(hit);

    void CheckGround(Collision hit)
    {
        if (body.linearVelocity.y > .1f || hit.gameObject.TryGetComponent<BouncyBall>(out _)) return;
        for (int i = 0; i < hit.contactCount; i++)
            if (hit.GetContact(i).normal.y > .65f)
            {
                groundedUntil = Time.time + Grace;
                return;
            }
    }
}
