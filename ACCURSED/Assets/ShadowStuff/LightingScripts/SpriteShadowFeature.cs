using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

public class SpriteShadowFeature : ScriptableRendererFeature
{
    public Material shadowMaterial;
    ShadowPass pass;

    public override void Create()
    {
        pass = new ShadowPass();
        pass.renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
    {
        if (shadowMaterial == null) return;
        pass.material = shadowMaterial;
        renderer.EnqueuePass(pass);
    }

    class ShadowPass : ScriptableRenderPass
    {
        public Material material;
        static readonly int TexId = Shader.PropertyToID("_SpriteShadowTex");
        static readonly int PivotId = Shader.PropertyToID("_CasterPivot");

        class PassData { public Material material; }

        static readonly MaterialPropertyBlock block = new();

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            ShadowBatcher.Build();

            var color = frame.Get<UniversalResourceData>().activeColorTexture;
            var desc = color.GetDescriptor(graph);
            desc.name = "_SpriteShadowTex";
            desc.format = GraphicsFormat.R8G8B8A8_UNorm;
            desc.msaaSamples = MSAASamples.None;
            desc.clearBuffer = true;
            desc.clearColor = Color.white;
            TextureHandle target = graph.CreateTexture(desc);

            using var builder = graph.AddRasterRenderPass<PassData>("Sprite Shadows", out var data);
            data.material = material;
            builder.SetRenderAttachment(target, 0);
            builder.SetGlobalTextureAfterPass(target, TexId);
            builder.AllowGlobalStateModification(true);
            builder.AllowPassCulling(false);

            builder.SetRenderFunc(static (PassData d, RasterGraphContext ctx) =>
            {
                foreach (var pair in ShadowBatcher.Batches)
                {
                    if (pair.Value.verts.Count == 0) continue;
                    block.SetTexture("_MainTex", pair.Key);
                    ctx.cmd.DrawMesh(pair.Value.mesh, Matrix4x4.identity, d.material, 0, 0, block);
                }
            });
        }
    }
}