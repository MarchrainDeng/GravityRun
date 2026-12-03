using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(SpriteRenderer))]
public class JellyVisual : MonoBehaviour
{
    [Header("RB")]
    [SerializeField] private Rigidbody2D playerRb;

    [Header("Horizontal Spring")]
    [SerializeField, Min(1f)]
    private float springStrength = 100f;

    [SerializeField, Min(0f)]
    private float damping = 8f;

    [SerializeField, Min(0f)]
    private float inertiaStrength = 0.08f;

    [SerializeField, Min(0f)]
    private float maxOffset = 0.35f;

    [Header("Bend Shape")]
    [SerializeField, Range(1f, 4f)]
    private float bendPower = 1.5f;

    [Header("Jump and Landing")]
    [SerializeField] private PlayerMovement playerMovement;

    [SerializeField, Min(1f)]
    private float squashSpringStrength = 150f;

    [SerializeField, Min(0f)]
    private float squashDamping = 10f;

    [SerializeField, Min(0f)]
    private float jumpSquashImpulse = 2.5f;

    [SerializeField, Min(0f)]
    private float landingSquashStrength = 0.35f;

    [SerializeField, Min(0f)]
    private float maxLandingImpulse = 5f;

    [Header("Fall Stretch")]
    [SerializeField, Range(0f, 0.3f)]
    private float fallStretch = 0.12f;

    [SerializeField, Min(0.1f)]
    private float fullStretchSpeed = 12f;

    [Header("Height Limits")]
    [SerializeField, Range(0.4f, 1f)]
    private float minHeightScale = 0.65f;

    [SerializeField, Range(1f, 1.5f)]
    private float maxHeightScale = 1.25f;

    [SerializeField] private Sprite airborneSprite;

    [Header("Blocked Jump Feedback")]
    [SerializeField] private Sprite blockedJumpSprite;

    [SerializeField, Range(0.4f, 1f)]
    private float blockedJumpHeight = 0.8f;

    [SerializeField, Min(0.01f)]
    private float blockedJumpCompressDuration = 0.06f;

    [SerializeField, Min(0.01f)]
    private float blockedJumpRecoverDuration = 0.16f;

    [SerializeField, Min(0.01f)]
    private float blockedJumpCancelDuration = 0.08f;

    private SpriteRenderer sourceRenderer;
    private GameObject meshObject;
    private Mesh mesh;
    private Material runtimeMaterial;

    private Vector3[] originalVertices;
    private Vector3[] deformedVertices;

    private float bottomY;
    private float height;

    private float offset;
    private float offsetVelocity;
    private float previousSpeed;

    private float squashOffset;
    private float squashVelocity;
    private float previousVerticalSpeed;

    private bool wasGrounded;

    private bool blockedJumpActive;
    private bool blockedJumpCancelling;
    private float blockedJumpElapsed;
    private float blockedJumpScale = 1f;
    private float blockedJumpStartScale = 1f;

    private bool recallSquashActive;
    private float recallHeightScale = 1f;

    private bool portalDeformationActive;
    private float portalWidthScale = 1f;
    private float portalHeightScale = 1f;
    private Vector3 portalLocalOffset;

    [Header("Slow Fall Shake")]
    [SerializeField]
    private bool enableSlowFallShake = false;

    [SerializeField, Min(0f)]
    private float slowFallShakeAmplitude = 0.015f;

    [SerializeField, Min(0.1f)]
    private float slowFallShakeFrequency = 20f;

    [SerializeField, Min(0.01f)]
    private float slowFallShakeBlendSpeed = 25f;

    private Vector3 slowFallShakeOffset;

    private bool goalExpressionActive;
    private Sprite goalExpressionSprite;
    private void Start()
    {
        sourceRenderer = GetComponent<SpriteRenderer>();

        if (playerRb == null || sourceRenderer.sprite == null)
        {
            Debug.LogError(
                "JellyVisual: Assign Player Rb and a source sprite.",
                this
            );

            enabled = false;
            return;
        }

        CreateMesh();

        if (mesh == null)
        {
            enabled = false;
            return;
        }

        previousSpeed = GetLocalHorizontalSpeed();

        sourceRenderer.enabled = false;
    }

    private float GetLocalHorizontalSpeed()
    {
        Vector3 worldVelocity = new Vector3(
            playerRb.linearVelocity.x,
            0f,
            0f
        );

        return transform.InverseTransformVector(worldVelocity).x;
    }

    private void FixedUpdate()
    {
        if (mesh == null)
        {
            return;
        }

        UpdateSquash();

        if (recallSquashActive || portalDeformationActive)
        {
            offset = 0f;
            offsetVelocity = 0f;
            return;
        }

        float currentSpeed = GetLocalHorizontalSpeed();
        float speedChange = currentSpeed - previousSpeed;

        previousSpeed = currentSpeed;

        offsetVelocity -= speedChange * inertiaStrength;

        int steps = Mathf.CeilToInt(
            Time.fixedDeltaTime / 0.005f
        );

        float stepTime = Time.fixedDeltaTime / steps;

        for (int i = 0; i < steps; i++)
        {
            offsetVelocity +=
                -offset * springStrength * stepTime;

            offsetVelocity *= Mathf.Exp(
                -damping * stepTime
            );

            offset += offsetVelocity * stepTime;

            if (Mathf.Abs(offset) > maxOffset)
            {
                offset = Mathf.Clamp(
                    offset,
                    -maxOffset,
                    maxOffset
                );

                if (offset * offsetVelocity > 0f)
                {
                    offsetVelocity = 0f;
                }
            }
        }
    }

    private void LateUpdate()
    {
        if (mesh == null)
        {
            return;
        }

        UpdateBlockedJumpSquash();
        UpdateAppearance();

        // Portal deformation has priority over normal deformation.
        if (portalDeformationActive)
        {
            ApplyPortalDeformation();
            return;
        }

        float heightScale = recallSquashActive
            ? recallHeightScale
            : Mathf.Clamp(
                1f + squashOffset,
                minHeightScale,
                maxHeightScale
            );

        if (!recallSquashActive)
        {
            heightScale = Mathf.Max(
                0.1f,
                heightScale * blockedJumpScale
            );
        }

        float widthScale = 1f / heightScale;

        Vector3 shakeOffset = GetSlowFallShakeOffset();

        Sprite sprite = sourceRenderer.sprite;

        float centerX =
            (sprite.rect.width * 0.5f - sprite.pivot.x)
            / sprite.pixelsPerUnit;

        for (int i = 0; i < originalVertices.Length; i++)
        {
            Vector3 original = originalVertices[i];

            float normalizedHeight = Mathf.Clamp01(
                (original.y - bottomY) / height
            );

            float bendWeight = Mathf.Pow(
                normalizedHeight,
                bendPower
            );

            Vector3 vertex = original;

            vertex.x =
                centerX +
                (original.x - centerX) * widthScale +
                offset * bendWeight;

            // Keep the original bottom fixed while changing height.
            vertex.y =
                bottomY +
                (original.y - bottomY) * heightScale;

            deformedVertices[i] = vertex + shakeOffset;
        }

        mesh.vertices = deformedVertices;
        mesh.RecalculateBounds();
    }

    public void PlayBlockedJumpSquash()
    {
        if (recallSquashActive || portalDeformationActive)
        {
            return;
        }

        blockedJumpStartScale = blockedJumpScale;
        blockedJumpElapsed = 0f;

        blockedJumpCancelling = false;
        blockedJumpActive = true;
    }

    public void CancelBlockedJumpSquash()
    {
        if (!blockedJumpActive || blockedJumpCancelling)
        {
            return;
        }

        // Recover from the current shape without snapping.
        blockedJumpStartScale = blockedJumpScale;
        blockedJumpElapsed = 0f;
        blockedJumpCancelling = true;
    }

    private void UpdateBlockedJumpSquash()
    {
        if (!blockedJumpActive)
        {
            return;
        }

        if (recallSquashActive || portalDeformationActive)
        {
            ResetBlockedJumpSquash();
            return;
        }

        if (playerMovement != null &&
            (Mathf.Abs(playerMovement.HorizontalInput) > 0.01f ||
             !playerMovement.IsGrounded ||
             playerMovement.IsInputLocked))
        {
            CancelBlockedJumpSquash();
        }

        blockedJumpElapsed += Mathf.Min(
            Time.deltaTime,
            1f / 30f
        );

        if (blockedJumpCancelling)
        {
            float t = Mathf.Clamp01(
                blockedJumpElapsed /
                Mathf.Max(0.01f, blockedJumpCancelDuration)
            );

            blockedJumpScale = Mathf.Lerp(
                blockedJumpStartScale,
                1f,
                Mathf.SmoothStep(0f, 1f, t)
            );

            if (t >= 1f)
            {
                ResetBlockedJumpSquash();
            }

            return;
        }

        float compress = Mathf.Max(
            0.01f,
            blockedJumpCompressDuration
        );

        float recover = Mathf.Max(
            0.01f,
            blockedJumpRecoverDuration
        );

        float target = Mathf.Clamp(
            blockedJumpHeight,
            0.4f,
            1f
        );

        if (blockedJumpElapsed < compress)
        {
            float t = blockedJumpElapsed / compress;

            blockedJumpScale = Mathf.Lerp(
                blockedJumpStartScale,
                target,
                Mathf.SmoothStep(0f, 1f, t)
            );
        }
        else
        {
            float t = Mathf.Clamp01(
                (blockedJumpElapsed - compress) / recover
            );

            blockedJumpScale = Mathf.Lerp(
                target,
                1f,
                Mathf.SmoothStep(0f, 1f, t)
            );

            if (t >= 1f)
            {
                ResetBlockedJumpSquash();
            }
        }
    }

    private void ResetBlockedJumpSquash()
    {
        blockedJumpActive = false;
        blockedJumpCancelling = false;

        blockedJumpElapsed = 0f;
        blockedJumpScale = 1f;
        blockedJumpStartScale = 1f;
    }

    private void UpdateSquash()
    {
        if (playerMovement == null || playerRb == null)
        {
            return;
        }

        float verticalSpeed = playerRb.linearVelocity.y;
        bool grounded = playerMovement.IsGrounded;

        float speedChange =
            verticalSpeed - previousVerticalSpeed;

        bool justJumped =
            !grounded &&
            verticalSpeed > 1f &&
            speedChange > 1f;

        if (justJumped)
        {
            squashVelocity -= jumpSquashImpulse;
        }

        if (grounded && !wasGrounded)
        {
            float landingSpeed = Mathf.Max(
                0f,
                -previousVerticalSpeed
            );

            float impulse = Mathf.Min(
                landingSpeed * landingSquashStrength,
                maxLandingImpulse
            );

            squashVelocity -= impulse;
        }

        float targetOffset = 0f;

        if (!grounded && verticalSpeed < 0f)
        {
            float fallRatio = Mathf.Clamp01(
                -verticalSpeed /
                Mathf.Max(0.1f, fullStretchSpeed)
            );

            targetOffset = fallRatio * fallStretch;
        }

        int steps = Mathf.CeilToInt(
            Time.fixedDeltaTime / 0.005f
        );

        float stepTime = Time.fixedDeltaTime / steps;

        float minOffset = minHeightScale - 1f;
        float maxOffset = maxHeightScale - 1f;

        for (int i = 0; i < steps; i++)
        {
            float force =
                (targetOffset - squashOffset) *
                squashSpringStrength;

            squashVelocity += force * stepTime;

            squashVelocity *= Mathf.Exp(
                -squashDamping * stepTime
            );

            squashOffset += squashVelocity * stepTime;

            if (squashOffset < minOffset)
            {
                squashOffset = minOffset;

                if (squashVelocity < 0f)
                {
                    squashVelocity = 0f;
                }
            }
            else if (squashOffset > maxOffset)
            {
                squashOffset = maxOffset;

                if (squashVelocity > 0f)
                {
                    squashVelocity = 0f;
                }
            }
        }

        previousVerticalSpeed = verticalSpeed;
        wasGrounded = grounded;
    }

    private void UpdateAppearance()
    {
        if (runtimeMaterial == null ||
            sourceRenderer == null ||
            playerMovement == null)
        {
            return;
        }

        // The goal expression overrides all normal expressions.
        if (goalExpressionActive && goalExpressionSprite != null)
        {
            Texture goalTexture = goalExpressionSprite.texture;

            if (runtimeMaterial.GetTexture("_MainTex") != goalTexture)
            {
                runtimeMaterial.SetTexture("_MainTex", goalTexture);
            }

            return;
        }

        Sprite targetSprite = sourceRenderer.sprite;

        // Use the airborne expression while airborne or teleporting.
        if ((!playerMovement.IsGrounded ||
             recallSquashActive ||
             portalDeformationActive) &&
            airborneSprite != null)
        {
            targetSprite = airborneSprite;
        }

        // Show the blocked-jump expression during its visual feedback.
        // Recall and portal effects keep control of their own expression.
        if (blockedJumpActive &&
            !recallSquashActive &&
            !portalDeformationActive &&
            blockedJumpSprite != null)
        {
            targetSprite = blockedJumpSprite;
        }

        if (targetSprite == null)
        {
            return;
        }

        Texture targetTexture = targetSprite.texture;

        if (runtimeMaterial.GetTexture("_MainTex") != targetTexture)
        {
            runtimeMaterial.SetTexture(
                "_MainTex",
                targetTexture
            );
        }
    }

    public void BeginRecallSquash()
    {
        slowFallShakeOffset = Vector3.zero;

        ResetBlockedJumpSquash();

        recallSquashActive = true;
        recallHeightScale = 1f;

        offset = 0f;
        offsetVelocity = 0f;

        squashOffset = 0f;
        squashVelocity = 0f;
    }

    public void SetRecallHeight(float value)
    {
        recallHeightScale = Mathf.Clamp(
            value,
            0.4f,
            1f
        );
    }

    public void EndRecallSquash()
    {
        recallSquashActive = false;
        recallHeightScale = 1f;

        squashOffset = 0f;
        squashVelocity = 0f;

        if (playerRb != null)
        {
            previousVerticalSpeed =
                playerRb.linearVelocity.y;
        }

        if (playerMovement != null)
        {
            wasGrounded = playerMovement.IsGrounded;
        }
    }

    public void BeginPortalDeformation()
    {
        slowFallShakeOffset = Vector3.zero;

        ResetBlockedJumpSquash();

        portalDeformationActive = true;

        portalWidthScale = 1f;
        portalHeightScale = 1f;
        portalLocalOffset = Vector3.zero;

        offset = 0f;
        offsetVelocity = 0f;

        squashOffset = 0f;
        squashVelocity = 0f;
    }

    public void SetPortalShape(
        float widthScale,
        float heightScale,
        Vector3 portalWorldCenter,
        float pullAmount)
    {
        portalWidthScale = Mathf.Max(0f, widthScale);
        portalHeightScale = Mathf.Max(0f, heightScale);

        Sprite sprite = sourceRenderer.sprite;

        Vector3 originalCenter = new Vector3(
            (sprite.rect.width * 0.5f - sprite.pivot.x)
                / sprite.pixelsPerUnit,
            bottomY + height * 0.5f,
            0f
        );

        Vector3 localPortalCenter =
            transform.InverseTransformPoint(portalWorldCenter);

        localPortalCenter.z = originalCenter.z;

        portalLocalOffset =
            (localPortalCenter - originalCenter) *
            Mathf.Clamp01(pullAmount);
    }

    private void ApplyPortalDeformation()
    {
        Sprite sprite = sourceRenderer.sprite;

        Vector3 center = new Vector3(
            (sprite.rect.width * 0.5f - sprite.pivot.x)
                / sprite.pixelsPerUnit,
            bottomY + height * 0.5f,
            0f
        );

        for (int i = 0; i < originalVertices.Length; i++)
        {
            Vector3 relative =
                originalVertices[i] - center;

            deformedVertices[i] = center + new Vector3(
                relative.x * portalWidthScale,
                relative.y * portalHeightScale,
                relative.z
            ) + portalLocalOffset;
        }

        mesh.vertices = deformedVertices;
        mesh.RecalculateBounds();
    }

    public void EndPortalDeformation()
    {
        portalDeformationActive = false;

        portalWidthScale = 1f;
        portalHeightScale = 1f;
        portalLocalOffset = Vector3.zero;

        offset = 0f;
        offsetVelocity = 0f;

        squashOffset = 0f;
        squashVelocity = 0f;

        // Avoid interpreting the teleport as a new impact.
        if (playerRb != null)
        {
            previousSpeed = GetLocalHorizontalSpeed();

            previousVerticalSpeed =
                playerRb.linearVelocity.y;
        }

        if (playerMovement != null)
        {
            wasGrounded = playerMovement.IsGrounded;
        }
    }

    private void CreateMesh()
    {
        Sprite sprite = sourceRenderer.sprite;

        if (sprite.packed)
        {
            Debug.LogError(
                "JellyVisual: Remove this sprite from the Sprite Atlas before using JellyVisual.",
                this
            );

            return;
        }

        Shader shader = Shader.Find(
            "Universal Render Pipeline/2D/Sprite-Unlit-Default"
        );

        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        if (shader == null)
        {
            Debug.LogError(
                "JellyVisual: Could not find a compatible sprite shader.",
                this
            );

            return;
        }

        Rect rect = sprite.rect;
        Texture2D texture = sprite.texture;

        float pixelsPerUnit = sprite.pixelsPerUnit;

        float width = rect.width / pixelsPerUnit;
        height = rect.height / pixelsPerUnit;

        float leftX = -sprite.pivot.x / pixelsPerUnit;
        bottomY = -sprite.pivot.y / pixelsPerUnit;

        const int columns = 24;
        const int rows = 24;

        int verticesPerRow = columns + 1;

        int vertexCount =
            verticesPerRow * (rows + 1);

        originalVertices = new Vector3[vertexCount];
        deformedVertices = new Vector3[vertexCount];

        Vector2[] uvs = new Vector2[vertexCount];
        Color[] colors = new Color[vertexCount];

        int[] triangles = new int[columns * rows * 6];

        for (int y = 0; y <= rows; y++)
        {
            float normalizedY = (float)y / rows;

            for (int x = 0; x <= columns; x++)
            {
                float normalizedX = (float)x / columns;

                int index =
                    y * verticesPerRow + x;

                Vector3 position = new Vector3(
                    leftX + normalizedX * width,
                    bottomY + normalizedY * height,
                    0f
                );

                originalVertices[index] = position;
                deformedVertices[index] = position;

                uvs[index] = new Vector2(
                    (rect.x + normalizedX * rect.width)
                        / texture.width,
                    (rect.y + normalizedY * rect.height)
                        / texture.height
                );

                colors[index] = sourceRenderer.color;
            }
        }

        int triangleIndex = 0;

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                int bottomLeft = y * verticesPerRow + x;
                int bottomRight = bottomLeft + 1;

                int topLeft =
                    bottomLeft + verticesPerRow;

                int topRight = topLeft + 1;

                triangles[triangleIndex++] = bottomLeft;
                triangles[triangleIndex++] = topLeft;
                triangles[triangleIndex++] = bottomRight;

                triangles[triangleIndex++] = bottomRight;
                triangles[triangleIndex++] = topLeft;
                triangles[triangleIndex++] = topRight;
            }
        }

        mesh = new Mesh();
        mesh.name = "Jelly Grid Mesh";
        mesh.MarkDynamic();

        mesh.vertices = deformedVertices;
        mesh.uv = uvs;
        mesh.colors = colors;
        mesh.triangles = triangles;

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        runtimeMaterial = new Material(shader);

        runtimeMaterial.SetTexture(
            "_MainTex",
            texture
        );

        if (runtimeMaterial.HasProperty("_Color"))
        {
            runtimeMaterial.SetColor(
                "_Color",
                Color.white
            );
        }

        if (runtimeMaterial.HasProperty("_RendererColor"))
        {
            runtimeMaterial.SetColor(
                "_RendererColor",
                Color.white
            );
        }

        meshObject = new GameObject("JellyMesh");
        meshObject.layer = gameObject.layer;

        meshObject.transform.SetParent(
            transform,
            false
        );

        MeshFilter filter =
            meshObject.AddComponent<MeshFilter>();

        MeshRenderer renderer =
            meshObject.AddComponent<MeshRenderer>();

        filter.sharedMesh = mesh;
        renderer.sharedMaterial = runtimeMaterial;

        renderer.sortingLayerID =
            sourceRenderer.sortingLayerID;

        renderer.sortingOrder =
            sourceRenderer.sortingOrder;

        offset = 0f;
        offsetVelocity = 0f;
    }

    private Vector3 GetSlowFallShakeOffset()
    {
        bool shouldShake =
            enableSlowFallShake &&
            playerMovement != null &&
            playerMovement.isActiveAndEnabled &&
            playerMovement.IsSlowFalling &&
            !playerMovement.IsInputLocked &&
            !recallSquashActive &&
            !portalDeformationActive;

        Vector3 targetOffset = Vector3.zero;

        if (shouldShake)
        {
            float sampleTime =
                Time.time * slowFallShakeFrequency;

            float horizontalNoise =
                Mathf.PerlinNoise(sampleTime, 12.37f) * 2f - 1f;

            float verticalNoise =
                Mathf.PerlinNoise(45.19f, sampleTime) * 2f - 1f;

            Vector3 worldOffset = Vector3.ClampMagnitude(
                new Vector3(
                    horizontalNoise,
                    verticalNoise,
                    0f
                ),
                1f
            ) * slowFallShakeAmplitude;

            // Convert world-space amplitude into mesh-local space.
            targetOffset =
                transform.InverseTransformVector(worldOffset);
        }

        float blend = 1f - Mathf.Exp(
            -slowFallShakeBlendSpeed * Time.deltaTime
        );

        // Smoothly blend in and return to the normal position.
        slowFallShakeOffset = Vector3.Lerp(
            slowFallShakeOffset,
            targetOffset,
            blend
        );

        if (!shouldShake &&
            slowFallShakeOffset.sqrMagnitude < 0.00000001f)
        {
            slowFallShakeOffset = Vector3.zero;
        }

        return slowFallShakeOffset;
    }
    private void OnDisable()
    {
        ResetBlockedJumpSquash();
        slowFallShakeOffset = Vector3.zero;
    }

    private void OnDestroy()
    {
        if (sourceRenderer != null)
        {
            sourceRenderer.enabled = true;
        }

        if (meshObject != null)
        {
            Destroy(meshObject);
        }

        if (mesh != null)
        {
            Destroy(mesh);
        }

        if (runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);
        }
    }
    public void SetGoalExpression(Sprite sprite)
    {
        goalExpressionSprite = sprite;
        goalExpressionActive = sprite != null;
    }
}