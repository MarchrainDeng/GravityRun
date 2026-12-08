using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class TitleLogoJelly : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TitleCatUIJump catJump;

    [Header("Loop Settings")]
    [SerializeField, Min(0.1f)]
    private float cycleDuration = 1f;

    [Header("Rotation")]
    [SerializeField, Range(0f, 15f)]
    private float rotationAmplitude = 3f;

    [Header("Squash and Stretch")]
    [SerializeField, Range(0f, 0.2f)]
    private float squashAmplitude = 0.04f;

    private RectTransform logoTransform;

    private Vector3 originalScale;
    private Quaternion originalRotation;

    private float cycleProgress;
    private bool initialized;

    private void Awake()
    {
        logoTransform = GetComponent<RectTransform>();

        originalScale = logoTransform.localScale;
        originalRotation = logoTransform.localRotation;

        initialized = true;

        if (catJump == null)
        {
            Debug.LogWarning(
                "TitleLogoJelly: Assign the title cat's jump component.",
                this
            );
        }
    }

    private void LateUpdate()
    {
        if (!initialized ||
            catJump == null ||
            !catJump.IsAirborne ||
            SceneRestartController.IsTransitioning)
        {
            return;
        }

        // Advance the loop only while the cat is airborne.
        float deltaTime = Mathf.Min(
            Time.unscaledDeltaTime,
            0.05f
        );

        cycleProgress = Mathf.Repeat(
            cycleProgress +
            deltaTime / Mathf.Max(0.1f, cycleDuration),
            1f
        );

        float phase = cycleProgress * Mathf.PI * 2f;

        float rotation =
            Mathf.Sin(phase) * rotationAmplitude;

        // Deform twice per rotation cycle for a jelly-like rhythm.
        float heightScale =
            1f + Mathf.Sin(phase * 2f) * squashAmplitude;

        float widthScale = 1f / heightScale;

        logoTransform.localRotation =
            originalRotation *
            Quaternion.Euler(0f, 0f, rotation);

        logoTransform.localScale = new Vector3(
            originalScale.x * widthScale,
            originalScale.y * heightScale,
            originalScale.z
        );
    }

    private void OnDisable()
    {
        cycleProgress = 0f;

        if (!initialized || logoTransform == null)
        {
            return;
        }

        logoTransform.localRotation = originalRotation;
        logoTransform.localScale = originalScale;
    }
}