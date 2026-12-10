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

    // Preserve the original interface for title and back buttons.
    public void OpenTargetScene()
    {
        OpenScene(targetSceneName);
    }

    public void OpenScene(string sceneName)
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

        if (string.IsNullOrWhiteSpace(sceneName) ||
            !Application.CanStreamedLevelBeLoaded(sceneName.Trim()))
        {
            Debug.LogError(
                $"TitleMenuController: Scene '{sceneName}' cannot be loaded. " +
                "Check its name and the build scene list.",
                this
            );

            return;
        }

        Vector2 clickPosition = Mouse.current != null
            ? Mouse.current.position.ReadValue()
            : new Vector2(
                Screen.width * 0.5f,
                Screen.height * 0.5f
            );

        sceneChangeRequested = true;

        StartCoroutine(
            OpenSceneRoutine(sceneName.Trim(), clickPosition)
        );
    }

    private IEnumerator OpenSceneRoutine(
        string sceneName,
        Vector2 clickPosition)
    {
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
                sceneName,
                clickPosition
            );

        if (!started)
        {
            sceneChangeRequested = false;
        }
    }

    public void QuitGame()
    {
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