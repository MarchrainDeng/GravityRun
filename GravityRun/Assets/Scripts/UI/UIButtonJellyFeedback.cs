using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class UIButtonJellyFeedback : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler
{
    [Header("Visual Reference")]
    [SerializeField] private Image visualImage;

    [Header("Sprites")]
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite hoverSprite;

    [Header("Hover Jelly")]
    [SerializeField, Min(1f)]
    private float springStrength = 140f;

    [SerializeField, Min(0f)]
    private float damping = 9f;

    [SerializeField, Min(0f)]
    private float hoverRotationImpulse = 120f;

    [SerializeField, Range(0f, 30f)]
    private float maxRotation = 8f;

    [SerializeField, Min(0f)]
    private float hoverSquashImpulse = 2f;

    [SerializeField, Range(0f, 0.4f)]
    private float maxSquash = 0.15f;

    [Header("Click Scale")]
    [SerializeField, Min(0.01f)]
    private float clickDuration = 0.2f;

    [SerializeField, Min(1f)]
    private float clickScale = 1.15f;

    private Button button;
    private RectTransform visualTransform;

    private Vector3 originalScale;
    private Quaternion originalRotation;

    private float rotationOffset;
    private float rotationVelocity;

    private float squashOffset;
    private float squashVelocity;

    private float clickTimer;
    private bool clickPlaying;

    private bool isHovered;
    private bool initialized;

    private void Awake()
    {
        button = GetComponent<Button>();

        if (visualImage == null ||
            visualImage.transform == transform ||
            !visualImage.transform.IsChildOf(transform))
        {
            Debug.LogError(
                "UIButtonJellyFeedback: Assign a child visual Image.",
                this
            );

            enabled = false;
            return;
        }

        visualTransform = visualImage.rectTransform;

        originalScale = visualTransform.localScale;
        originalRotation = visualTransform.localRotation;

        if (normalSprite == null)
        {
            normalSprite = visualImage.sprite;
        }

        initialized = true;

        RefreshSprite();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!CanInteract() || isHovered)
        {
            return;
        }

        isHovered = true;

        GameSfx.Play(SfxId.UIHover);

        RefreshSprite();

        // Apply an impulse once when the pointer enters.
        rotationVelocity += hoverRotationImpulse;
        squashVelocity -= hoverSquashImpulse;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!initialized)
        {
            return;
        }

        isHovered = false;

        RefreshSprite();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!CanInteract() ||
            eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        // Avoid restarting the pulse midway through its animation.
        if (clickPlaying)
        {
            return;
        }

        clickTimer = 0f;
        clickPlaying = true;

        GameSfx.Play(SfxId.UIClick);
    }

    private bool CanInteract()
    {
        return initialized &&
               isActiveAndEnabled &&
               button.IsActive() &&
               button.IsInteractable();
    }

    private void LateUpdate()
    {
        if (!initialized)
        {
            return;
        }

        if (!button.IsInteractable() && isHovered)
        {
            isHovered = false;
            RefreshSprite();
        }

        float deltaTime = Mathf.Min(
            Time.unscaledDeltaTime,
            0.05f
        );

        if (deltaTime > 0f)
        {
            int steps = Mathf.CeilToInt(
                deltaTime / 0.005f
            );

            float stepTime = deltaTime / steps;

            for (int i = 0; i < steps; i++)
            {
                UpdateSpring(
                    ref rotationOffset,
                    ref rotationVelocity,
                    maxRotation,
                    stepTime
                );

                UpdateSpring(
                    ref squashOffset,
                    ref squashVelocity,
                    maxSquash,
                    stepTime
                );
            }
        }

        float pulseScale = 1f;

        if (clickPlaying)
        {
            clickTimer += deltaTime;

            float progress = Mathf.Clamp01(
                clickTimer / Mathf.Max(0.01f, clickDuration)
            );

            float wave = Mathf.Sin(
                progress * Mathf.PI
            );

            pulseScale = Mathf.Lerp(
                1f,
                clickScale,
                wave * wave
            );

            if (progress >= 1f)
            {
                clickPlaying = false;
                pulseScale = 1f;
            }
        }

        // Compress one axis while expanding the other.
        visualTransform.localScale = new Vector3(
            originalScale.x * (1f - squashOffset) * pulseScale,
            originalScale.y * (1f + squashOffset) * pulseScale,
            originalScale.z
        );

        visualTransform.localRotation =
            originalRotation *
            Quaternion.Euler(0f, 0f, rotationOffset);
    }

    private void UpdateSpring(
        ref float displacement,
        ref float velocity,
        float limit,
        float deltaTime)
    {
        velocity +=
            -displacement * springStrength * deltaTime;

        velocity *= Mathf.Exp(
            -damping * deltaTime
        );

        displacement += velocity * deltaTime;

        if (Mathf.Abs(displacement) > limit)
        {
            displacement = Mathf.Clamp(
                displacement,
                -limit,
                limit
            );

            if (displacement * velocity > 0f)
            {
                velocity = 0f;
            }
        }

        if (Mathf.Abs(displacement) < 0.0001f &&
            Mathf.Abs(velocity) < 0.001f)
        {
            displacement = 0f;
            velocity = 0f;
        }
    }

    private void RefreshSprite()
    {
        if (visualImage == null)
        {
            return;
        }

        visualImage.sprite =
            isHovered && hoverSprite != null
                ? hoverSprite
                : normalSprite;
    }

    public void SetNormalSprite(Sprite sprite)
    {
        normalSprite = sprite;

        if (!initialized)
        {
            return;
        }

        if (!button.IsInteractable())
        {
            isHovered = false;
        }

        RefreshSprite();
    }

    private void OnDisable()
    {
        isHovered = false;
        clickPlaying = false;
        clickTimer = 0f;

        rotationOffset = 0f;
        rotationVelocity = 0f;

        squashOffset = 0f;
        squashVelocity = 0f;

        if (initialized && visualTransform != null)
        {
            visualTransform.localScale = originalScale;
            visualTransform.localRotation = originalRotation;

            RefreshSprite();
        }
    }
}