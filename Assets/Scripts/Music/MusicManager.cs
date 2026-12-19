using UnityEngine;
using System.Collections;
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using Unity.VisualScripting;
using Mono.Cecil;
using UnityEngine.SceneManagement;
using UnityEngine.Analytics;
using TMPro;


[AutoStaticsCleanup]
public partial class MusicManager : MonoBehaviour
{
    public static MusicManager instance;

    [Serializable]
    public class SfxEntry
    {
        public string id;
        public AudioClip[] clips;

        [Range(0f, 1f)] public float volume = 1f;
        [Range(0f, 0.5f)] public float pitchVarience = 0.005f;

        [NonSerialized] public int lastIndex = -1;
        [NonSerialized] public float lastPlayed = -999;
    }
    [Serializable]
    public class SceneMusic
    {
        public string sceneName;
        public AudioClip[] clips;
    }
    public List<SfxEntry> soundEffects = new();
    public List<SceneMusic> sceneMusic = new();
    public int SFXs = 8;
    private const string MusicVolKey = "MusicVolume";
    private const string SfxVolumeKey = "SfxVolume";
    private float musicFadeTime = 1.5f;
    private const float SfxCooldown = 0.04f;

    private float musicVolume = 0.8f;
    private float sfxVolume = 0.8f;

    private readonly Dictionary<string, SfxEntry> sfxLookup = new(StringComparer.OrdinalIgnoreCase);
    private AudioSource musicSource;
    private AudioSource[] sfxPool;
    private int sfxIndex;

    private AudioClip[] currentClips;
    private AudioClip[] pendingClips;

    private bool hasPending;
    private float fadeMul;
    private float fadeTarget;
    private int lastMusicIndex = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void BS() //Bootsrap, not bullshit
    {
        if (instance != null) return;
        var prefab = Resources.Load<MusicManager>("AudioManager");
        if (prefab != null) Instantiate(prefab);
    }
    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        foreach (var s in soundEffects)
            if (s != null && !string.IsNullOrEmpty(s.id)) sfxLookup[s.id] = s;
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.ignoreListenerPause = true;

        sfxPool = new AudioSource[Mathf.Max(1, SFXs)];
        for (int i = 0; i < sfxPool.Length; i++)
        {
            sfxPool[i] = gameObject.AddComponent<AudioSource>();
            sfxPool[i].playOnAwake = false;
        }
        musicVolume = PlayerPrefs.GetFloat(MusicVolKey, 0.8f);
        sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, 0.8f);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    void Start()
    {
        if (instance == this) ApplySceneMusic(SceneManager.GetActiveScene());
    }
    void OnDestroy()
    {
        if (instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        instance = null;
    }
    private static float Curve(float v) => v * v;

    public void SetMusicVolume(float v)
    {
        musicVolume = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(MusicVolKey, musicVolume);
        PlayerPrefs.Save();
    }
    public void SetSfxVolume(float v)
    {
        sfxVolume = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(SfxVolumeKey, sfxVolume);
        PlayerPrefs.Save();
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplySceneMusic(scene);
    }
    private void ApplySceneMusic(Scene scene)
    {
        foreach (var sm in sceneMusic)
        {
            if (sm.sceneName != scene.name) continue;
            SetMusic(sm.clips);
            return;
        }
    }
    public void SetMusic(AudioClip[] clips)
    {
        if (SameSet(currentClips, clips) && !hasPending) return;
        if (SameSet(currentClips, clips) && hasPending)
        {
            hasPending = false;
            fadeTarget = 1f;
            return;
        }
        pendingClips = clips;
        hasPending = true;
        fadeTarget = 0f;
    }
    private static bool SameSet(AudioClip[] a, AudioClip[] b)
    {
        bool aEmpty = a == null || a.Length == 0;
        bool bEmpty = b == null || b.Length == 0;
        if (aEmpty || bEmpty) return aEmpty && bEmpty;
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++)
            if (a[i] != b[i]) return false;

        return true;
    }
    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        fadeMul = Mathf.MoveTowards(fadeMul, fadeTarget, dt / Mathf.Max(0.001f, musicFadeTime));
        if (hasPending && fadeMul <= 0)
        {
            hasPending = false;
            currentClips = pendingClips;
            lastMusicIndex = -1;
            if (currentClips == null || currentClips.Length == 0)
            {
                musicSource.Stop();
                musicSource.clip = null;
            }
            else
            {
                PlayNextTrack();
                fadeTarget = 1f;
            }
        }
        musicSource.volume = fadeMul * Curve(musicVolume);

        if (!hasPending && currentClips != null && currentClips.Length > 1 && fadeTarget > 0f && !musicSource.isPlaying)
            PlayNextTrack();
    }
    private void PlayNextTrack()
    {
        if (currentClips.Length == 1)
        {
            musicSource.loop = true;
            musicSource.clip = currentClips[0];
        }
        else
        {
            int i;
            do { i = UnityEngine.Random.Range(0, currentClips.Length); }
            while (i == lastMusicIndex);
            lastMusicIndex = i;
            musicSource.loop = false;
            musicSource.clip = currentClips[i];
        }
        musicSource.Play();
    }
    public void PlaySfx(string id, float volumeScale = 1f, float pitchScale = 1f)
    {
        if (!sfxLookup.TryGetValue(id, out var e))
        {
            Debug.Log("Unknown sfx id");
            return;
        }
        if (e.clips == null || e.clips.Length == 0) return;

        float now = Time.unscaledTime;
        if (now - e.lastPlayed < SfxCooldown) return;
        e.lastPlayed = now;

        AudioClip clip;
        if (e.clips.Length == 1) clip = e.clips[0];
        else
        {
            int i;
            do { i = UnityEngine.Random.Range(0, e.clips.Length); }
            while (i == e.lastIndex);
            e.lastIndex = i;
            clip = e.clips[i];
        }
        var src = sfxPool[sfxIndex++ % sfxPool.Length];
        src.clip = clip;
        src.volume = e.volume * volumeScale * Curve(sfxVolume);
        src.pitch = pitchScale * (1f + UnityEngine.Random.Range(-e.pitchVarience, e.pitchVarience));
        src.Play();
    }
    public static void Sfx(string id)
    {
        if (instance != null) instance.PlaySfx(id);
    }
}