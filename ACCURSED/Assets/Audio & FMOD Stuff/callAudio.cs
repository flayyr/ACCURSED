using UnityEngine;
using FMOD.Studio;
using FMODUnity;

public class callAudio : MonoBehaviour
{
    //[SerializeField]
    private EventInstance musicToCall;
    [SerializeField]
    private string eventNameRef;

    public class AudioStuff
    {
        [SerializeField] private EventReference music;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //musicToCall = RuntimeManager.PathToEventReference(eventNameRef);
        musicToCall = AudioManager.instance.CreateEventInstance(FMODEvents.instance.vitaAmbience);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
