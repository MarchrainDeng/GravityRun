using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class RecallHourglassIndicator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PositionRecall positionRecall;

    [Header("Sprites")]
    [SerializeField] private Sprite readySprite;
    [SerializeField] private Sprite recordedSprite;

    private SpriteRenderer spriteRenderer;

    private bool hasRecordedPosition;
    private bool hasBeenUsed;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.enabled = false;
    }

    private void LateUpdate()
    {
        // Resolve the reference after scene objects have initialized.
        if (positionRecall == null)
        {
            positionRecall =
                GetComponentInParent<PositionRecall>();

            if (positionRecall == null)
            {
                positionRecall =
                    FindFirstObjectByType<PositionRecall>();
            }
        }

        RefreshAppearance();
    }

    public void MarkPositionRecorded()
    {
        if (hasBeenUsed)
        {
            return;
        }

        hasRecordedPosition = true;

        RefreshAppearance();
    }

    public void MarkRecallUsed()
    {
        hasBeenUsed = true;

        RefreshAppearance();
    }

    private void RefreshAppearance()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        bool shouldShow =
            positionRecall != null &&
            positionRecall.isActiveAndEnabled &&
            positionRecall.TimeRecallEnabled &&
            !hasBeenUsed;

        if (!shouldShow)
        {
            spriteRenderer.enabled = false;
            return;
        }

        Sprite targetSprite = hasRecordedPosition
            ? recordedSprite
            : readySprite;

        spriteRenderer.sprite = targetSprite;
        spriteRenderer.enabled = targetSprite != null;
    }
}