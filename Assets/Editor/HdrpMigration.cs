using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Rendering.HighDefinition;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace WarThunderClone.Editor
{
    [InitializeOnLoad]
    internal static class HdrpMigration
    {
        private const string PipelinePath = "Assets/Setting/HDRP_RPAsset.asset", ProfilePath = "Assets/Setting/HDRP_Daylight.asset";
        private static readonly List<string> Report = new();

        static HdrpMigration() => EditorApplication.update += PollCommand;

        private static void PollCommand()
        {
            const string commandPath = "Logs/hdrp-command.txt";
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(commandPath))
                return;

            string command = File.ReadAllText(commandPath).Trim();
            File.Delete(commandPath);
            try
            {
                if (command == "migrate")
                    Migrate();
                else if (command == "validate")
                    Validate();
                else if (command == "finalize")
                    FinalizeMigration();
                else if (command == "play")
                {
                    EditorSceneManager.OpenScene("Assets/Scene/Level.unity");
                    EditorApplication.isPlaying = true;
                }
                else if (command == "stop")
                    EditorApplication.isPlaying = false;
            }
            catch (Exception exception)
            {
                File.WriteAllText("Logs/HdrpMigrationFailure.txt", exception.ToString());
                Debug.LogException(exception);
            }
        }

        [MenuItem("Tools/HDRP/Migrate Project")]
        internal static void Migrate()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play mode before migrating.");

            Report.Clear();
            SceneSetup[] originalScenes = EditorSceneManager.GetSceneManagerSetup();
            EditorSceneManager.SaveOpenScenes();
            PlayerSettings.colorSpace = ColorSpace.Linear;
            HDRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            Type globalSettingsType = typeof(HDRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.HighDefinition.HDRenderPipelineGlobalSettings", true);
            globalSettingsType.GetMethod("Ensure", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { true });
            RenderPipelineSettings settings = pipeline.currentPlatformRenderPipelineSettings;
            settings.supportVolumetricClouds = true;
            settings.supportVolumetrics = true;
            settings.supportCustomPass = true;
            settings.supportRayTracing = false;
            pipeline.currentPlatformRenderPipelineSettings = settings;
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int originalQuality = QualitySettings.GetQualityLevel();
            for (int index = 0; index < QualitySettings.names.Length; ++index)
            {
                QualitySettings.SetQualityLevel(index, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(originalQuality, false);
            EditorUtility.SetDirty(pipeline);

            VolumeProfile profile = CreateProfile();
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
                    ConvertMaterial(AssetDatabase.LoadAssetAtPath<Material>(path));
            }

            Material terrainMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Setting/HDRP_Terrain.mat");
            if (terrainMaterial == null)
            {
                terrainMaterial = new Material(Shader.Find("HDRP/TerrainLit"));
                AssetDatabase.CreateAsset(terrainMaterial, "Assets/Setting/HDRP_Terrain.mat");
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (ConvertRoot(root, terrainMaterial))
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scene" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Scene scene = EditorSceneManager.OpenScene(path);
                foreach (GameObject root in scene.GetRootGameObjects())
                    ConvertRoot(root, terrainMaterial);

                Volume environment = Object.FindObjectsByType<Volume>().FirstOrDefault(volume => volume.name == "HDRP Environment");
                if (environment == null)
                    environment = new GameObject("HDRP Environment").AddComponent<Volume>();
                environment.isGlobal = true;
                environment.priority = 0f;
                environment.sharedProfile = profile;
                RenderSettings.sun = Object.FindObjectsByType<Light>().FirstOrDefault(light => light.type == LightType.Directional);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Report.Add("Converted scene: " + path);
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.RestoreSceneManagerSetup(originalScenes);
            File.WriteAllLines("Logs/HdrpMigration.txt", Report);
            Debug.Log("HDRP migration completed.");
        }

        private static VolumeProfile CreateProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile != null)
                return profile;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            VisualEnvironment environment = Add<VisualEnvironment>(profile);
            environment.skyType.Override((int)SkyType.PhysicallyBased);
            environment.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            Add<PhysicallyBasedSky>(profile);
            Exposure exposure = Add<Exposure>(profile);
            exposure.mode.Override(ExposureMode.Fixed);
            exposure.fixedExposure.Override(13f);
            UnityEngine.Rendering.HighDefinition.Tonemapping tonemapping = Add<UnityEngine.Rendering.HighDefinition.Tonemapping>(profile);
            tonemapping.mode.Override(UnityEngine.Rendering.HighDefinition.TonemappingMode.ACES);
            UnityEngine.Rendering.HighDefinition.Bloom bloom = Add<UnityEngine.Rendering.HighDefinition.Bloom>(profile);
            bloom.intensity.Override(0.15f);
            Fog fog = Add<Fog>(profile);
            fog.enabled.Override(true);
            fog.enableVolumetricFog.Override(true);
            fog.meanFreePath.Override(80000f);
            fog.baseHeight.Override(0f);
            fog.maximumHeight.Override(10000f);
            VolumetricClouds clouds = Add<VolumetricClouds>(profile);
            clouds.enable.Override(true);
            clouds.cloudPreset = VolumetricClouds.CloudPresets.Sparse;
            clouds.bottomAltitude.Override(3000f);
            clouds.altitudeRange.Override(2000f);
            clouds.temporalAccumulationFactor.Override(0.9f);
            clouds.ghostingReduction.Override(true);
            clouds.shadows.Override(true);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void FinalizeMigration()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Art" }))
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material.shader.name == "HDRP/Unlit")
                {
                    Color color = material.GetColor("_UnlitColor");
                    material.SetColor("_EmissiveColor", color);
                    material.SetColor("_UnlitColor", new Color(0f,
                                                              0f,
                                                              0f,
                                                              color.a));
                    CopyTexture(material, "_UnlitColorMap", material, "_EmissiveColorMap");
                }
                if (material.HasProperty("_EmissiveExposureWeight"))
                {
                    material.SetFloat("_EmissiveExposureWeight", 0f);
                    HDShaderUtils.ResetMaterialKeywords(material);
                    EditorUtility.SetDirty(material);
                }
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scene" }))
            {
                Scene scene = EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(guid));
                foreach (Volume volume in Object.FindObjectsByType<Volume>())
                    if (volume.sharedProfile != null && AssetDatabase.GetAssetPath(volume.sharedProfile) == "Assets/Setting/DefaultVolumeProfile.asset")
                        volume.sharedProfile = profile;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene("Assets/Scene/Level.unity");
            File.WriteAllText("Logs/HdrpFinalized.txt", "PASS scene volume profiles and exposure-independent emission.");
        }

        private static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T component = profile.Add<T>(true);
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static bool ConvertRoot(GameObject root, Material terrainMaterial)
        {
            bool changed = false;
            foreach (Camera camera in root.GetComponentsInChildren<Camera>(true))
            {
                UniversalAdditionalCameraData previous = camera.GetComponent<UniversalAdditionalCameraData>();
                LayerMask volumeMask = previous != null ? previous.volumeLayerMask : 1;
                if (previous != null)
                    Object.DestroyImmediate(previous, true);
                HDAdditionalCameraData data = camera.GetComponent<HDAdditionalCameraData>();
                if (data == null)
                    data = camera.gameObject.AddComponent<HDAdditionalCameraData>();
                data.volumeLayerMask = volumeMask;
                data.clearColorMode = camera.clearFlags == CameraClearFlags.Skybox ? HDAdditionalCameraData.ClearColorMode.Sky : HDAdditionalCameraData.ClearColorMode.Color;
                data.backgroundColorHDR = camera.backgroundColor;
                data.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
                changed = true;
            }

            foreach (Light light in root.GetComponentsInChildren<Light>(true))
            {
                UniversalAdditionalLightData previous = light.GetComponent<UniversalAdditionalLightData>();
                if (previous != null)
                    Object.DestroyImmediate(previous, true);
                if (light.GetComponent<HDAdditionalLightData>() == null)
                {
                    light.gameObject.AddComponent<HDAdditionalLightData>();
                    if (light.type == LightType.Directional)
                    {
                        light.lightUnit = LightUnit.Lux;
                        light.intensity = 100000f;
                    }
                }
                changed = true;
            }

            foreach (Terrain terrain in root.GetComponentsInChildren<Terrain>(true))
            {
                terrain.materialTemplate = terrainMaterial;
                changed = true;
            }
            return changed;
        }

        private static void ConvertMaterial(Material material)
        {
            string shaderName = material.shader.name;
            bool lit = shaderName.StartsWith("Universal Render Pipeline/Lit", StringComparison.Ordinal) || shaderName == "Universal Render Pipeline/Simple Lit";
            if (!lit && shaderName != "Universal Render Pipeline/Unlit")
                return;

            Material source = new(material), converted = new(Shader.Find(lit ? "HDRP/Lit" : "HDRP/Unlit"));
            try
            {
                string baseMap = lit ? "_BaseColorMap" : "_UnlitColorMap", baseColor = lit ? "_BaseColor" : "_UnlitColor";
                CopyTexture(source, "_BaseMap", converted, baseMap);
                converted.SetColor(baseColor, source.GetColor("_BaseColor"));
                converted.SetFloat("_SurfaceType", source.GetFloat("_Surface"));
                converted.SetFloat("_AlphaCutoffEnable", source.GetFloat("_AlphaClip"));
                converted.SetFloat("_AlphaCutoff", source.GetFloat("_Cutoff"));
                converted.SetFloat("_DoubleSidedEnable", source.GetFloat("_Cull") == 0f ? 1f : 0f);
                if (lit)
                {
                    converted.SetFloat("_Metallic", source.GetFloat("_Metallic"));
                    converted.SetFloat("_Smoothness", source.GetFloat("_Smoothness"));
                    CopyTexture(source, "_BumpMap", converted, "_NormalMap");
                    converted.SetFloat("_NormalScale", source.GetFloat("_BumpScale"));
                    if (source.GetTexture("_MetallicGlossMap") != null || source.GetTexture("_OcclusionMap") != null || source.GetFloat("_SmoothnessTextureChannel") == 1f)
                    {
                        converted.SetTexture("_MaskMap", CreateMask(source, material.name));
                        converted.SetFloat("_MetallicRemapMin", 0f);
                        converted.SetFloat("_MetallicRemapMax", 1f);
                        converted.SetFloat("_SmoothnessRemapMin", 0f);
                        converted.SetFloat("_SmoothnessRemapMax", 1f);
                        converted.SetFloat("_AORemapMin", 0f);
                        converted.SetFloat("_AORemapMax", 1f);
                    }
                    converted.SetColor("_EmissiveColor", source.GetColor("_EmissionColor"));
                    CopyTexture(source, "_EmissionMap", converted, "_EmissiveColorMap");
                    converted.SetFloat("_AlbedoAffectEmissive", 0f);
                    converted.SetFloat("_EnableBlendModePreserveSpecularLighting", source.GetFloat("_BlendModePreserveSpecular"));
                }

                material.shader = converted.shader;
                material.CopyPropertiesFromMaterial(converted);
                material.shaderKeywords = Array.Empty<string>();
                foreach (string pass in new[] { "MOTIONVECTORS", "SHADOWCASTER", "DepthOnly", "DepthNormals", "MotionVectors", "ShadowCaster" })
                    material.SetShaderPassEnabled(pass, true);
                HDShaderUtils.ResetMaterialKeywords(material);
                foreach (Object subAsset in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(material)))
                    if (subAsset.GetType().FullName == "UnityEditor.Rendering.Universal.AssetVersion")
                        Object.DestroyImmediate(subAsset, true);
                EditorUtility.SetDirty(material);
                Report.Add("Converted material: " + AssetDatabase.GetAssetPath(material));
            }
            finally
            {
                Object.DestroyImmediate(source);
                Object.DestroyImmediate(converted);
            }
        }

        private static void CopyTexture(Material source,
                                        string sourceName,
                                        Material target,
                                        string targetName)
        {
            target.SetTexture(targetName, source.GetTexture(sourceName));
            target.SetTextureScale(targetName, source.GetTextureScale(sourceName));
            target.SetTextureOffset(targetName, source.GetTextureOffset(sourceName));
        }

        private static Texture2D ReadTexture(Texture texture, int width, int height)
        {
            if (texture == null)
                return null;

            RenderTexture previous = RenderTexture.active;
            RenderTexture temporary = RenderTexture.GetTemporary(width,
                                                               height,
                                                               0,
                                                               RenderTextureFormat.ARGB32,
                                                               RenderTextureReadWrite.Linear);
            Graphics.Blit(texture, temporary);
            RenderTexture.active = temporary;
            Texture2D readable = new(width,
                                     height,
                                     TextureFormat.RGBA32,
                                     false,
                                     true);
            readable.ReadPixels(new Rect(0f,
                                         0f,
                                         width,
                                         height),
                                0,
                                0);
            readable.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(temporary);
            return readable;
        }

        private static Texture2D CreateMask(Material source, string name)
        {
            Texture metallic = source.GetTexture("_MetallicGlossMap"), occlusion = source.GetTexture("_OcclusionMap");
            bool albedoSmoothness = source.GetFloat("_SmoothnessTextureChannel") == 1f;
            Texture alpha = albedoSmoothness ? source.GetTexture("_BaseMap") : metallic;
            Texture reference = metallic != null ? metallic : occlusion != null ? occlusion : alpha;
            int width = reference != null ? reference.width : 4, height = reference != null ? reference.height : 4;
            Texture2D metalPixels = ReadTexture(metallic, width, height), aoPixels = ReadTexture(occlusion, width, height), alphaPixels = ReadTexture(alpha, width, height);
            Color[] metal = metalPixels != null ? metalPixels.GetPixels() : null,
                    ao = aoPixels != null ? aoPixels.GetPixels() : null,
                    smoothness = alphaPixels != null ? alphaPixels.GetPixels() : null;
            Color[] pixels = new Color[width * height];
            for (int index = 0; index < pixels.Length; ++index)
                pixels[index] = new Color(metal != null ? metal[index].r : source.GetFloat("_Metallic"),
                                          ao != null ? Mathf.Lerp(1f, ao[index].g, source.GetFloat("_OcclusionStrength")) : 1f,
                                          1f,
                                          (smoothness != null ? smoothness[index].a : 1f) * source.GetFloat("_Smoothness"));
            Texture2D mask = new(width,
                                 height,
                                 TextureFormat.RGBA32,
                                 false,
                                 true);
            mask.SetPixels(pixels);
            mask.Apply();
            Directory.CreateDirectory("Assets/Art/HDRP Masks");
            string path = "Assets/Art/HDRP Masks/" + name + "_Mask.png";
            File.WriteAllBytes(path, mask.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.maxTextureSize = Mathf.Max(width, height);
            importer.SaveAndReimport();
            Object.DestroyImmediate(mask);
            if (metalPixels != null)
                Object.DestroyImmediate(metalPixels);
            if (aoPixels != null)
                Object.DestroyImmediate(aoPixels);
            if (alphaPixels != null)
                Object.DestroyImmediate(alphaPixels);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        [MenuItem("Tools/HDRP/Validate Project")]
        internal static void Validate()
        {
            List<string> results = new();
            if (GraphicsSettings.defaultRenderPipeline is not HDRenderPipelineAsset pipeline || !pipeline.currentPlatformRenderPipelineSettings.supportVolumetricClouds)
                throw new InvalidOperationException("HDRP with volumetric cloud support must be active.");
            results.Add("PASS HDRP pipeline and volumetric clouds support");
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Art" }))
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material.shader == null || material.shader.name.StartsWith("Universal", StringComparison.Ordinal))
                    throw new InvalidOperationException("Unconverted material: " + material.name);
                foreach (ShaderMessage message in ShaderUtil.GetShaderMessages(material.shader))
                    if (message.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)
                        throw new InvalidOperationException(material.name + ": " + message.message);
            }
            results.Add("PASS all art materials converted and shaders have no compiler errors");
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scene" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Scene scene = EditorSceneManager.OpenScene(path);
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Camera camera in root.GetComponentsInChildren<Camera>(true))
                        if (camera.GetComponent<HDAdditionalCameraData>() == null || camera.GetComponent<UniversalAdditionalCameraData>() != null)
                            throw new InvalidOperationException("Camera not converted: " + path + "/" + camera.name);
                    foreach (Terrain terrain in root.GetComponentsInChildren<Terrain>(true))
                        if (terrain.materialTemplate == null || terrain.materialTemplate.shader.name != "HDRP/TerrainLit")
                            throw new InvalidOperationException("Terrain not converted: " + path + "/" + terrain.name);
                    foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                        if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) != 0)
                            throw new InvalidOperationException("Missing script: " + path + "/" + child.name);
                }
                results.Add("PASS scene " + path);
            }
            EditorSceneManager.OpenScene("Assets/Scene/Level.unity");
            File.WriteAllLines("Logs/HdrpValidation.txt", results);
            Debug.Log("HDRP validation passed.");
        }
    }
}
