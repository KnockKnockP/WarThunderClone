using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace WarThunderClone
{
    internal sealed class MapBoundsFog : MonoBehaviour
    {
        private static readonly int BoundsId = Shader.PropertyToID("_MapFogBounds"),
                                    ParamsId = Shader.PropertyToID("_MapFogParams"),
                                    Params2Id = Shader.PropertyToID("_MapFogParams2"),
                                    ColorId = Shader.PropertyToID("_MapFogColor");

        [Header("Dependencies"), SerializeField] private Shader shader = null;

        private Material _material;
        private FogPass _pass;
        private Vector4 _bounds;

        private void OnEnable()
        {
            if (shader == null)
                return;

            _material = CoreUtils.CreateEngineMaterial(shader);
            
            const float fadeWidth = 25000f,
                        heightFalloff = 4000f,
                        wallHeight = 6000f,
                        edgeDensity = 0.0003f;
            _material.SetVector(ParamsId,
                                new Vector4(fadeWidth,
                                            edgeDensity,
                                            heightFalloff,
                                            wallHeight));
            
            const float skyDistance = 400000f, sunScatter = 0.35f;
            _material.SetVector(Params2Id,
                                new Vector4(skyDistance,
                                            sunScatter,
                                            0f,
                                            0f));
            _material.SetColor(ColorId,
                               new Color(0.74f,
                                         0.79f,
                                         0.86f,
                                         1f));

            _pass = new FogPass(_material);
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            CoreUtils.Destroy(_material);
            _material = null;
            _pass = null;
        }
        
        private void RefreshBounds()
        {
            Terrain[] terrains = Terrain.activeTerrains;
            if (terrains.Length == 0)
                return;

            Vector2 min = new(float.MaxValue,
                              float.MaxValue), max = new(float.MinValue,
                                                         float.MinValue);
            foreach (Terrain terrain in terrains)
            {
                if (terrain.terrainData == null)
                    continue;

                Vector3 position = terrain.GetPosition(),
                        size = terrain.terrainData.size;
                min = Vector2.Min(min, new Vector2(position.x, position.z));
                max = Vector2.Max(max, new Vector2(position.x + size.x, position.z + size.z));
            }

            Vector2 center = (min + max) * 0.5f, halfSize = (max - min) * 0.5f;
            _bounds = new Vector4(center.x,
                                  center.y,
                                  halfSize.x,
                                  halfSize.y);
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (_material == null ||
                !Application.isPlaying ||
                camera.cameraType != CameraType.Game)
                return;

            UniversalAdditionalCameraData cameraData = camera.GetUniversalAdditionalCameraData();
            ScriptableRenderer renderer = cameraData.scriptableRenderer;
            if (renderer == null || cameraData.renderType != CameraRenderType.Base)
                return;
            
            RefreshBounds();
            if (_bounds.z <= 0f)
                return;

            _material.SetVector(BoundsId,
                                _bounds);
            renderer.EnqueuePass(_pass);
        }

        private sealed class FogPass : ScriptableRenderPass
        {
            private sealed class PassData
            {
                internal Material Material;
            }

            private readonly Material _material;

            internal FogPass(Material material)
            {
                _material = material;
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                UniversalResourceData resources = frameData.Get<UniversalResourceData>();
                if (!resources.cameraDepthTexture.IsValid())
                    return;

                using IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("Map Bounds Fog", out PassData passData);
                passData.Material = _material;
                builder.SetRenderAttachment(resources.activeColorTexture,
                                            0,
                                            AccessFlags.ReadWrite);
                builder.UseTexture(resources.cameraDepthTexture);
                builder.UseAllGlobalTextures(true);
                builder.SetRenderFunc(static (PassData data, RasterGraphContext graphContext) =>
                                          graphContext.cmd.DrawProcedural(Matrix4x4.identity,
                                                                          data.Material,
                                                                          0,
                                                                          MeshTopology.Triangles,
                                                                          3,
                                                                          1));
            }
        }
    }
}