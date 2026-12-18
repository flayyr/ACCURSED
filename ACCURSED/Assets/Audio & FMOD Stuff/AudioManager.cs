using FMOD;
using FMOD.Studio;
using FMODUnity;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Timeline.AnimationPlayableAsset;

[DefaultExecutionOrder(10)]
public class AudioManager : MonoBehaviour
{
    private List<EventInstance> eventInstances;
    private List<StudioEventEmitter> eventEmitters;
    public static AudioManager instance { get; private set; }

    private EventInstance ambienceEventInstance;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            //Debug.LogError("more than one FMOD events instance in scene");
            Destroy(gameObject);
        }

        //DontDestroyOnLoad(gameObject);

        eventInstances = new List<EventInstance>();
        eventEmitters = new List<StudioEventEmitter>();

        sceneMusic();

    }

    private void Start()
    {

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
        //Debug.Log("Loaded scene: " + scene.name);
        /*
        UnityEngine.Debug.Log("running");
        Cleanup();

        if (SceneManager.GetActiveScene().name == "StartMenu")
        {
            InitializeAmbience(FMODEvents.instance.startMenuMusic);
        }
        if (SceneManager.GetActiveScene().name == "AltarInterior")
        {
            InitializeAmbience(FMODEvents.instance.altarAmbience);
        }
        if (SceneManager.GetActiveScene().name == "Vita" || SceneManager.GetActiveScene().name == "VitaCliff" || SceneManager.GetActiveScene().name == "VitaSouth")
        {
            InitializeAmbience(FMODEvents.instance.vitaAmbience);
        }
        */

        //Cleanup();
        //sceneMusic();
    }
    

    public void sceneMusic()
    {
        if ((SceneManager.GetActiveScene().name == "StartMenu"))
        {
            //if(ambienceEventInstance)
            InitializeAmbience(FMODEvents.instance.startMenuMusic);
        }
        if (SceneManager.GetActiveScene().name == "AltarInterior")
        {
            InitializeAmbience(FMODEvents.instance.altarAmbience);
        }
        if (SceneManager.GetActiveScene().name == "Vita" || SceneManager.GetActiveScene().name == "VitaCliff" || SceneManager.GetActiveScene().name == "VitaSouth")
        {
            InitializeAmbience(FMODEvents.instance.vitaAmbience);
        }
    }

    private void InitializeAmbience(EventReference ambienceEventReference)
    {
        ambienceEventInstance.getPlaybackState(out PLAYBACK_STATE state);
        if (state != PLAYBACK_STATE.PLAYING)
        {
            ambienceEventInstance = CreateEventInstance(ambienceEventReference);
            UnityEngine.Debug.Log(ambienceEventReference);
            ambienceEventInstance.start();
        }
    }

    public void PlayOneShot(EventReference sound, Vector3 worldPos)
    {
        RuntimeManager.PlayOneShot(sound, worldPos);
    }

    public EventInstance CreateEventInstance(EventReference eventReference)
    {
        EventInstance eventinstance = RuntimeManager.CreateInstance(eventReference);
        eventInstances.Add(eventinstance);
        //UnityEngine.Debug.Log(eventinstance);
        return eventinstance;
    }

    public static void StopAllEvents(FMOD.Studio.STOP_MODE stopMode = FMOD.Studio.STOP_MODE.ALLOWFADEOUT)
    {
        Bus masterBus = RuntimeManager.GetBus("bus:/");
        masterBus.stopAllEvents(stopMode);
        UnityEngine.Debug.Log("stopped");
    }

    public void Cleanup()
    {
        //UnityEngine.Debug.Log("cleaning");

        foreach (EventInstance eventInstance in eventInstances)
        {
            UnityEngine.Debug.Log("cleaning");
            eventInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            //ambienceEventInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            //eventInstance.release();
        }
    }

    private void OnApplicationQuit()
    {

        UnityEngine.Debug.Log("dead");
        /*
        foreach (EventInstance eventInstance in eventInstances)
        {
            //eventInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            eventInstance.release();
        }
        */
    }

    private void OnDestroy()
    {
        //Cleanup();
        //UnityEngine.Debug.Log("dead");
    }

}
