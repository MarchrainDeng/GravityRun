using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class TitleDecorationScroller : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TitleCatUIJump catJump;
    [SerializeField] private Image decorationPrefab;

    [Header("Movement")]
    [SerializeField, Min(0.1f)]
    private float moveSpeed = 100f;

    [Header("Spawn Interval")]
    [SerializeField, Min(0.1f)]
    private float minSpawnInterval = 0.8f;

    [SerializeField, Min(0.1f)]
    private float maxSpawnInterval = 1.5f;

    [Header("Spawn Variation")]
    [SerializeField]
    private Vector2 verticalRange = new Vector2(0.1f, 0.9f);

    [SerializeField, Min(0.1f)]
    private float minScale = 0.7f;

    [SerializeField, Min(0.1f)]
    private float maxScale = 1.2f;

    [Header("Offscreen Padding")]
    [SerializeField, Min(0f)]
    private float spawnPadding = 10f;

    [SerializeField, Min(0f)]
    private float destroyPadding = 10f;

    [Header("Capacity")]
    [SerializeField, Min(1)]
    private int maxDecorations = 40;

    private RectTransform layer;

    private readonly List<RectTransform> decorations =
        new List<RectTransform>();

    private readonly Vector3[] corners = new Vector3[4];

    private float spawnTimer;

    private void Awake()
    {
        layer = GetComponent<RectTransform>();

        if (catJump == null || decorationPrefab == null)
        {
            Debug.LogError(
                "TitleDecorationScroller: Assign Cat Jump and Decoration Prefab.",
                this
            );

            enabled = false;
        }
    }

    private void Start()
    {
        // Register the images already placed in the scene.
        foreach (Transform child in transform)
        {
            Image image = child.GetComponent<Image>();

            if (image != null)
            {
                image.raycastTarget = false;
                decorations.Add(image.rectTransform);
            }
        }

        ResetSpawnTimer();
    }

    private void LateUpdate()
    {
        if (catJump == null ||
            !catJump.IsAirborne ||
            SceneRestartController.IsTransitioning)
        {
            return;
        }

        float deltaTime = Mathf.Min(
            Time.unscaledDeltaTime,
            0.05f
        );

        MoveDecorations(deltaTime);

        // Advance spawn timing only while the cat is airborne.
        spawnTimer -= deltaTime;

        if (spawnTimer <= 0f)
        {
            if (decorations.Count < maxDecorations)
            {
                SpawnDecoration();
            }

            ResetSpawnTimer();
        }
    }

    private void MoveDecorations(float deltaTime)
    {
        float distance = moveSpeed * deltaTime;

        for (int i = decorations.Count - 1; i >= 0; i--)
        {
            RectTransform decoration = decorations[i];

            if (decoration == null)
            {
                decorations.RemoveAt(i);
                continue;
            }

            decoration.localPosition +=
                Vector3.right * distance;

            GetHorizontalBounds(
                decoration,
                out float left,
                out float right
            );

            // Destroy only after the entire image has left the right edge.
            if (left > layer.rect.xMax + destroyPadding)
            {
                decorations.RemoveAt(i);
                Destroy(decoration.gameObject);
            }
        }
    }

    private void SpawnDecoration()
    {
        Image image = Instantiate(
            decorationPrefab,
            layer,
            false
        );

        image.gameObject.SetActive(true);
        image.raycastTarget = false;

        RectTransform decoration = image.rectTransform;

        decoration.anchorMin = new Vector2(0.5f, 0.5f);
        decoration.anchorMax = new Vector2(0.5f, 0.5f);
        decoration.pivot = new Vector2(0.5f, 0.5f);

        float minimumScale = Mathf.Max(0.1f, minScale);
        float maximumScale = Mathf.Max(minimumScale, maxScale);

        float scaleMultiplier = Random.Range(
            minimumScale,
            maximumScale
        );

        Vector3 prefabScale =
            decorationPrefab.rectTransform.localScale;

        decoration.localScale = new Vector3(
            prefabScale.x * scaleMultiplier,
            prefabScale.y * scaleMultiplier,
            prefabScale.z
        );

        float lower = Mathf.Clamp01(
            Mathf.Min(verticalRange.x, verticalRange.y)
        );

        float upper = Mathf.Clamp01(
            Mathf.Max(verticalRange.x, verticalRange.y)
        );

        float y = Mathf.Lerp(
            layer.rect.yMin,
            layer.rect.yMax,
            Random.Range(lower, upper)
        );

        decoration.localPosition = new Vector3(
            layer.rect.xMin,
            y,
            0f
        );

        GetHorizontalBounds(
            decoration,
            out float left,
            out float right
        );

        // Place the entire image outside the left edge.
        float correction =
            layer.rect.xMin - spawnPadding - right;

        decoration.localPosition +=
            Vector3.right * correction;

        decorations.Add(decoration);
    }

    private void GetHorizontalBounds(
        RectTransform decoration,
        out float left,
        out float right)
    {
        decoration.GetWorldCorners(corners);

        left = float.PositiveInfinity;
        right = float.NegativeInfinity;

        for (int i = 0; i < corners.Length; i++)
        {
            float x = layer.InverseTransformPoint(corners[i]).x;

            left = Mathf.Min(left, x);
            right = Mathf.Max(right, x);
        }
    }

    private void ResetSpawnTimer()
    {
        float minimum = Mathf.Max(0.1f, minSpawnInterval);
        float maximum = Mathf.Max(minimum, maxSpawnInterval);

        spawnTimer = Random.Range(minimum, maximum);
    }
}