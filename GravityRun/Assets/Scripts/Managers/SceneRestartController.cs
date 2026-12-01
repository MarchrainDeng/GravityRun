using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-10000)]
public class SceneRestartController : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private AirborneTimer airborneTimer;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private Image irisImage;

    [Header("Transition Settings")]
    [SerializeField, Min(0.01f)]
    private float closeDuration = 0.3f;

    [SerializeField, Min(0.01f)]
    private float openDuration = 0.2f;

    [SerializeField, Range(0.0001f, 0.03f)]
    private float edgeSoftness = 0.003f;

    private static string pendingScenePath;
    private static bool transitionActive;

    private Material irisMaterial;
    private bool isRestarting;
    private bool isOpening;
    private bool isHandingOff;
    private bool timerWasEnabled;

    public bool IsRestarting => isRestarting;
    public static bool IsTransitioning => transitionActive;

    private static readonly int CenterId =
        Shader.PropertyToID("_Center");

    private static readonly int RadiusId =
        Shader.PropertyToID("_Radius");

    private static readonly int AspectId =
        Shader.PropertyToID("_Aspect");

    private static readonly int FeatherId =
        Shader.PropertyToID("_Feather");

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        pendingScenePath = null;
        transitionActive = false;
    }

    private void Awake()
    {
        if (irisImage == null || irisImage.material == null)
        {
            Debug.LogError(
                "Assign the iris image and its transition material.",
                this
            );

            enabled = false;
            return;
        }

        if (!irisImage.material.HasProperty(RadiusId))
        {
            Debug.LogError(
                "The iris image must use the UI/RestartIris shader.",
                this
            );

            enabled = false;
            return;
        }

        if (worldCamera == null)
        {
            worldCamera = Camera.main;
        }

        // Use a runtime copy to preserve the material asset.
        irisMaterial = new Material(irisImage.material);
        irisImage.material = irisMaterial;

        string currentPath = SceneManager.GetActiveScene().path;

        isOpening =
            !string.IsNullOrEmpty(pendingScenePath) &&
            pendingScenePath == currentPath;

        if (isOpening)
        {
            pendingScenePath = null;

            isRestarting = true;
            transitionActive = true;

            Time.timeScale = 0f;

            irisImage.gameObject.SetActive(true);
            irisImage.raycastTarget = true;

            SetIris(new Vector2(0.5f, 0.5f), ClosedRadius);
        }
        else
        {
            irisImage.gameObject.SetActive(false);
            irisImage.raycastTarget = false;
        }
    }

    private void Start()
    {
        if (isOpening)
        {
            StartCoroutine(OpenRoutine());
        }
    }

    private void Update()
    {
        if (isRestarting || Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            RestartCurrentScene();
        }
    }

    public void RestartCurrentScene()
    {
        if (isRestarting || irisMaterial == null)
        {
            return;
        }

        Scene currentScene = SceneManager.GetActiveScene();

        if (string.IsNullOrEmpty(currentScene.path) ||
            !Application.CanStreamedLevelBeLoaded(currentScene.path))
        {
            Debug.LogWarning(
                "Save the current scene and include it in the build scene list.",
                this
            );

            return;
        }

        isRestarting = true;
        transitionActive = true;

        StartCoroutine(RestartRoutine(currentScene.path));
    }

    private IEnumerator RestartRoutine(string scenePath)
    {
        float initialTime =
            airborneTimer != null ? airborneTimer.ElapsedTime : 0f;

        FreezeScene();

        Vector2 center = GetPlayerScreenCenter();
        float initialRadius = GetOpenRadius(center);

        irisImage.gameObject.SetActive(true);
        irisImage.raycastTarget = true;

        SetIris(center, initialRadius);

        float elapsed = 0f;

        while (elapsed < closeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(elapsed / closeDuration);
            float eased = Mathf.SmoothStep(0f, 1f, progress);

            float radius = Mathf.Lerp(
                initialRadius,
                ClosedRadius,
                eased
            );

            SetIris(center, radius);

            // Rewind the display without changing gameplay time.
            SetTimerDisplay(
                Mathf.Lerp(initialTime, 0f, eased)
            );

            yield return null;
        }

        SetIris(center, ClosedRadius);
        SetTimerDisplay(0f);

        // Render a fully covered frame before loading.
        yield return null;

        pendingScenePath = scenePath;
        isHandingOff = true;

        SceneManager.LoadSceneAsync(
            scenePath,
            LoadSceneMode.Single
        );
    }

    private IEnumerator OpenRoutine()
    {
        FreezeScene();
        SetTimerDisplay(0f);

        // Keep the scene covered during initialization.
        SetIris(new Vector2(0.5f, 0.5f), ClosedRadius);

        yield return null;
        yield return null;

        Vector2 center = GetPlayerScreenCenter();
        float finalRadius = GetOpenRadius(center);
        float duration = Mathf.Max(0.01f, openDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float progress = Mathf.Clamp01(elapsed / duration);
            float eased = Mathf.SmoothStep(0f, 1f, progress);

            float radius = Mathf.Lerp(
                ClosedRadius,
                finalRadius,
                eased
            );

            SetIris(center, radius);
            SetTimerDisplay(0f);

            // Render the current shape before advancing the animation.
            yield return null;

            // Prevent a loading spike from skipping the transition.
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        }

        SetIris(center, finalRadius);

        // Render the fully open state before removing the overlay.
        yield return null;

        irisImage.gameObject.SetActive(false);
        irisImage.raycastTarget = false;

        RestoreScene();

        isOpening = false;
        isRestarting = false;
        transitionActive = false;
    }

    private void FreezeScene()
    {
        Time.timeScale = 0f;

        if (playerMovement != null)
        {
            playerMovement.SetInputLocked(true);
        }

        if (airborneTimer != null)
        {
            timerWasEnabled = airborneTimer.enabled;
            airborneTimer.enabled = false;
        }
    }

    private void RestoreScene()
    {
        if (airborneTimer != null)
        {
            airborneTimer.enabled = timerWasEnabled;
        }

        if (playerMovement != null)
        {
            playerMovement.SetInputLocked(false);
        }

        Time.timeScale = 1f;
    }

    private Vector2 GetPlayerScreenCenter()
    {
        if (playerMovement == null || worldCamera == null)
        {
            return new Vector2(0.5f, 0.5f);
        }

        Vector3 screenPoint = worldCamera.WorldToScreenPoint(
            playerMovement.transform.position
        );

        if (screenPoint.z <= 0f)
        {
            return new Vector2(0.5f, 0.5f);
        }

        return new Vector2(
            Mathf.Clamp01(screenPoint.x / Screen.width),
            Mathf.Clamp01(screenPoint.y / Screen.height)
        );
    }

    private float GetOpenRadius(Vector2 center)
    {
        float aspect = GetAspect();

        float farthestX = Mathf.Max(center.x, 1f - center.x);
        float farthestY = Mathf.Max(center.y, 1f - center.y);

        return new Vector2(
            farthestX * aspect,
            farthestY
        ).magnitude + edgeSoftness * 2f;
    }

    private float GetAspect()
    {
        return (float)Screen.width / Mathf.Max(1, Screen.height);
    }

    private float ClosedRadius => -edgeSoftness * 2f;

    private void SetIris(Vector2 center, float radius)
    {
        irisMaterial.SetVector(
            CenterId,
            new Vector4(center.x, center.y, 0f, 0f)
        );

        irisMaterial.SetFloat(RadiusId, radius);
        irisMaterial.SetFloat(AspectId, GetAspect());
        irisMaterial.SetFloat(FeatherId, edgeSoftness);
    }

    private void SetTimerDisplay(float seconds)
    {
        if (timerText == null)
        {
            return;
        }

        int totalCentiseconds =
            Mathf.FloorToInt(Mathf.Max(0f, seconds) * 100f);

        int wholeSeconds = totalCentiseconds / 100;
        int centiseconds = totalCentiseconds % 100;

        timerText.text =
            $"{wholeSeconds:00}:{centiseconds:00}";
    }

    private void OnDestroy()
    {
        if (irisMaterial != null)
        {
            Destroy(irisMaterial);
        }

        // The next scene owns the transition after the handoff.
        if (isRestarting && !isHandingOff)
        {
            RestoreScene();
            transitionActive = false;
            pendingScenePath = null;
        }
    }
}