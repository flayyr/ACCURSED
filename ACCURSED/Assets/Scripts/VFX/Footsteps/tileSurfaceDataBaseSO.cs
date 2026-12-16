using FMODUnity;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Maps tiles (Tile, RuleTile, AnimatedTile... anything TileBase) to a footstep VFX prefab and a footstep FMOD event.
/// One entry per surface type, drag all its tiles in.
/// </summary>
[CreateAssetMenu(fileName = "TileSurfaceDataBase", menuName = "Scriptable Objects/Footsteps/Tile Surface Database")]
public class TileSurfaceDataBaseSO : ScriptableObject
{
    [Serializable]
    public class SurfaceEntry
    {
        public string name; // inspector label only (e.g. Grass, Sand)
        public ParticleSystem footstepVFX;
        [Tooltip("FMOD event played on every step here. Must be a one-shot event (no loop region)")]
        public EventReference footstepSFX;
        public List<TileBase> tiles = new List<TileBase>();
    }

    [SerializeField] private List<SurfaceEntry> surfaces = new List<SurfaceEntry>();

    // Flattened tile -> surface map so each footstep is one lookup instead of looping every list
    private Dictionary<TileBase, SurfaceEntry> lookup;

    public bool TryGetSurface(TileBase tile, out SurfaceEntry surface)
    {
        surface = null;
        if (tile == null) return false;

        // Built once on first use
        if (lookup == null)
        {
            lookup = new Dictionary<TileBase, SurfaceEntry>();
            foreach (SurfaceEntry entry in surfaces)
                foreach (TileBase t in entry.tiles)
                    if (t != null) lookup[t] = entry;
        }

        return lookup.TryGetValue(tile, out surface);
    }

    public bool TryGetFootstepVFX(TileBase tile, out ParticleSystem vfx)
    {
        vfx = TryGetSurface(tile, out SurfaceEntry surface) ? surface.footstepVFX : null;
        return vfx != null;
    }

    // Rebuild after editing the asset in the inspector
    private void OnValidate() => lookup = null;
}
