using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class TitleMenuController : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private SceneRestartController transitionController;

    [Header("Target Scene")]
    [SerializeField]
    private string targetSceneName = "Stage01";

    [Header("Click Animation")]
    [SerializeField, Min(0f)]
    private float transitionDelay = 0.2f;

    private bool sceneChangeRequested;

    public void OpenTargetScene()
    {
        if (sceneChangeRequested ||
            SceneRestartController.IsTransitioning)
        {
            return;
        }

        if (transitionController == null)
        {
            transitionController =
                FindFirstObjectByType<SceneRestartController>();
        }

        if (transitionController == null)
        {
            Debug.LogError(
                "TitleMenuController: No SceneRestartController was found.",
                this
            );

            return;
        }

        if (string.IsNullOrWhiteSpace(targetSceneName) ||
            !Application.CanStreamedLevelBeLoaded(targetSceneName.Trim()))
        {
            Debug.LogError(
                "TitleMenuController: Check the target scene name " +
                "and include it in the build scene list.",
                this
            );

            return;
        }

        // Capture the position now, before the animation delay.
        Vector2 clickPosition = Mouse.current != null
            ? Mouse.current.position.ReadValue()
            : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        sceneChangeRequested = true;

        StartCoroutine(OpenSceneRoutine(clickPosition));
    }

    private IEnumerator OpenSceneRoutine(Vector2 clickPosition)
    {
        // Allow all click feedback handlers to run first.
        yield return null;

        float elapsed = 0f;

        while (elapsed < transitionDelay)
        {
            yield return null;

            elapsed += Mathf.Min(
                Time.unscaledDeltaTime,
                1f / 30f
            );
        }

        bool started =
            transitionController.LoadSceneFromScreenPoint(
                targetSceneName.Trim(),
                clickPosition
            );

        if (!started)
        {
            sceneChangeRequested = false;
        }
    }

    public void QuitGame()
    {
        // Stop Play Mode in the Editor; quit the built application.
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        sceneChangeRequested = false;
    }
}