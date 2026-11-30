using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace WarThunderClone
{
    internal sealed class MapBoundsFogPass : CustomPass
    {
        private static readonly int BoundsId = Shader.PropertyToID("_MapFogBounds"),
                                    SunDirectionId = Shader.PropertyToID("_MapFogSunDirection"),
                                    SunColorId = Shader.PropertyToID("_MapFogSunColor");

        private readonly Material _material;
        protected override bool executeInSceneView => false;

        //AI
        internal MapBoundsFogPass(Material material)
        {
            _material = material;
            name = "Map Bounds Fog";
            targetColorBuffer = TargetBuffer.Camera;
            targetDepthBuffer = TargetBuffer.None;
        }

        //AI
        protected override void Execute(CustomPassContext context)
        {
            if (!Application.isPlaying ||
                context.hdCamera.camera.cameraType != CameraType.Game ||
                _material == null ||
                _material.GetVector(BoundsId).z <= 0f)
                return;

            Light sun = RenderSettings.sun;
            _material.SetVector(SunDirectionId, sun != null ? -sun.transform.forward : Vector3.up);
            _material.SetColor(SunColorId, sun != null ? sun.color : Color.white);
            CoreUtils.DrawFullScreen(context.cmd, _material);
        }
    }
}