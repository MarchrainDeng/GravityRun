using UnityEngine;

public class TitleClockHands : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TitleCatUIJump catJump;
    [SerializeField] private RectTransform secondHandPivot;
    [SerializeField] private RectTransform minuteHandPivot;

    [Header("Rotation Speed")]
    [SerializeField, Min(0f)]
    private float secondHandSpeed = 120f;

    [SerializeField, Min(0f)]
    private float minuteHandSpeed = 25f;

    [Header("Direction")]
    [SerializeField] private bool clockwise = true;

    private Quaternion secondHandInitialRotation;
    private Quaternion minuteHandInitialRotation;

    private float secondHandAngle;
    private float minuteHandAngle;

    private bool initialized;

    private void Awake()
    {
        if (catJump == null ||
            secondHandPivot == null ||
            minuteHandPivot == null)
        {
            Debug.LogError(
                "TitleClockHands: Assign Cat Jump and both hand pivots.",
                this
            );

            enabled = false;
            return;
        }

        secondHandInitialRotation =
            secondHandPivot.localRotation;

        minuteHandInitialRotation =
            minuteHandPivot.localRotation;

        initialized = true;
    }

    private void LateUpdate()
    {
        if (!initialized ||
            !catJump.IsAirborne ||
            SceneRestartController.IsTransitioning)
        {
            return;
        }

        // Match the UI cat's animation time step.
        float deltaTime = Mathf.Min(
            Time.unscaledDeltaTime,
            0.05f
        );

        float direction = clockwise ? -1f : 1f;

        secondHandAngle = Mathf.Repeat(
            secondHandAngle +
            secondHandSpeed * direction * deltaTime,
            360f
        );

        minuteHandAngle = Mathf.Repeat(
            minuteHandAngle +
            minuteHandSpeed * direction * deltaTime,
            360f
        );

        secondHandPivot.localRotation =
            secondHandInitialRotation *
            Quaternion.Euler(0f, 0f, secondHandAngle);

        minuteHandPivot.localRotation =
            minuteHandInitialRotation *
            Quaternion.Euler(0f, 0f, minuteHandAngle);
    }
}