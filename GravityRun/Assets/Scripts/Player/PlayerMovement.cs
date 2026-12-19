using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 6f;

    [SerializeField, Min(0f)]
    private float airMoveMultiplier = 1f;

    [Header("Jump")]
    [SerializeField, Min(0f)]
    private float jumpSpeed = 10f;

    [SerializeField, Range(0f, 1f)]
    private float jumpCutMultiplier = 0.45f;

    [Header("Jump Buffer")]
    [SerializeField, Min(0f)]
    private float jumpBufferTime = 0.1f;

    [Header("Coyote Time")]
    [SerializeField, Min(0f)]
    private float coyoteTime = 0.15f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;

    [SerializeField]
    private Vector2 groundCheckSize = new Vector2(0.5f, 0.08f);

    [SerializeField] private LayerMask groundLayer;

    [Header("Head Clearance")]
    [SerializeField] private Transform headCheck;
    [SerializeField] private Collider2D bodyCollider;

    [SerializeField, Min(0.01f)]
    private float headCheckWidth = 0.5f;

    [SerializeField, Min(0.001f)]
    private float headClearance = 0.1f;

    [SerializeField] private LayerMask ceilingLayer;

    [Header("Visual Feedback")]
    [SerializeField] private JellyVisual jellyVisual;

    [Header("Slow Fall")]
    [SerializeField, Min(0.1f)]
    private float slowFallSpeed = 2f;

    [SerializeField, Range(0f, 1f)]
    private float slowFallGravityMultiplier = 0.2f;

    private readonly List<Collider2D> ceilingResults =
        new List<Collider2D>(8);

    private Rigidbody2D rb;

    private float moveInput;
    private float coyoteTimer;
    private float jumpBufferTimer;
    private float originalGravityScale;

    private bool jumpRequested;
    private bool jumpReleased;
    private bool jumpHeld;
    private bool canCutJump;
    private bool inputLocked;

    public bool IsGrounded { get; private set; }
    public bool IsSlowFalling { get; private set; }
    public float HorizontalInput => moveInput;
    public bool IsInputLocked => inputLocked;

    private bool hasCheckedGround;

    [SerializeField, Range(0f, 1f)]
    private float slowFallMoveMultiplier = 0.25f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        originalGravityScale = rb.gravityScale;

        if (bodyCollider == null)
        {
            bodyCollider = GetComponent<Collider2D>();
        }

        if (jellyVisual == null)
        {
            jellyVisual = GetComponentInChildren<JellyVisual>(true);
        }

        if (headCheck == null && bodyCollider == null)
        {
            Debug.LogWarning(
                "Assign Head Check or Body Collider to enable head clearance checks.",
                this
            );
        }
    }

    public void SetInputLocked(bool locked)
    {
        GameSfx.StopLoop(SfxId.SlowFall);

        IsSlowFalling = false;

        inputLocked = locked;

        moveInput = 0f;
        jumpRequested = false;
        jumpReleased = false;
        jumpHeld = false;
        canCutJump = false;

        coyoteTimer = 0f;
        jumpBufferTimer = 0f;

        if (rb != null)
        {
            rb.gravityScale = originalGravityScale;
        }
    }

    private void Update()
    {
        if (inputLocked)
        {
            return;
        }

        ReadMoveInput();
        ReadJumpInput();
    }

    private void FixedUpdate()
    {
        // Keep updating ground state while input is locked.
        bool wasGrounded = IsGrounded;

        CheckGround();

        if (hasCheckedGround && !wasGrounded && IsGrounded && !IsInputLocked)
        {
            GameSfx.Play(SfxId.Land);
        }

        hasCheckedGround = true;

        if (inputLocked)
        {
            return;
        }

        UpdateCoyoteTime();

        HandleJump();

        bool wasSlowFalling = IsSlowFalling;

        HandleSlowFall();

        if (!wasSlowFalling && IsSlowFalling)
        {
            GameSfx.StartLoop(SfxId.SlowFall);
        }
        else if (wasSlowFalling && !IsSlowFalling)
        {
            GameSfx.StopLoop(SfxId.SlowFall);
        }

        HandleMove();

        jumpBufferTimer = Mathf.Max(
            0f,
            jumpBufferTimer - Time.fixedDeltaTime
        );

        jumpRequested = false;
        jumpReleased = false;
    }

    private void ReadMoveInput()
    {
        moveInput = ReadKeyboardInput();
    }

    private float ReadKeyboardInput()
    {
        if (Keyboard.current == null)
        {
            return 0f;
        }

        float input = 0f;

        if (Keyboard.current.dKey.isPressed)
        {
            input += 1f;
        }

        if (Keyboard.current.aKey.isPressed)
        {
            input -= 1f;
        }

        return input;
    }

    private void ReadJumpInput()
    {
        if (Keyboard.current == null)
        {
            jumpHeld = false;
            return;
        }

        var spaceKey = Keyboard.current.spaceKey;

        if (spaceKey.wasPressedThisFrame)
        {
            jumpRequested = true;
            jumpBufferTimer = jumpBufferTime;
        }

        if (spaceKey.wasReleasedThisFrame)
        {
            jumpReleased = true;
        }

        jumpHeld = spaceKey.isPressed;
    }

    private void CheckGround()
    {
        if (groundCheck == null)
        {
            IsGrounded = false;
            return;
        }

        bool touchesGround = Physics2D.OverlapBox(
            groundCheck.position,
            groundCheckSize,
            0f,
            groundLayer
        ) != null;

        IsGrounded =
            touchesGround &&
            rb.linearVelocity.y <= 0.01f;
    }

    private void UpdateCoyoteTime()
    {
        if (IsGrounded)
        {
            coyoteTimer = coyoteTime;
            canCutJump = false;
        }
        else
        {
            coyoteTimer = Mathf.Max(
                0f,
                coyoteTimer - Time.fixedDeltaTime
            );
        }
    }

    private void HandleMove()
    {
        float speedMultiplier = IsGrounded
            ? 1f
            : airMoveMultiplier;

        // Reduce horizontal movement during slow fall.
        if (IsSlowFalling)
        {
            speedMultiplier *= slowFallMoveMultiplier;
        }

        rb.linearVelocity = new Vector2(
            moveInput * moveSpeed * speedMultiplier,
            rb.linearVelocity.y
        );
    }

    private void HandleJump()
    {
        bool hasJumpRequest =
            jumpRequested || jumpBufferTimer > 0f;

        bool canJump =
            IsGrounded || coyoteTimer > 0f;

        if (hasJumpRequest && canJump)
        {
            GameSfx.Play(SfxId.Jump);

            // Reject the jump before changing velocity or grounded state.
            if (IsHeadBlocked())
            {
                jumpRequested = false;
                jumpBufferTimer = 0f;
                canCutJump = false;

                if (jellyVisual != null)
                {
                    jellyVisual.PlayBlockedJumpSquash();
                }

                return;
            }

            if (jellyVisual != null)
            {
                jellyVisual.CancelBlockedJumpSquash();
            }

            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                jumpSpeed
            );

            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
            jumpRequested = false;

            IsGrounded = false;
            canCutJump = true;
        }

        // Cut upward velocity once when the jump button is released.
        if (canCutJump &&
            (jumpReleased || !jumpHeld) &&
            rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                rb.linearVelocity.y * jumpCutMultiplier
            );

            canCutJump = false;
        }

        if (rb.linearVelocity.y <= 0f)
        {
            canCutJump = false;
        }
    }

    private void HandleSlowFall()
    {
        IsSlowFalling =
            !IsGrounded &&
            rb.linearVelocity.y < 0f &&
            jumpHeld;

        if (!IsSlowFalling)
        {
            rb.gravityScale = originalGravityScale;
            return;
        }

        rb.gravityScale =
            originalGravityScale * slowFallGravityMultiplier;

        float verticalSpeed = Mathf.Max(
            rb.linearVelocity.y,
            -slowFallSpeed
        );

        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            verticalSpeed
        );
    }

    private bool TryGetHeadBox(
        out Vector2 center,
        out Vector2 size)
    {
        Vector2 origin;

        if (headCheck != null)
        {
            origin = headCheck.position;
        }
        else if (bodyCollider != null)
        {
            Bounds bounds = bodyCollider.bounds;

            origin = new Vector2(
                bounds.center.x,
                bounds.max.y
            );
        }
        else
        {
            center = Vector2.zero;
            size = Vector2.zero;
            return false;
        }

        // Slightly overlap the head surface to detect touching ceilings.
        const float skin = 0.005f;

        float clearance = Mathf.Max(0.001f, headClearance);

        size = new Vector2(
            Mathf.Max(0.01f, headCheckWidth),
            clearance + skin
        );

        center =
            origin +
            Vector2.up * ((clearance - skin) * 0.5f);

        return true;
    }

    private bool IsHeadBlocked()
    {
        if (!TryGetHeadBox(out Vector2 center, out Vector2 size))
        {
            return false;
        }

        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(ceilingLayer);
        filter.useTriggers = false;

        int count = Physics2D.OverlapBox(
            center,
            size,
            0f,
            filter,
            ceilingResults
        );

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = ceilingResults[i];

            // Ignore colliders belonging to this player.
            if (hit.attachedRigidbody == rb ||
                hit.transform.IsChildOf(transform))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    public void SetVisualGroundedState(bool grounded)
    {
        IsGrounded = grounded;
    }

    private void OnDisable()
    {
        GameSfx.StopLoop(SfxId.SlowFall);

        IsSlowFalling = false;

        hasCheckedGround = false;

        moveInput = 0f;
        jumpRequested = false;
        jumpReleased = false;
        jumpHeld = false;
        canCutJump = false;

        coyoteTimer = 0f;
        jumpBufferTimer = 0f;

        IsGrounded = false;

        if (rb != null)
        {
            rb.gravityScale = originalGravityScale;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;

            Gizmos.DrawWireCube(
                groundCheck.position,
                groundCheckSize
            );
        }

        if (TryGetHeadBox(out Vector2 center, out Vector2 size))
        {
            Gizmos.color = new Color(1f, 0.6f, 0f);

            Gizmos.DrawWireCube(center, size);
        }
    }
}