using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class DeathZone : MonoBehaviour
{
    private SceneRestartController restartController;

    private void Reset()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryKillPlayer(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryKillPlayer(other);
    }

    private void TryKillPlayer(Collider2D other)
    {
        // Ignore contacts during an existing restart transition.
        if (SceneRestartController.IsTransitioning)
        {
            return;
        }

        PlayerMovement player =
            other.GetComponentInParent<PlayerMovement>();

        if (player == null)
        {
            return;
        }

        // Resolve the scene controller at runtime for prefab reuse.
        if (restartController == null)
        {
            restartController =
                FindFirstObjectByType<SceneRestartController>();
        }

        if (restartController == null)
        {
            Debug.LogError(
                "DeathZone: No active SceneRestartController was found.",
                this
            );

            return;
        }

        restartController.RestartCurrentScene();
    }
}