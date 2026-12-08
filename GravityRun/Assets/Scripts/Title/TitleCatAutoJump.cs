using UnityEngine;

[DefaultExecutionOrder(0)]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerMovement))]
public class TitleCatAutoJump : MonoBehaviour
{
    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;

    [SerializeField]
    private Vector2 groundCheckSize = new Vector2(0.5f, 0.08f);

    [SerializeField] private LayerMask groundLayer;

    [Header("Jump Interval")]
    [SerializeField, Min(0f)]
    private float minWaitTime = 1f;

    [SerializeField, Min(0f)]
    private float maxWaitTime = 2f;

    [Header("Jump")]
    [SerializeField, Min(0.1f)]
    private float jumpSpeed = 7f;

    private Rigidbody2D rb;
    private PlayerMovement playerMovement;

    private float waitTimer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerMovement = GetComponent<PlayerMovement>();

        // Disable input and normal movement logic.
        playerMovement.enabled = false;

        // Keep the display character at a fixed horizontal position.
        rb.constraints =
            RigidbodyConstraints2D.FreezePositionX |
            RigidbodyConstraints2D.FreezeRotation;
    }

    private void Start()
    {
        ResetWaitTimer();

        playerMovement.SetVisualGroundedState(
            CheckGround()
        );
    }

    private void FixedUpdate()
    {
        bool grounded = CheckGround();

        // Supply ground state to the existing jelly visual.
        playerMovement.SetVisualGroundedState(grounded);

        if (!grounded)
        {
            return;
        }

        waitTimer -= Time.fixedDeltaTime;

        if (waitTimer > 0f)
        {
            return;
        }

        rb.linearVelocity = new Vector2(0f, jumpSpeed);

        // Switch appearance and trigger the existing jump deformation.
        playerMovement.SetVisualGroundedState(false);

        ResetWaitTimer();
    }

    private bool CheckGround()
    {
        if (groundCheck == null)
        {
            return false;
        }

        bool touchesGround = Physics2D.OverlapBox(
            groundCheck.position,
            groundCheckSize,
            0f,
            groundLayer
        ) != null;

        return touchesGround &&
               rb.linearVelocity.y <= 0.01f;
    }

    private void ResetWaitTimer()
    {
        float minimum = Mathf.Max(0f, minWaitTime);
        float maximum = Mathf.Max(minimum, maxWaitTime);

        waitTimer = Random.Range(minimum, maximum);
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
        {
            return;
        }

        Gizmos.color = Color.green;

        Gizmos.DrawWireCube(
            groundCheck.position,
            groundCheckSize
        );
    }
}