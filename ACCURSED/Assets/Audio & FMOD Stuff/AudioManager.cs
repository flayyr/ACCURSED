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
        ApplyVolume();
    }

    // each group matches one slider in Settings > Sound
    public enum VolumeGroup { Music, SoundEffects, Ambience, UI }

    [System.Serializable]
    public class SoundLevel
    {
        public string eventPath;
        public VolumeGroup group;
        [Range(-30f, 30f)] public float volumeDb;
    }

    [Header("Volume")]
    [Tooltip("Turns the whole game up or down. 0 = no change, -10 sounds about half as loud.")]
    [SerializeField, Range(-30f, 0f)] private float masterTrimDb = -6f;

    [Tooltip("One entry per FMOD sound: which slider controls it, and how much to turn it up or down.")]
    [SerializeField] private List<SoundLevel> soundLevels = new List<SoundLevel>
    {
        new SoundLevel { eventPath = "event:/Music/Altar Theme", group = VolumeGroup.Music, volumeDb = -8.5f },
        new SoundLevel { eventPath = "event:/Music/Title Theme", group = VolumeGroup.Music, volumeDb = -5.5f },
        new SoundLevel { eventPath = "event:/Music/Vita_Ambience_FINALdraft_11-26-26", group = VolumeGroup.Ambience, volumeDb = 0.0f },
        new SoundLevel { eventPath = "event:/Footsteps/Footsteps_betterWater", group = VolumeGroup.SoundEffects, volumeDb = -9.0f },
        new SoundLevel { eventPath = "event:/Footsteps/Footsteps_dirt", group = VolumeGroup.SoundEffects, volumeDb = -5.5f },
        new SoundLevel { eventPath = "event:/Footsteps/Footsteps_foliage", group = VolumeGroup.SoundEffects, volumeDb = 0.5f },
        new SoundLevel { eventPath = "event:/Footsteps/Footsteps_grass", group = VolumeGroup.SoundEffects, volumeDb = 28.0f },
        new SoundLevel { eventPath = "event:/Footsteps/Footsteps_leaves", group = VolumeGroup.SoundEffects, volumeDb = -3.0f },
        new SoundLevel { eventPath = "event:/Footsteps/Footsteps_sand", group = VolumeGroup.SoundEffects, volumeDb = 19.5f },
        new SoundLevel { eventPath = "event:/Footsteps/Footsteps_snow", group = VolumeGroup.SoundEffects, volumeDb = -1.0f },
        new SoundLevel { eventPath = "event:/Footsteps/Footsteps_stone", group = VolumeGroup.SoundEffects, volumeDb = 10.5f },
        new SoundLevel { eventPath = "event:/Footsteps/Footsteps_tallGrass", group = VolumeGroup.SoundEffects, volumeDb = 6.5f },
        new SoundLevel { eventPath = "event:/Footsteps/Footsteps_water", group = VolumeGroup.SoundEffects, volumeDb = -11.0f },
        new SoundLevel { eventPath = "event:/Footsteps/Footsteps_wood", group = VolumeGroup.SoundEffects, volumeDb = 4.0f },
        new SoundLevel { eventPath = "event:/Footsteps/SFX/Demo_Gust", group = VolumeGroup.SoundEffects, volumeDb = -5.5f },
        new SoundLevel { eventPath = "event:/Footsteps/SFX/Demo_HIT", group = VolumeGroup.SoundEffects, volumeDb = -1.0f },
        new SoundLevel { eventPath = "event:/Footsteps/SFX/Demo_MirrorAtk2", group = VolumeGroup.SoundEffects, volumeDb = -6.0f },
        new SoundLevel { eventPath = "event:/Footsteps/SFX/Demo_TP", group = VolumeGroup.SoundEffects, volumeDb = -4.5f },
        new SoundLevel { eventPath = "event:/Footsteps/SFX/Demo_attack", group = VolumeGroup.SoundEffects, volumeDb = 19.0f },
        new SoundLevel { eventPath = "event:/Footsteps/SFX/Demo_attack_wood", group = VolumeGroup.SoundEffects, volumeDb = 9.0f },
        new SoundLevel { eventPath = "event:/Footsteps/SFX/Demo_parry", group = VolumeGroup.SoundEffects, volumeDb = -3.0f },
        new SoundLevel { eventPath = "event:/Footsteps/SFX/Demo_shatter", group = VolumeGroup.SoundEffects, volumeDb = -5.0f },
        new SoundLevel { eventPath = "event:/Footsteps/SFX/Demo_shield", group = VolumeGroup.SoundEffects, volumeDb = -1.5f },
        new SoundLevel { eventPath = "event:/Footsteps/SFX/Demo_smallSummon", group = VolumeGroup.SoundEffects, volumeDb = -2.0f },
        new SoundLevel { eventPath = "event:/Footsteps/SFX/Demo_snowPush", group = VolumeGroup.SoundEffects, volumeDb = -5.5f },
        new SoundLevel { eventPath = "event:/Footsteps/SFX/Demo_sorcSummon", group = VolumeGroup.SoundEffects, volumeDb = -4.0f },
        new SoundLevel { eventPath = "event:/Footsteps/SFX/Demo_spike", group = VolumeGroup.SoundEffects, volumeDb = -3.0f },
        new SoundLevel { eventPath = "event:/Footsteps/SFX/Demo_summon", group = VolumeGroup.SoundEffects, volumeDb = -5.0f },
        new SoundLevel { eventPath = "event:/Footsteps/SFX/Demo_swoosh", group = VolumeGroup.SoundEffects, volumeDb = -1.0f },
    };

    private Dictionary<FMOD.GUID, SoundLevel> levelLookup;

    // sends the saved Settings sliders to whatever is playing now
    public void ApplyVolume()
    {
        if (masterBus.isValid())
            masterBus.setVolume(SliderToGain("MasterVolume") * DbToGain(masterTrimDb));

        if (ambienceEventInstance.isValid())
            ambienceEventInstance.setVolume(GetGain(currentMusic));
    }

    // the sound's own level times its group's slider
    private float GetGain(EventReference sound)
    {
        SoundLevel level = FindLevel(sound.Guid);
        if (level == null) return SliderToGain("SoundEffectsVolume");
        return DbToGain(level.volumeDb) * SliderToGain(level.group + "Volume");
    }

    private SoundLevel FindLevel(FMOD.GUID guid)
    {
        if (levelLookup == null)
        {
            levelLookup = new Dictionary<FMOD.GUID, SoundLevel>();
            foreach (SoundLevel level in soundLevels)
            {
                try
                {
                    levelLookup[RuntimeManager.PathToGUID(level.eventPath)] = level;
                }
                catch (EventNotFoundException)
                {
                    UnityEngine.Debug.LogWarning("[audio] no FMOD event called " + level.eventPath);
                }
            }
        }

        levelLookup.TryGetValue(guid, out SoundLevel found);
        return found;
    }

    private static float DbToGain(float db)
    {
        return Mathf.Pow(10f, db / 20f);
    }

    // slider 1 = 0 dB, 0.5 = -20 dB, 0 = silent
    private static float SliderToGain(string setting)
    {
        float slider = PlayerPrefs.GetFloat("SettingsSound_" + setting, 1f);
        return slider <= 0f ? 0f : DbToGain(Mathf.Lerp(-40f, 0f, slider));
    }

    // lets you hear Inspector changes to the music and master level while playing
    private void OnValidate()
    {
        if (!Application.isPlaying || instance != this) return;
        levelLookup = null;
        ApplyVolume();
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
        ApplyVolume();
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
        try
        {
            EventInstance eventInstance = RuntimeManager.CreateInstance(sound);
            eventInstance.set3DAttributes(worldPos.To3DAttributes());
            eventInstance.setVolume(GetGain(sound));
            eventInstance.start();
            eventInstance.release();
        }
        catch (EventNotFoundException)
        {
            UnityEngine.Debug.LogWarning("[audio] event not found: " + sound);
        }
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
