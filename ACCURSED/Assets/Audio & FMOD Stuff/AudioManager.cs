using FMOD;
using FMOD.Studio;
using FMODUnity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Timeline.AnimationPlayableAsset;

public class AudioManager : MonoBehaviour
{
    private List<EventInstance> eventInstances;
    private List<StudioEventEmitter> eventEmitters;
    public static AudioManager instance { get; private set; }

    private EventInstance ambienceEventInstance;

    private Bus masterBus;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);

        eventInstances = new List<EventInstance>();
        eventEmitters = new List<StudioEventEmitter>();
    }

    void waitLoadBus()
    {
        if (RuntimeManager.HasBankLoaded("Master"))
        {
            masterBus = RuntimeManager.GetBus("bus:/");
        }
    }

    public IEnumerator GetBus()
    {
        // Wait until FMOD finishes loading Master and Master.strings banks
        while (!RuntimeManager.HaveAllBanksLoaded)
        {
            yield return null;
        }

        masterBus = RuntimeManager.GetBus("bus:/");
    }

    [System.Serializable]
    public class SceneTrack
    {
        public EventReference music;
        public List<string> scenes;
    }

    [Header("Which scenes play which track. Scenes not listed are silent.")]
    [SerializeField] private List<SceneTrack> sceneTracks = new List<SceneTrack>();
    private EventReference currentMusic;

    private void Start()
    {
        StartCoroutine(GetBus());
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (instance != this || mode != LoadSceneMode.Single) return;
        PlayMusicFor(scene.name);
    }

    private void PlayMusicFor(string sceneName)
    {
        SceneTrack track = sceneTracks.Find(t => t.scenes.Contains(sceneName));

        if (track == null) StopMusic();
        else PlayMusic(track.music);
    }

    // call this to switch music mid-scene (boss fights, cutscenes)
    public void PlayMusic(EventReference music)
    {
        if (music.IsNull)
        {
            StopMusic();
            return;
        }

        // same track already playing, so let it keep going
        if (IsMusicPlaying() && currentMusic.Guid.Equals(music.Guid)) return;

        StopMusic();
        currentMusic = music;
        ambienceEventInstance = RuntimeManager.CreateInstance(currentMusic);
        ambienceEventInstance.start();
    }

    // call this to go back to the scene's normal track
    public void ResumeSceneMusic()
    {
        PlayMusicFor(SceneManager.GetActiveScene().name);
    }

    private bool IsMusicPlaying()
    {
        if (!ambienceEventInstance.isValid()) return false;
        ambienceEventInstance.getPlaybackState(out PLAYBACK_STATE state);
        return state != PLAYBACK_STATE.STOPPED && state != PLAYBACK_STATE.STOPPING;
    }

    private void StopMusic()
    {
        if (!ambienceEventInstance.isValid()) return;
        ambienceEventInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        ambienceEventInstance.release();
        ambienceEventInstance.clearHandle();
    }

    public void PlayOneShot(EventReference sound, Vector3 worldPos)
    {
        RuntimeManager.PlayOneShot(sound, worldPos);
    }

    public EventInstance CreateEventInstance(EventReference eventReference)
    {
        EventInstance eventinstance = RuntimeManager.CreateInstance(eventReference);
        eventInstances.Add(eventinstance);
        return eventinstance;
    }

    public void Cleanup()
    {
        foreach (EventInstance eventInstance in eventInstances)
        {
            eventInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            eventInstance.release();
        }
    }

    private void OnApplicationQuit()
    {
        Cleanup();
    }
}