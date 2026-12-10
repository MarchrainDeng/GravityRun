using UnityEngine;

public class LevelProgressDebug : MonoBehaviour
{
    [Header("Level Order")]
    [SerializeField] private LevelSequence levelSequence;

    [ContextMenu("Clear Level Completion Progress")]
    private void ClearLevelCompletionProgress()
    {
        if (levelSequence == null)
        {
            Debug.LogWarning(
                "LevelProgressDebug: Assign a Level Sequence.",
                this
            );

            return;
        }

        LevelProgress.ClearProgress(levelSequence);

        // Refresh all active level buttons immediately in Play Mode.
        if (Application.isPlaying)
        {
            LevelSelectButton[] buttons =
                FindObjectsByType<LevelSelectButton>(
                    FindObjectsSortMode.None
                );

            foreach (LevelSelectButton button in buttons)
            {
                button.Refresh();
            }
        }

        Debug.Log("Level completion progress cleared.", this);
    }
}