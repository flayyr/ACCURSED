using FMODUnity;
using UnityEngine;

/// <summary>
/// Put this on any walkable prefab (bridge, platform, puddle...) to give it its own footstep VFX and SFX.
/// The prefab needs a trigger Collider2D on one of CharacterAnimator's surfaceLayers
/// (the collider can be on this object or on a child).
/// Prefab surfaces are checked before tiles; if several overlap, the one closest to the camera (lowest z) wins.
/// (Tiles are read straight from the tilemaps via FootstepTilemaps, so tilemaps don't need colliders.)
/// </summary>
public class SurfaceData : MonoBehaviour
{
    [Tooltip("Particle system prefab played when a character steps here. Should be a non-looping burst.")]
    [SerializeField] private ParticleSystem footstepVFX;

    [Tooltip("FMOD event played on every step here. Must be a one-shot event (no loop region). Empty = use the ground below, then the character's default")]
    [SerializeField] private EventReference footstepSFX;

    public ParticleSystem FootstepVFX => footstepVFX;
    public EventReference FootstepSFX => footstepSFX;
}
