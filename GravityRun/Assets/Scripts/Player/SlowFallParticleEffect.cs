using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class SlowFallParticleEffect : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerMovement playerMovement;

    private ParticleSystem particles;

    private void Awake()
    {
        particles = GetComponent<ParticleSystem>();

        if (playerMovement == null)
        {
            playerMovement =
                GetComponentInParent<PlayerMovement>();
        }

        // Start with a clean, inactive particle system.
        particles.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );
    }

    private void LateUpdate()
    {
        bool shouldEmit =
            playerMovement != null &&
            playerMovement.isActiveAndEnabled &&
            !playerMovement.IsInputLocked &&
            playerMovement.IsSlowFalling;

        if (shouldEmit)
        {
            if (!particles.isEmitting)
            {
                particles.Play(true);
            }
        }
        else if (particles.isEmitting)
        {
            // Let existing particles finish naturally.
            particles.Stop(
                true,
                ParticleSystemStopBehavior.StopEmitting
            );
        }
    }

    private void OnDisable()
    {
        if (particles == null)
        {
            return;
        }

        particles.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );
    }
}