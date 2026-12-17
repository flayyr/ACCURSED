using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class IllusionFieldVisual : MonoBehaviour
{
    [SerializeField] RadialField field;

    [Header("Pieces")]
    [SerializeField] bool useGravityWell = true;
    [SerializeField] bool useGrayscale = true;
    [Tooltip("Counterclockwise radial smear just outside the grayscale circle, with chromatic aberration at its outer edge.")]
    [SerializeField] bool useSmearBand = true;

    [Header("Debug")]
    [SerializeField] bool showMaxRadius = true;

    const float BaseMargin = 0.176f;

    static readonly int EdgeRadiusId = Shader.PropertyToID("_EdgeRadius");
    static readonly int RadiusId = Shader.PropertyToID("_Radius");
    static readonly int ActiveId = Shader.PropertyToID("_Active");
    static readonly int UseGravityId = Shader.PropertyToID("_UseGravity");
    static readonly int UseGrayscaleId = Shader.PropertyToID("_UseGrayscale");
    static readonly int UseChromaId = Shader.PropertyToID("_UseChroma");
    static readonly int SeedId = Shader.PropertyToID("_Seed");
    static readonly int ShowDebugId = Shader.PropertyToID("_ShowDebug");
    static readonly int RippleWidthId = Shader.PropertyToID("_RippleWidth");
    static readonly int BandWidthId = Shader.PropertyToID("_BandWidth");
    static readonly int SmearStreaksId = Shader.PropertyToID("_SmearStreaks");
    static readonly int WorldRadiusId = Shader.PropertyToID("_WorldRadius");
    static readonly int BandSoftnessId = Shader.PropertyToID("_BandSoftness");

    SpriteRenderer spriteRenderer;
    MaterialPropertyBlock block;
    RadialField.FieldState previousState = RadialField.FieldState.Idle;
    float seed;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        block = new MaterialPropertyBlock();
        if (field == null)
            field = GetComponentInParent<RadialField>();
    }

    void LateUpdate()
    {
        if (field == null)
            return;

        RadialField.FieldState state = field.State;
        if (state == RadialField.FieldState.Expanding && previousState != RadialField.FieldState.Expanding)
            seed = Random.Range(0f, 100f);
        previousState = state;

        float edge = ComputeEdgeRadius();
        float parentScale = transform.parent != null ? Mathf.Max(transform.parent.lossyScale.x, 1e-4f) : 1f;
        float scale = 2f * field.MaxRadius / edge / parentScale;
        transform.localScale = new Vector3(scale, scale, 1f);

        bool active = state != RadialField.FieldState.Idle;
        spriteRenderer.enabled = showMaxRadius || active;

        spriteRenderer.GetPropertyBlock(block);
        block.SetFloat(EdgeRadiusId, edge);
        block.SetFloat(RadiusId, field.Progress);
        block.SetFloat(ActiveId, active ? 1f : 0f);
        block.SetFloat(UseGravityId, useGravityWell ? 1f : 0f);
        block.SetFloat(UseGrayscaleId, useGrayscale ? 1f : 0f);
        block.SetFloat(UseChromaId, useSmearBand ? 1f : 0f);
        block.SetFloat(WorldRadiusId, field.MaxRadius);
        block.SetFloat(SeedId, seed);
        block.SetFloat(ShowDebugId, showMaxRadius ? 1f : 0f);
        spriteRenderer.SetPropertyBlock(block);
    }

    float ComputeEdgeRadius()
    {
        float margin = Mathf.Max(BaseMargin, 3f * GetMaterialFloat(RippleWidthId, 0.06f));
        if (useSmearBand)
        {
            float band = GetMaterialFloat(BandWidthId, 0.12f) * (1f + GetMaterialFloat(SmearStreaksId, 0.45f)) + GetMaterialFloat(BandSoftnessId, 0.04f);
            margin = Mathf.Max(margin, band + 0.05f);
        }
        return 1f / (1f + margin);
    }

    float GetMaterialFloat(int id, float fallback)
    {
        Material material = spriteRenderer.sharedMaterial;
        return material != null && material.HasProperty(id) ? material.GetFloat(id) : fallback;
    }
}
