using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
[RequireComponent(typeof(UIButtonJellyFeedback))]
public class LevelSelectButton : MonoBehaviour
{
    [Header("Level Order")]
    [SerializeField] private LevelSequence levelSequence;

    [SerializeField, Min(0)]
    private int levelIndex;

    [Header("References")]
    [SerializeField] private TitleMenuController menuController;

    [Header("State Sprites")]
    [SerializeField] private Sprite availableSprite;
    [SerializeField] private Sprite lockedSprite;

    private Button button;
    private UIButtonJellyFeedback feedback;

    private void Awake()
    {
        button = GetComponent<Button>();
        feedback = GetComponent<UIButtonJellyFeedback>();
    }

    private void OnEnable()
    {
        button.onClick.AddListener(HandleClick);
        Refresh();
    }

    private void OnDisable()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(HandleClick);
        }
    }

    public void Refresh()
    {
        bool validEntry =
            levelSequence != null &&
            levelIndex >= 0 &&
            levelIndex < levelSequence.Count &&
            !string.IsNullOrWhiteSpace(
                levelSequence.GetSceneName(levelIndex)
            );

        bool unlocked =
            validEntry &&
            LevelProgress.IsUnlocked(levelSequence, levelIndex);

        button.interactable = unlocked;

        feedback.SetNormalSprite(
            unlocked ? availableSprite : lockedSprite
        );
    }

    private void HandleClick()
    {
        if (!LevelProgress.IsUnlocked(levelSequence, levelIndex))
        {
            return;
        }

        if (menuController == null)
        {
            menuController =
                FindFirstObjectByType<TitleMenuController>();
        }

        if (menuController == null)
        {
            Debug.LogError(
                "LevelSelectButton: No TitleMenuController was found.",
                this
            );

            return;
        }

        string sceneName =
            levelSequence.GetSceneName(levelIndex);

        menuController.OpenScene(sceneName);
    }
}