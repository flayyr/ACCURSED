using FMOD.Studio;
using FMODUnity;
using SaintsField.Playa;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.U2D.Animation;

public class CharacterAnimatorNew : MonoBehaviour
{
    // Actions invoked to be used by other scripts
    public Action OnActionFinished;
    public Action OnDodgeCancellable;

    private CharacterData cData;

    [LayoutStart("Library Management", ELayout.FoldoutBox)]
    [SerializeField] SpriteLibrary[] spriteLibraries;
    [SerializeField] private int directionIndex = 2; //0=up, 1=right, 2=down, 3=left
    [SerializeField] private List<SpriteLibraryAsset> libraryAssets = new List<SpriteLibraryAsset>();

    [LayoutStart("Visual Effects", ELayout.FoldoutBox)]
    [SerializeField] VFXSpawner vfxSpawner;

    [LayoutStart(".Foot Steps", ELayout.FoldoutBox)]
    [Tooltip("All footstep particles created are pooled under this")]
    [SerializeField] Transform footstepVFXParent;
    [Tooltip("Maps tiles to footstep VFX and SFX")]
    [SerializeField] TileSurfaceDataBaseSO tileSurfaceDataBase;
    [Tooltip("Played when no prefab surface or mapped tile is under the feet")]
    [SerializeField] ParticleSystem defaultFootstepVFX;
    [Tooltip("Layers holding SurfaceData prefab colliders. Tiles are read directly from the tilemaps and don't need colliders")]
    [SerializeField] LayerMask surfaceLayers;
    [Tooltip("Dictionary holding the references to the particle system instances (prefab-instance) for quick finding")]
    [SerializeField] readonly Dictionary<ParticleSystem, ParticleSystem> footstepVFXPool = new Dictionary<ParticleSystem, ParticleSystem>();

    [Tooltip("FMOD event played when the ground under the feet has no footstep SFX of its own. Must be a one-shot event (no loop region)")]
    [SerializeField] EventReference defaultFootstepSFX;
    // Footstep events already stepped on. Their audio is kept in memory until this character is destroyed
    private readonly Dictionary<FMOD.GUID, EventDescription> loadedFootstepSFX = new Dictionary<FMOD.GUID, EventDescription>();

    Animator anim;
    ActionSO currentAction;//set by CharacterManager when an action starts, used for VFX

    void Start() {
        anim = GetComponent<Animator>();
        if (vfxSpawner == null)
            vfxSpawner = GetComponentInChildren<VFXSpawner>();
        cData = GetComponent<CharacterData>();
    }

    private void Update() {
        directionIndex = dirToIndex(cData.facingDirection);
        SetSpriteLibraries(directionIndex);
        SetMoveState((int)cData.movementState);
    }

    private int dirToIndex(Vector2 dir) {
        if (dir == Vector2.up) {return 0;} 
        else if (dir == Vector2.right) {return 1;} 
        else if (dir == Vector2.down) {return 2;} 
        else if (dir == Vector2.left) {return 3;} 
        else {return -1;}
    }

    void SetSpriteLibraries(int index) {
        //For characters with multiple sprites, the library assets lists are split in chunks of 8, assigning each spriteLibrary sequentially
        for (int i = 0; i < spriteLibraries.Length; i++) {
            spriteLibraries[i].spriteLibraryAsset = libraryAssets[index + i * 4];
        }
    }

    public void SetAnimationState(string stateName) {
        anim.Play(stateName);
    }



    //Called by animation event when an action animation finishes.
    public void OnActionAnimationFinish() {
        //invokes function in CharacterManager
        OnActionFinished?.Invoke();
    }
    public void OnMakeActionCancellable() {
        //invokes function in CharacterManager
        OnDodgeCancellable?.Invoke();
    }
    //Called by animation event, spawns the current actionSO's windFeedback
    public void WindVFX() {
        vfxSpawner.SpawnWindVFX(currentAction);
    }
    //Called by animation event, spawns the current actionSO's attackFeedback
    public void AttackVFX() {
        vfxSpawner.SpawnAttackVFX(currentAction);
    }

    public void OnActionEventCall0() {
        cData.CallActionEvent(0);
    }
    public void OnActionEventCall1() {
        cData.CallActionEvent(1);
    }
    public void OnActionEventCall2() {
        cData.CallActionEvent(2);
    }

    public void PlayActionSFX0() {
        cData.PlayActionSFX(0);
    }
    public void PlayActionSFX1() {
        cData.PlayActionSFX(1);
    }
    public void PlayActionSFX2() {
        cData.PlayActionSFX(2);
    }

    #region Set Animator Properties

    public void SetWind(bool wind) {
        anim.SetBool("Winding", wind);
    }

    public void SetStunned(bool stunned) {
        anim.SetBool("Stunned", stunned);
        anim.SetTrigger("StunTrigger");
    }

    public void SetStagger(bool stagger) {
        anim.SetBool("Stagger", stagger);
        anim.SetTrigger("StaggerTrigger");
    }

    public void SetDead(bool dead) {
        anim.SetBool("Dead", dead);
    }

    public void SetResting(bool resting) {
        if (resting) {
            anim.SetTrigger("StartRest");
        } else {
            anim.SetTrigger("EndRest");
        }
    }

    public void SetDashing() {
        anim.SetTrigger("Dashing");
    }

    public void SetMoveState(int moveState) {
        anim.SetInteger("MoveState", moveState);
    }

    public int Direction => directionIndex;

    #endregion

    #region Foot Steps
    /// <summary>
    /// Called from animator
    /// plays a shot of the footstep particles and sound (changes depending on the ground we are on)
    /// </summary>
    public void Footstep() {
        FindFootstepEffects(transform.position, out ParticleSystem vfxPrefab, out EventReference sfx); // pivot is at the feet

        if (vfxPrefab != null) PlayFootstepVFX(vfxPrefab);
        if (!sfx.IsNull) PlayFootstepSFX(sfx);
    }

    // On a prefab surface, only prefab effects are used. Otherwise tiles are checked, then the defaults.
    // VFX and SFX are filled in separately, so a tile missing one of them takes it from the tile below
    // (same for overlapping prefabs, which only fill in from each other).
    private void FindFootstepEffects(Vector2 footPos, out ParticleSystem vfx, out EventReference sfx) {
        vfx = null;
        sfx = default;

        // Sorted lowest z first, so the top surface wins. Goes through every hit because
        // the character's own colliders can be at the feet too
        Collider2D[] hits = Physics2D.OverlapPointAll(footPos, surfaceLayers);

        bool onPrefab = false;
        foreach (Collider2D hit in hits) {
            SurfaceData surface = hit.GetComponentInParent<SurfaceData>();
            if (surface == null) continue;

            onPrefab = true;
            if (vfx == null) vfx = surface.FootstepVFX;
            if (sfx.IsNull) sfx = surface.FootstepSFX;
        }

        // A prefab surface fully overrides the tiles and defaults, even if it has no VFX or SFX of its own
        if (onPrefab) return;

        if (tileSurfaceDataBase != null) {
            // Read straight from every tilemap in the scene, top-most drawn first (no tilemap colliders needed).
            // Tiles that aren't in the database (patches, decoration...) are skipped, so the ground below them is used
            foreach (Tilemap tilemap in FootstepTilemaps.Get()) {
                if (vfx != null && !sfx.IsNull) break; // both found
                if (tilemap == null || !tilemap.isActiveAndEnabled) continue;
                if (!tilemap.TryGetComponent(out TilemapRenderer tilemapRenderer) || !tilemapRenderer.enabled) continue; // collider-only/hidden tilemaps

                Vector3Int cell = tilemap.WorldToCell(footPos);
                cell.z = 0; // ignore the tilemap's z offset
                if (!tileSurfaceDataBase.TryGetSurface(tilemap.GetTile(cell), out TileSurfaceDataBaseSO.SurfaceEntry tileSurface)) continue;

                if (vfx == null) vfx = tileSurface.footstepVFX;
                if (sfx.IsNull) sfx = tileSurface.footstepSFX;
            }
        }

        if (vfx == null) vfx = defaultFootstepVFX;
        if (sfx.IsNull) sfx = defaultFootstepSFX;
    }

    private void PlayFootstepVFX(ParticleSystem prefab) {
        ParticleSystem vfx = GetPooledFootstepVFX(prefab);
        vfx.transform.position = transform.position;

        // StopEmitting keeps the last step's particles alive (world space), Play restarts the burst
        vfx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        vfx.Play(true);
    }

    // FMOD terms: an EventReference is the ID picked in the inspector, an EventDescription is the loaded event
    // (like a prefab), and an EventInstance is one playing copy of it (like an instantiated prefab).
    private void PlayFootstepSFX(EventReference sfx) {
        if (!loadedFootstepSFX.TryGetValue(sfx.Guid, out EventDescription description)) {
            try {
                description = RuntimeManager.GetEventDescription(sfx);
            } catch (EventNotFoundException) {
                Debug.LogWarning($"Footstep event {sfx} was not found. Is its bank built and loaded?", this);
                return;
            }

            // First step on this surface: keep the audio in memory. Otherwise FMOD unloads it
            // each time the last instance ends, and has to load it from disk again on the next step
            description.loadSampleData();
            loadedFootstepSFX[sfx.Guid] = description;

            if (!IsOneShot(description))
                Debug.LogWarning($"Footstep event {sfx} loops, so it won't be played. Delete its loop region in FMOD Studio and rebuild the banks", this);
        }

        // A looping event would never end, and every step would add another one on top
        if (!IsOneShot(description)) return;

        // Creates an instance, starts it, and releases it. FMOD frees a released instance only once it finishes playing
        RuntimeManager.PlayOneShot(sfx, transform.position);
    }

    private static bool IsOneShot(EventDescription description) {
        description.isOneshot(out bool oneShot);
        return oneShot;
    }

    // Balances the loadSampleData calls. FMOD counts them, so other characters using the same sounds are unaffected
    private void OnDestroy() {
        foreach (EventDescription description in loadedFootstepSFX.Values)
            if (description.isValid()) description.unloadSampleData();
        loadedFootstepSFX.Clear();
    }

    // One instance per VFX prefab, created the first time that surface is stepped on, then reused
    private ParticleSystem GetPooledFootstepVFX(ParticleSystem prefab) {
        if (footstepVFXPool.TryGetValue(prefab, out ParticleSystem instance) && instance != null)
            return instance;

        instance = Instantiate(prefab, transform.position, prefab.transform.rotation, footstepVFXParent);

        foreach (ParticleSystem ps in instance.GetComponentsInChildren<ParticleSystem>(true)) {
            ParticleSystem.MainModule main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World; // particles stay where they were emitted
            main.stopAction = ParticleSystemStopAction.None;            // a Destroy stop action would break the pool
        }

        footstepVFXPool[prefab] = instance;
        return instance;
    }
    #endregion
}
