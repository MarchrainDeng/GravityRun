using UnityEngine;

[RequireComponent(typeof(AudioSource))]
[DisallowMultipleComponent]
public class BGMManager : MonoBehaviour
{
    public static BGMManager Instance { get; private set; }

    [Header("BGM Settings")]
    [SerializeField] private AudioClip bgmClip;

    [SerializeField, Range(0f, 1f)]
    private float volume = 0.4f;

    private AudioSource audioSource;

    private void Awake()
    {
        // Prevent duplicate BGM managers.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Keep the BGM playing across scenes.
        DontDestroyOnLoad(gameObject);

        audioSource = GetComponent<AudioSource>();

        // Configure the audio source.
        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.spatialBlend = 0f;
        audioSource.volume = volume;
        audioSource.clip = bgmClip;

        PlayBGM();
    }

    private void Update()
    {
        // Allow real-time volume adjustment.
        if (audioSource != null)
        {
            audioSource.volume = volume;
        }
    }

    public void PlayBGM()
    {
        if (audioSource == null)
        {
            return;
        }

        if (bgmClip == null)
        {
            Debug.LogWarning("BGM clip is not assigned.");
            return;
        }

        if (!audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    public void StopBGM()
    {
        if (audioSource != null)
        {
            audioSource.Stop();
        }
    }

    public void PauseBGM()
    {
        if (audioSource != null)
        {
            audioSource.Pause();
        }
    }

    public void ResumeBGM()
    {
        if (audioSource != null)
        {
            audioSource.UnPause();
        }
    }

    public void SetVolume(float newVolume)
    {
        volume = Mathf.Clamp01(newVolume);

        if (audioSource != null)
        {
            audioSource.volume = volume;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}