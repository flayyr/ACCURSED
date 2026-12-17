using UnityEngine;
using FMODUnity;

public class FMODEvents : MonoBehaviour
{

    //music & ambience
    [field: Header("Start Music")]
    [field: SerializeField] public EventReference startMenuMusic { get; private set; }
    [field: Header("Altar Ambience")]
    [field: SerializeField] public EventReference altarAmbience { get; private set; }
    [field: Header("Vita Ambience")]
    [field: SerializeField] public EventReference vitaAmbience { get; private set; }

    //demo sfx
    [field: Header("parry sfx TEMP")]
    [field: SerializeField] public EventReference parryTempSFX { get; private set; }
    [field: Header("attack miss sfx TEMP")]
    [field: SerializeField] public EventReference attackTempMissSFX { get; private set; }
    [field: Header("attack hit wood sfx TEMP")]
    [field: SerializeField] public EventReference attackWoodTempSFX { get; private set; }
    [field: Header("attack hit enemy sfx TEMP")]
    [field: SerializeField] public EventReference attackTempEnemyHitSFX { get; private set; }
    [field: Header("enemy attack miss sfx TEMP")]
    [field: SerializeField] public EventReference enemyTempMissSFX { get; private set; }
    [field: Header("enemy attack hit sfx TEMP")]
    [field: SerializeField] public EventReference enemyTempHitSFX { get; private set; }


    //walking sfx
    [field: Header("tall grass walk sfx")]
    [field: SerializeField] public EventReference tallGrassWalkSFX { get; private set; }
    [field: Header("foliage walk sfx")]
    [field: SerializeField] public EventReference foliageWalkSFX { get; private set; }
    [field: Header("water walk sfx")]
    [field: SerializeField] public EventReference waterWalkSFX { get; private set; }
    [field: Header("better water walk sfx")]
    [field: SerializeField] public EventReference betterWaterWalkSFX { get; private set; }
    [field: Header("dirt walk sfx")]
    [field: SerializeField] public EventReference dirtWalkSFX { get; private set; }
    [field: Header("grass walk sfx")]
    [field: SerializeField] public EventReference grassWalkSFX { get; private set; }
    [field: Header("leaves walk sfx")]
    [field: SerializeField] public EventReference leavesWalkSFX { get; private set; }
    [field: Header("sand walk sfx")]
    [field: SerializeField] public EventReference sandWalkSFX { get; private set; }
    [field: Header("stone walk sfx")]
    [field: SerializeField] public EventReference stoneWalkSFX { get; private set; }
    [field: Header("snow walk sfx")]
    [field: SerializeField] public EventReference snowWalkSFX { get; private set; }
    [field: Header("wood walk sfx")]
    [field: SerializeField] public EventReference woodWalkSFX { get; private set; }

    public static FMODEvents instance { get; private set; }

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
        else
        {
            //Debug.LogError("more than one FMOD events instance in scene");
            Destroy(gameObject);
        }

        DontDestroyOnLoad(gameObject);

    }

}
