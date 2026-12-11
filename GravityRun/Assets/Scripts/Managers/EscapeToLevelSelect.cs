using UnityEngine;
using UnityEngine.InputSystem;

public class EscapeToLevelSelect : MonoBehaviour
{
    [Header("Target Scene")]
    [SerializeField]
    private string levelSelectSceneName = "StageSelectScene";

    [Header("References")]
    [SerializeField]
    private SceneRestartController transitionController;

    private void Awake()
    {
        if (transitionController == null)
        {
            transitionController =
                FindFirstObjectByType<SceneRestartController>();
        }
    }

    private void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        // Respect transition and goal celebration input locks.
        if (SceneRestartController.IsTransitioning ||
            GoalArrivalSequence.IsInputBlocked)
        {
            return;
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ReturnToLevelSelect();
        }
    }

    public void ReturnToLevelSelect()
    {
        if (SceneRestartController.IsTransitioning ||
            GoalArrivalSequence.IsInputBlocked)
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
                "EscapeToLevelSelect: No SceneRestartController was found.",
                this
            );

            return;
        }

        if (string.IsNullOrWhiteSpace(levelSelectSceneName))
        {
            Debug.LogError(
                "EscapeToLevelSelect: Assign the level selection scene name.",
                this
            );

            return;
        }

        transitionController.LoadSceneWithTransition(
            levelSelectSceneName.Trim()
        );
    }
}