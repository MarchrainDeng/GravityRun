using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerMovement))]
public class GoalArrivalSequence : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private JellyVisual jellyVisual;

    [Header("Goal Expression")]
    [SerializeField] private Sprite goalSprite;

    [Header("Timing")]
    [SerializeField, Min(0f)]
    private float inputLockDelay = 0.15f;

    [SerializeField, Min(0f)]
    private float hopDelay = 0.15f;

    [Header("Celebration Hop")]
    [SerializeField, Min(0.1f)]
    private float hopSpeed = 3f;

    [SerializeField, Min(0.5f)]
    private float maxHopDuration = 2f;

    [Header("Events")]
    [SerializeField]
    private UnityEvent onSequenceCompleted = new UnityEvent();

    private Rigidbody2D rb;
    private PlayerMovement playerMovement;

    private RigidbodyConstraints2D originalConstraints;

    private bool hasStarted;
    private bool controlsLocked;

    [Header("Completion Delay")]
    [SerializeField, Min(0f)]
    private float completionDelay = 0.3f;

    public static bool IsInputBlocked { get; private set; }

    [Header("Timer")]
    [SerializeField] private AirborneTimer airborneTimer;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]


    private static void ResetStaticState()
    {
        IsInputBlocked = false;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerMovement = GetComponent<PlayerMovement>();

        if (jellyVisual == null)
        {
            jellyVisual = GetComponentInChildren<JellyVisual>(true);
        }

        if (airborneTimer == null)
        {
            airborneTimer = FindFirstObjectByType<AirborneTimer>();
        }
    }

    public void BeginArrival()
    {
        if (!isActiveAndEnabled ||
            hasStarted ||
            SceneRestartController.IsTransitioning)
        {
            return;
        }

        if (jellyVisual == null || goalSprite == null)
        {
            Debug.LogError(
                "GoalArrivalSequence: Assign Jelly Visual and Goal Sprite.",
                this
            );

            return;
        }

        hasStarted = true;

        GameSfx.Play(SfxId.StageClear);

        // Save completion as soon as the goal is accepted.
        LevelProgress.MarkCompleted(
            SceneManager.GetActiveScene().name
        );

        // Stop timing immediately, before any celebration delay.
        if (airborneTimer == null)
        {
            airborneTimer = FindFirstObjectByType<AirborneTimer>();
        }

        if (airborneTimer != null)
        {
            airborneTimer.StopTimer();
        }
        else
        {
            Debug.LogWarning(
                "GoalArrivalSequence: No AirborneTimer was found.",
                this
            );
        }

        StartCoroutine(ArrivalRoutine());
    }

    private IEnumerator ArrivalRoutine()
    {
        // Allow normal control during the initial delay.
        float timer = 0f;

        while (timer < inputLockDelay)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        originalConstraints = rb.constraints;

        controlsLocked = true;
        IsInputBlocked = true;

        playerMovement.SetInputLocked(true);

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeAll;

        jellyVisual.SetGoalExpression(goalSprite);

        timer = 0f;

        while (timer < hopDelay)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        // Keep horizontal position fixed while allowing a vertical hop.
        rb.constraints =
            (originalConstraints |
             RigidbodyConstraints2D.FreezePositionX |
             RigidbodyConstraints2D.FreezeRotation)
            & ~RigidbodyConstraints2D.FreezePositionY;

        rb.linearVelocity = new Vector2(0f, hopSpeed);

        timer = 0f;
        bool hasLeftGround = false;

        while (timer < maxHopDuration)
        {
            yield return new WaitForFixedUpdate();

            timer += Time.fixedDeltaTime;

            if (!playerMovement.IsGrounded)
            {
                hasLeftGround = true;
            }

            if (hasLeftGround &&
                playerMovement.IsGrounded &&
                rb.linearVelocity.y <= 0.01f)
            {
                break;
            }
        }

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeAll;

        // Allow the landing jelly effect to settle before transitioning.
        float completionTimer = 0f;

        while (completionTimer < completionDelay)
        {
            completionTimer += Time.deltaTime;
            yield return null;
        }

        HandleSequenceCompleted();
    }

    private void HandleSequenceCompleted()
    {
        Debug.Log("Goal arrival sequence completed.", this);

        onSequenceCompleted.Invoke();

        LevelManager levelManager =
            FindFirstObjectByType<LevelManager>();

        if (levelManager == null)
        {
            Debug.LogError(
                "GoalArrivalSequence: No active LevelManager was found.",
                this
            );

            return;
        }

        levelManager.LoadNextLevel();
    }

    private void OnDisable()
    {
        StopAllCoroutines();

        if (controlsLocked)
        {
            if (rb != null)
            {
                rb.constraints = originalConstraints;
            }

            if (playerMovement != null)
            {
                playerMovement.SetInputLocked(false);
            }

            controlsLocked = false;
            IsInputBlocked = false;
        }

        if (jellyVisual != null)
        {
            jellyVisual.SetGoalExpression(null);
        }

        hasStarted = false;
    }
}