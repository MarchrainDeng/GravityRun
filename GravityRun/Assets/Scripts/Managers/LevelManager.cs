using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class LevelManager : MonoBehaviour
{
    [Header("Level Order")]
    [SerializeField] private LevelSequence levelSequence;

    [Header("Events")]
    [SerializeField]
    private UnityEvent onAllLevelsCompleted = new UnityEvent();

    private bool isLoading;
    private bool allLevelsCompleted;

    public void LoadNextLevel()
    {
        if (isLoading || allLevelsCompleted)
        {
            return;
        }

        if (levelSequence == null)
        {
            Debug.LogError(
                "LevelManager: Assign a Level Sequence.",
                this
            );

            return;
        }

        string currentSceneName =
            SceneManager.GetActiveScene().name;

        int currentIndex =
            levelSequence.FindSceneIndex(currentSceneName);

        if (currentIndex < 0)
        {
            Debug.LogError(
                $"LevelManager: Current scene '{currentSceneName}' " +
                "was not found in the level sequence.",
                this
            );

            return;
        }

        int nextIndex = currentIndex + 1;

        if (nextIndex >= levelSequence.Count)
        {
            allLevelsCompleted = true;

            Debug.Log("All levels completed.", this);

            // Connect the future ending screen here.
            onAllLevelsCompleted.Invoke();
            return;
        }

        string nextSceneName =
            levelSequence.GetSceneName(nextIndex);

        if (string.IsNullOrEmpty(nextSceneName))
        {
            Debug.LogError(
                $"LevelManager: Scene entry {nextIndex} is empty.",
                this
            );

            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError(
                $"LevelManager: Scene '{nextSceneName}' cannot be loaded. " +
                "Check its name and the build scene list.",
                this
            );

            return;
        }

        SceneRestartController transitionController =
            FindFirstObjectByType<SceneRestartController>();

        if (transitionController == null)
        {
            Debug.LogError(
                "LevelManager: No active SceneRestartController was found.",
                this
            );

            return;
        }

        isLoading = transitionController.LoadSceneWithTransition(
            nextSceneName
        );
    }
}