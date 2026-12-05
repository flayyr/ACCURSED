using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Shared list of every Tilemap in the loaded scenes, sorted so the one drawn on top comes first.
/// Footsteps read tiles straight from these (no colliders needed); tilemaps whose tile isn't in
/// TileSurfaceDataBaseSO (walls, decoration...) are simply skipped by the lookup.
/// Rebuilt automatically whenever a scene loads or unloads.
/// </summary>
public static class FootstepTilemaps
{
    static readonly List<Tilemap> tilemaps = new List<Tilemap>();
    static bool dirty = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init()
    {
        // Static state survives play sessions when domain reload is disabled, so reset here
        tilemaps.Clear();
        dirty = true;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => dirty = true;
    static void OnSceneUnloaded(Scene scene) => dirty = true;

    /// <summary>Call if tilemaps are spawned/enabled at runtime outside of a scene load.</summary>
    public static void MarkDirty() => dirty = true;

    public static IReadOnlyList<Tilemap> Get()
    {
        if (dirty) Rebuild();
        return tilemaps;
    }

    static void Rebuild()
    {
        dirty = false;
        tilemaps.Clear();
        tilemaps.AddRange(Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));

        // Top-most first: higher sorting layer, then higher order in layer. Tilemaps with no renderer go last.
        tilemaps.Sort((a, b) =>
        {
            a.TryGetComponent(out TilemapRenderer ra);
            b.TryGetComponent(out TilemapRenderer rb);
            if (ra == null || rb == null) return (ra == null).CompareTo(rb == null);

            int layer = SortingLayer.GetLayerValueFromID(rb.sortingLayerID).CompareTo(SortingLayer.GetLayerValueFromID(ra.sortingLayerID));
            return layer != 0 ? layer : rb.sortingOrder.CompareTo(ra.sortingOrder);
        });
    }
}
