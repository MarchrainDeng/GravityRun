using System.Collections.Generic;
using UnityEngine;

public class FlagTouchJelly : MonoBehaviour
{
    [Header("Visual Reference")]
    [SerializeField] private Transform visualPivot;

    [Header("Spring Settings")]
    [SerializeField, Min(1f)]
    private float springStrength = 100f;

    [SerializeField, Min(0f)]
    private float damping = 7f;

    [SerializeField, Min(0f)]
    private float touchImpulse = 160f;

    [SerializeField, Range(1f, 45f)]
    private float maxAngle = 18f;

    private readonly HashSet<Collider2D> playerContacts =
        new HashSet<Collider2D>();

    private Quaternion originalRotation;

    private float angle;
    private float angularVelocity;
    private bool initialized;

    private void Awake()
    {
        if (visualPivot == null ||
            visualPivot == transform ||
            !visualPivot.IsChildOf(transform))
        {
            Debug.LogError(
                "FlagTouchJelly: Assign a child visual pivot.",
                this
            );

            enabled = false;
            return;
        }

        originalRotation = visualPivot.localRotation;
        initialized = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled || !initialized)
        {
            return;
        }

        PlayerMovement player =
            other.GetComponentInParent<PlayerMovement>();

        if (player == null)
        {
            return;
        }

        // Remove contacts whose colliders were disabled or destroyed.
        playerContacts.RemoveWhere(
            contact => contact == null ||
                       !contact.enabled ||
                       !contact.gameObject.activeInHierarchy
        );

        bool alreadyTouching = playerContacts.Count > 0;

        if (!playerContacts.Add(other) || alreadyTouching)
        {
            return;
        }

        // Lean away from the player's approach side.
        float direction =
            player.transform.position.x <= visualPivot.position.x
                ? -1f
                : 1f;

        angularVelocity += direction * touchImpulse;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        playerContacts.Remove(other);
    }

    private void LateUpdate()
    {
        if (!initialized || visualPivot == null)
        {
            return;
        }

        float deltaTime = Mathf.Min(Time.deltaTime, 0.1f);

        if (deltaTime <= 0f)
        {
            return;
        }

        // Integrate in small steps to keep the spring stable.
        int steps = Mathf.CeilToInt(deltaTime / 0.005f);
        float stepTime = deltaTime / steps;

        for (int i = 0; i < steps; i++)
        {
            angularVelocity +=
                -angle * springStrength * stepTime;

            angularVelocity *= Mathf.Exp(
                -damping * stepTime
            );

            angle += angularVelocity * stepTime;

            if (Mathf.Abs(angle) > maxAngle)
            {
                angle = Mathf.Clamp(
                    angle,
                    -maxAngle,
                    maxAngle
                );

                if (angle * angularVelocity > 0f)
                {
                    angularVelocity = 0f;
                }
            }
        }

        if (Mathf.Abs(angle) < 0.01f &&
            Mathf.Abs(angularVelocity) < 0.05f)
        {
            angle = 0f;
            angularVelocity = 0f;
        }

        // Rotate only the visual child, leaving the trigger unchanged.
        visualPivot.localRotation =
            originalRotation *
            Quaternion.Euler(0f, 0f, angle);
    }

    private void OnDisable()
    {
        playerContacts.Clear();

        angle = 0f;
        angularVelocity = 0f;

        if (initialized && visualPivot != null)
        {
            visualPivot.localRotation = originalRotation;
        }
    }
}