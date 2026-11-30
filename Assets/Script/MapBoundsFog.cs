using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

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
        private MapBoundsFogPass _pass;
        private Vector4 _bounds;

        //AI
        private void OnEnable()
        {
            if (shader == null)
                return;

            _material = CoreUtils.CreateEngineMaterial(shader);
            _material.SetVector(BoundsId, _bounds);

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

            _pass = new MapBoundsFogPass(_material);
            CustomPassVolume.RegisterGlobalCustomPass(CustomPassInjectionPoint.BeforePostProcess, _pass);
        }

        //AI
        private void Start()
        {
            CacheBounds();
            if (_material != null)
                _material.SetVector(BoundsId, _bounds);
        }

        //AI
        private void OnDisable()
        {
            if (_pass != null)
                CustomPassVolume.UnregisterGlobalCustomPass(_pass);
            CoreUtils.Destroy(_material);
            _material = null;
            _pass = null;
        }

        //AI
        private void CacheBounds()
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

            if (min.x == float.MaxValue)
                return;

            Vector2 center = (min + max) * 0.5f, halfSize = (max - min) * 0.5f;
            _bounds = new Vector4(center.x,
                                  center.y,
                                  halfSize.x,
                                  halfSize.y);
        }
    }
}