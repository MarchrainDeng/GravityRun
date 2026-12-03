using UnityEngine;

public class DoorVisualFeedback : MonoBehaviour
{
    [Header("Visual Reference")]
    [SerializeField] private Transform doorVisual;

    [Header("Locked Feedback")]
    [SerializeField, Min(0.01f)]
    private float shakeDuration = 0.25f;

    [SerializeField, Min(0f)]
    private float shakeAmplitude = 0.08f;

    [SerializeField, Range(1, 10)]
    private int shakeCycles = 5;

    [Header("Unlocked Feedback")]
    [SerializeField, Min(0.01f)]
    private float pulseDuration = 0.3f;

    [SerializeField, Min(1f)]
    private float enlargedScale = 1.2f;

    private enum FeedbackState
    {
        Idle,
        LockedShake,
        UnlockedPulse
    }

    private FeedbackState state;

    private Vector3 originalPosition;
    private Vector3 originalScale;

    private float timer;
    private bool initialized;

    private void Awake()
    {
        if (doorVisual == null ||
            doorVisual == transform ||
            !doorVisual.IsChildOf(transform))
        {
            Debug.LogError(
                "DoorVisualFeedback: Assign a child visual transform.",
                this
            );

            enabled = false;
            return;
        }

        originalPosition = doorVisual.localPosition;
        originalScale = doorVisual.localScale;

        initialized = true;
    }

    public void PlayLockedFeedback()
    {
        if (!isActiveAndEnabled || !initialized)
        {
            return;
        }

        if (state != FeedbackState.Idle)
        {
            return;
        }

        RestoreVisual();

        timer = 0f;
        state = FeedbackState.LockedShake;
    }

    public void PlayUnlockedFeedback()
    {
        if (!isActiveAndEnabled || !initialized)
        {
            return;
        }

        // Successful entry takes priority over locked feedback.
        if (state == FeedbackState.UnlockedPulse)
        {
            return;
        }

        RestoreVisual();

        timer = 0f;
        state = FeedbackState.UnlockedPulse;
    }

    private void LateUpdate()
    {
        if (!initialized ||
            doorVisual == null ||
            state == FeedbackState.Idle)
        {
            return;
        }

        timer += Time.deltaTime;

        if (state == FeedbackState.LockedShake)
        {
            UpdateLockedShake();
        }
        else if (state == FeedbackState.UnlockedPulse)
        {
            UpdateUnlockedPulse();
        }
    }

    private void UpdateLockedShake()
    {
        float progress = Mathf.Clamp01(
            timer / Mathf.Max(0.01f, shakeDuration)
        );

        if (progress >= 1f)
        {
            FinishFeedback();
            return;
        }

        // Complete a fixed number of left-right cycles.
        float wave = Mathf.Sin(
            progress * Mathf.PI * 2f * shakeCycles
        );

        // Keep the first vibrations strong, then settle.
        float decay = 1f - progress * progress;

        float horizontalOffset =
            wave * shakeAmplitude * decay;

        doorVisual.localPosition =
            originalPosition +
            Vector3.right * horizontalOffset;
    }

    private void UpdateUnlockedPulse()
    {
        float progress = Mathf.Clamp01(
            timer / Mathf.Max(0.01f, pulseDuration)
        );

        if (progress >= 1f)
        {
            FinishFeedback();
            return;
        }

        // Grow and recover with smooth endpoints.
        float wave = Mathf.Sin(progress * Mathf.PI);
        float weight = wave * wave;

        float multiplier = Mathf.Lerp(
            1f,
            enlargedScale,
            weight
        );

        doorVisual.localScale = new Vector3(
            originalScale.x * multiplier,
            originalScale.y * multiplier,
            originalScale.z
        );
    }

    private void FinishFeedback()
    {
        RestoreVisual();

        state = FeedbackState.Idle;
        timer = 0f;
    }

    private void RestoreVisual()
    {
        if (!initialized || doorVisual == null)
        {
            return;
        }

        doorVisual.localPosition = originalPosition;
        doorVisual.localScale = originalScale;
    }

    private void OnDisable()
    {
        FinishFeedback();
    }
}