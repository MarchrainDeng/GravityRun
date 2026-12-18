using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum SfxId
{
    Jump = 0,
    Land = 1,
    SlowFall = 2,
    EchoRecord = 3,
    EchoReturn = 4,
    PortalWarp = 5,
    KeyGet = 6,
    DoorLocked = 7,
    StageClear = 8,
    Transition = 9,
    UIHover = 10,
    UIClick = 11
}

[DisallowMultipleComponent]
public class GameSfx : MonoBehaviour
{
    [Serializable]
    private class SoundEntry
    {
        public SfxId id;
        public AudioClip clip;

        [Range(0f, 1f)]
        public float volume = 1f;
    }

    private const string ResourcePath = "GameSfx";

    private static GameSfx instance;
    private static bool missingPrefabReported;
    private static bool isQuitting;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;

    [Header("Sound Library")]
    [SerializeField] private SoundEntry[] sounds = Array.Empty<SoundEntry>();

    private readonly Dictionary<SfxId, SoundEntry> soundMap = new();
    private readonly Dictionary<SfxId, AudioSource> loopSources = new();
    private readonly HashSet<SfxId> missingSoundWarnings = new();

    private AudioSource oneShotSource;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        missingPrefabReported = false;
        isQuitting = false;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        oneShotSource = CreateSource(false);

        foreach (SoundEntry entry in sounds)
        {
            if (entry == null || entry.clip == null)
                continue;

            if (!soundMap.TryAdd(entry.id, entry))
                Debug.LogWarning($"Duplicate sound ID: {entry.id}", this);
        }

        SceneManager.activeSceneChanged += OnActiveSceneChanged;
    }

    private AudioSource CreateSource(bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        return source;
    }

    private static GameSfx GetPlayer()
    {
        if (instance != null || isQuitting)
            return instance;

        if (missingPrefabReported)
            return null;

        GameSfx prefab = Resources.Load<GameSfx>(ResourcePath);

        if (prefab == null)
        {
            missingPrefabReported = true;
            Debug.LogError(
                "GameSfx prefab not found. Create Assets/Resources/GameSfx.prefab " +
                "and attach GameSfx to its root."
            );
            return null;
        }

        Instantiate(prefab);
        return instance;
    }

    private bool TryGetSound(SfxId id, out SoundEntry entry)
    {
        if (soundMap.TryGetValue(id, out entry))
            return true;

        if (missingSoundWarnings.Add(id))
            Debug.LogWarning($"No audio clip assigned for: {id}", this);

        return false;
    }

    public static void Play(SfxId id)
    {
        GameSfx player = GetPlayer();

        if (player == null || !player.TryGetSound(id, out SoundEntry entry))
            return;

        player.oneShotSource.PlayOneShot(
            entry.clip,
            entry.volume * player.masterVolume
        );
    }

    public static void StartLoop(SfxId id)
    {
        GameSfx player = GetPlayer();

        if (player == null || !player.TryGetSound(id, out SoundEntry entry))
            return;

        if (!player.loopSources.TryGetValue(id, out AudioSource source))
        {
            source = player.CreateSource(true);
            player.loopSources.Add(id, source);
        }

        if (source.isPlaying)
            return;

        source.clip = entry.clip;
        source.volume = entry.volume * player.masterVolume;
        source.Play();
    }

    public static void StopLoop(SfxId id)
    {
        if (instance != null &&
            instance.loopSources.TryGetValue(id, out AudioSource source))
        {
            source.Stop();
        }
    }

    private void OnActiveSceneChanged(Scene previous, Scene next)
    {
        foreach (AudioSource source in loopSources.Values)
            source.Stop();
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
    }

    private void OnDestroy()
    {
        if (instance != this)
            return;

        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        instance = null;
    }
}