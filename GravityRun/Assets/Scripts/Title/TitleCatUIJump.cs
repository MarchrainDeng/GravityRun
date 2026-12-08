using UnityEngine;
using UnityEngine.UI;

public class TitleCatUIJump : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image catImage;

    [Header("Sprites")]
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite airborneSprite;

    [Header("Idle Interval")]
    [SerializeField, Min(0f)]
    private float minWaitTime = 1f;

    [SerializeField, Min(0f)]
    private float maxWaitTime = 2f;

    [Header("Preparation")]
    [SerializeField, Min(0.01f)]
    private float preparationDuration = 0.1f;

    [SerializeField, Range(0.5f, 1f)]
    private float preparationHeight = 0.82f;

    [Header("Jump")]
    [SerializeField, Min(0f)]
    private float jumpHeight = 100f;

    [SerializeField, Min(0.01f)]
    private float jumpDuration = 0.55f;

    [SerializeField, Range(1f, 1.5f)]
    private float airborneStretch = 1.1f;

    [Header("Landing")]
    [SerializeField, Min(0.01f)]
    private float landingDuration = 0.3f;

    [SerializeField, Range(0.5f, 1f)]
    private float landingHeight = 0.78f;

    [SerializeField, Range(0f, 0.2f)]
    private float landingBounce = 0.06f;

    public bool IsAirborne =>
    initialized &&
    isActiveAndEnabled &&
    phase == AnimationPhase.Jumping;

    private enum AnimationPhase
    {
        Idle,
        Preparing,
        Jumping,
        Landing
    }

    private RectTransform imageTransform;

    private Vector2 originalPosition;
    private Vector3 originalScale;

    private AnimationPhase phase;

    private float phaseTimer;
    private float waitTimer;
    private bool initialized;

    private void Awake()
    {
        if (catImage == null)
        {
            Debug.LogError(
                "TitleCatUIJump: Assign Cat Image.",
                this
            );

            enabled = false;
            return;
        }

        imageTransform = catImage.rectTransform;

        originalPosition = imageTransform.anchoredPosition;
        originalScale = imageTransform.localScale;

        if (normalSprite == null)
        {
            normalSprite = catImage.sprite;
        }

        initialized = true;
    }

    private void OnEnable()
    {
        if (!initialized)
        {
            return;
        }

        ResetAnimation();
    }

    private void Update()
    {
        if (!initialized || imageTransform == null)
        {
            return;
        }

        // Pause the decoration while the scene transition is playing.
        if (SceneRestartController.IsTransitioning)
        {
            return;
        }

        float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        if (phase == AnimationPhase.Idle)
        {
            waitTimer -= deltaTime;

            if (waitTimer <= 0f)
            {
                phaseTimer = 0f;
                phase = AnimationPhase.Preparing;
            }

            return;
        }

        phaseTimer += deltaTime;

        switch (phase)
        {
            case AnimationPhase.Preparing:
                UpdatePreparation();
                break;

            case AnimationPhase.Jumping:
                UpdateJump();
                break;

            case AnimationPhase.Landing:
                UpdateLanding();
                break;
        }
    }

    private void UpdatePreparation()
    {
        float t = Mathf.Clamp01(
            phaseTimer / Mathf.Max(0.01f, preparationDuration)
        );

        float heightScale = Mathf.Lerp(
            1f,
            preparationHeight,
            Mathf.SmoothStep(0f, 1f, t)
        );

        ApplyPose(0f, heightScale);

        if (t >= 1f)
        {
            phaseTimer = 0f;
            phase = AnimationPhase.Jumping;

            SetSprite(airborneSprite != null
                ? airborneSprite
                : normalSprite);
        }
    }

    private void UpdateJump()
    {
        float t = Mathf.Clamp01(
            phaseTimer / Mathf.Max(0.01f, jumpDuration)
        );

        // A parabolic path starts and ends at ground level.
        float verticalOffset =
            4f * jumpHeight * t * (1f - t);

        float heightScale;

        if (t < 0.2f)
        {
            float progress = Mathf.SmoothStep(
                0f,
                1f,
                t / 0.2f
            );

            heightScale = Mathf.Lerp(
                preparationHeight,
                airborneStretch,
                progress
            );
        }
        else
        {
            float progress = Mathf.SmoothStep(
                0f,
                1f,
                (t - 0.2f) / 0.8f
            );

            heightScale = Mathf.Lerp(
                airborneStretch,
                1f,
                progress
            );
        }

        ApplyPose(verticalOffset, heightScale);

        if (t >= 1f)
        {
            ApplyPose(0f, 1f);
            SetSprite(normalSprite);

            phaseTimer = 0f;
            phase = AnimationPhase.Landing;
        }
    }

    private void UpdateLanding()
    {
        float t = Mathf.Clamp01(
            phaseTimer / Mathf.Max(0.01f, landingDuration)
        );

        float heightScale;

        if (t < 0.25f)
        {
            heightScale = Mathf.Lerp(
                1f,
                landingHeight,
                Mathf.SmoothStep(0f, 1f, t / 0.25f)
            );
        }
        else if (t < 0.65f)
        {
            heightScale = Mathf.Lerp(
                landingHeight,
                1f + landingBounce,
                Mathf.SmoothStep(
                    0f,
                    1f,
                    (t - 0.25f) / 0.4f
                )
            );
        }
        else
        {
            heightScale = Mathf.Lerp(
                1f + landingBounce,
                1f,
                Mathf.SmoothStep(
                    0f,
                    1f,
                    (t - 0.65f) / 0.35f
                )
            );
        }

        ApplyPose(0f, heightScale);

        if (t >= 1f)
        {
            ApplyPose(0f, 1f);

            phaseTimer = 0f;
            phase = AnimationPhase.Idle;

            ResetWaitTimer();
        }
    }

    private void ApplyPose(float verticalOffset, float heightScale)
    {
        heightScale = Mathf.Max(0.1f, heightScale);

        imageTransform.anchoredPosition =
            originalPosition + Vector2.up * verticalOffset;

        // Preserve approximate area during squash and stretch.
        imageTransform.localScale = new Vector3(
            originalScale.x / heightScale,
            originalScale.y * heightScale,
            originalScale.z
        );
    }

    private void SetSprite(Sprite sprite)
    {
        catImage.sprite = sprite;
    }

    private void ResetWaitTimer()
    {
        float minimum = Mathf.Max(0f, minWaitTime);
        float maximum = Mathf.Max(minimum, maxWaitTime);

        waitTimer = Random.Range(minimum, maximum);
    }

    private void ResetAnimation()
    {
        phase = AnimationPhase.Idle;
        phaseTimer = 0f;

        ApplyPose(0f, 1f);
        SetSprite(normalSprite);

        ResetWaitTimer();
    }

    private void OnDisable()
    {
        if (!initialized || imageTransform == null)
        {
            return;
        }

        ApplyPose(0f, 1f);
        SetSprite(normalSprite);
    }
}