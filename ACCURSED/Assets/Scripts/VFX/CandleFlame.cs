using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
public class CandleFlame : MonoBehaviour
{
    [SerializeField] SpriteRenderer sortAgainst;
    [SerializeField] int sortOrderOffset = 1;
    [SerializeField, Range(0f, 0.5f)] float sizeVariation = 0.12f;
    [SerializeField] bool randomSeed = true;
    [SerializeField] float seed;
    [SerializeField, HideInInspector] bool mirrored;

    static readonly int SeedId = Shader.PropertyToID("_Seed");

    SpriteRenderer flameRenderer;
    MaterialPropertyBlock block;

    void OnEnable()
    {
        flameRenderer = GetComponent<SpriteRenderer>();
        if (sortAgainst == null) sortAgainst = FindParentRenderer();
        ApplySeed();
        SyncSorting();
    }

    void Start()
    {
        if (!Application.isPlaying || sizeVariation <= 0f) return;
        float scale = 1f + (Hash01(ResolvedSeed() * 3.17f) * 2f - 1f) * sizeVariation;
        transform.localScale *= scale;
    }

    void LateUpdate()
    {
        SyncSorting();
        SyncMirror();
    }

    void OnValidate()
    {
        if (!isActiveAndEnabled) return;
        flameRenderer = GetComponent<SpriteRenderer>();
        ApplySeed();
    }

    void ApplySeed()
    {
        if (flameRenderer == null) return;
        block ??= new MaterialPropertyBlock();
        flameRenderer.GetPropertyBlock(block);
        block.SetFloat(SeedId, ResolvedSeed());
        flameRenderer.SetPropertyBlock(block);
    }

    void SyncSorting()
    {
        if (sortAgainst == null || flameRenderer == null) return;
        if (flameRenderer.sortingLayerID != sortAgainst.sortingLayerID) flameRenderer.sortingLayerID = sortAgainst.sortingLayerID;
        int order = sortAgainst.sortingOrder + sortOrderOffset;
        if (flameRenderer.sortingOrder != order) flameRenderer.sortingOrder = order;
    }

    void SyncMirror()
    {
        if (sortAgainst == null) return;
        bool flip = sortAgainst.flipX;
        if (flip == mirrored) return;
        Vector3 position = transform.localPosition;
        position.x = -position.x;
        transform.localPosition = position;
        mirrored = flip;
    }

    float ResolvedSeed()
    {
        if (!randomSeed) return seed;
        Vector3 p = transform.position;
        return Hash01(p.x * 12.9898f + p.y * 78.233f) * 100f;
    }

    SpriteRenderer FindParentRenderer()
    {
        Transform parent = transform.parent;
        while (parent != null)
        {
            if (parent.TryGetComponent(out SpriteRenderer found)) return found;
            parent = parent.parent;
        }
        return null;
    }

    static float Hash01(float n)
    {
        float s = Mathf.Sin(n) * 43758.5453f;
        return s - Mathf.Floor(s);
    }
}
