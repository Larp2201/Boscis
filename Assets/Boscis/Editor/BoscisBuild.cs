using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace Boscis.EditorTools
{
    /// <summary>
    /// Sets up the whole project from code and builds it. GitHub Actions calls BuildQuest() (APK) and BuildWeb()
    /// (browser version with WebXR). In the Editor use the Boscis menu.
    /// </summary>
    public static class BoscisBuild
    {
        const string BootScenePath = "Assets/Scenes/Boot.unity";
        const string SettingsFolder = "Assets/Boscis/Settings";
        const string MaterialFolder = "Assets/Boscis/Resources/Materials";
        const string AppId = "com.larpfx.boscis";
        const string WebTemplate = "Boscis"; // Assets/WebGLTemplates/Boscis: our own page

        [MenuItem("Boscis/Build Quest APK")]
        public static void BuildQuest() => Build(BuildTarget.Android, BuildTargetGroup.Android, "build/Android/Boscis.apk");

        [MenuItem("Boscis/Build Browser Version")]
        public static void BuildWeb() => Build(BuildTarget.WebGL, BuildTargetGroup.WebGL, "build/WebGL/Boscis");

        static void Build(BuildTarget target, BuildTargetGroup group, string output)
        {
            try
            {
                Log($"Configuring for {target}");
                if (EditorUserBuildSettings.activeBuildTarget != target)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);
                EnsureFolder(SettingsFolder);
                ConfigureCommon();
                ConfigureRenderPipeline();
                CreateMaterials();
                if (target == BuildTarget.Android) { ConfigureAndroid(); ConfigureXR(group, typeof(OpenXRLoader).FullName); ConfigureOpenXR(); }
                else { ConfigureWeb(); ConfigureXR(group, "WebXR.WebXRLoader"); ConfigureWebXR(); }
                CreateBootScene();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                if (target == BuildTarget.Android) FixOpenXRIssues();
                AssetDatabase.SaveAssets();

                string path = Path.Combine(ProjectRoot, output);
                Directory.CreateDirectory(target == BuildTarget.Android ? Path.GetDirectoryName(path) : path);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { BootScenePath },
                    locationPathName = path,
                    target = target,
                    targetGroup = group,
                    options = BuildOptions.None,
                });
                Log($"Build result: {report.summary.result}, size {report.summary.totalSize} bytes, errors {report.summary.totalErrors}");
                if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed: " + report.summary.result);
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[Boscis] " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }

        // ---------------------------------------------------------------- player settings

        static void ConfigureCommon()
        {
            PlayerSettings.companyName = "Larpfx";
            PlayerSettings.productName = "Boscis";
            string run = BuildNumber();
            PlayerSettings.bundleVersion = "0.7." + run;
            // No Unity logo: the game shows its own head while it loads (Loading.cs).
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadows = UnityEngine.ShadowQuality.HardOnly;
            QualitySettings.antiAliasing = 0;

            // Keep linear fog in builds (fog is only switched on from code).
            // The TextMesh font shader ships with Unity's built-in runtime resources already,
            // and Unity refuses builds that list it as an always-included shader, so make sure it isn't.
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset").FirstOrDefault();
            if (gs != null)
            {
                var so = new SerializedObject(gs);
                SetInt(so, "m_FogStripping", 1);
                SetBoolProp(so, "m_FogKeepLinear", true);
                var always = so.FindProperty("m_AlwaysIncludedShaders");
                if (always != null)
                {
                    for (int i = always.arraySize - 1; i >= 0; i--)
                    {
                        var s = always.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                        if (s == null || s.name != "GUI/Text Shader") continue;
                        int before = always.arraySize;
                        always.DeleteArrayElementAtIndex(i);
                        if (always.arraySize == before) always.DeleteArrayElementAtIndex(i); // older behaviour: first call only clears it
                    }
                }
                so.ApplyModifiedProperties();
            }
        }

        static void ConfigureAndroid()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, AppId);
            int code;
            if (int.TryParse(BuildNumber(), out code) && code > 0) PlayerSettings.Android.bundleVersionCode = code;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.forceInternetPermission = true; // multiplayer
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Path.Combine(ProjectRoot, "Signing", "boscis-sideload.keystore");
            PlayerSettings.Android.keystorePass = "boscis-sideload";
            PlayerSettings.Android.keyaliasName = "boscis";
            PlayerSettings.Android.keyaliasPass = "boscis-sideload";
        }

        static void ConfigureWeb()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true; // GitHub Pages doesn't send gzip headers
            PlayerSettings.WebGL.dataCaching = false;
            // Branch builds (the workflow writes trace-errors.txt) say exactly where an error came from; released ones are smaller and faster.
            bool trace = File.Exists(Path.Combine(ProjectRoot, "trace-errors.txt"));
            PlayerSettings.WebGL.exceptionSupport = trace ? WebGLExceptionSupport.FullWithStacktrace : WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true; // a new version never mixes with files your browser kept from the old one
            PlayerSettings.WebGL.template = "PROJECT:" + WebTemplate;
        }

        // ---------------------------------------------------------------- rendering

        static void ConfigureRenderPipeline()
        {
            string path = SettingsFolder + "/BoscisURP.asset";
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (asset == null)
            {
                asset = UniversalRenderPipelineAsset.Create();
                AssetDatabase.CreateAsset(asset, path);
                asset.LoadBuiltinRendererData();
            }
            // Bloom and film colours (EPIC, RAY TRACING) are switched on by the game: what they need has to be in the build.
            foreach (var part in AssetDatabase.FindAssets("t:UniversalRendererData").Select(AssetDatabase.GUIDToAssetPath))
            {
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(part);
                if (data == null || data.postProcessData != null || part.StartsWith("Packages/")) continue;
                data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                EditorUtility.SetDirty(data);
                Log("Film effects for " + part + ": " + (data.postProcessData != null));
            }
            asset.msaaSampleCount = 4;
            asset.renderScale = 1f;
            var so = new SerializedObject(asset);
            SetBoolProp(so, "m_SupportsHDR", false);
            // One small, sharp shadow map from the sun (the game turns it off indoors, on Quest 2 and when you ask).
            SetInt(so, "m_MainLightRenderingMode", 1);
            SetBoolProp(so, "m_MainLightShadowsSupported", true);
            SetInt(so, "m_MainLightShadowmapResolution", 1024);
            SetInt(so, "m_ShadowCascadeCount", 1);
            SetFloatProp(so, "m_ShadowDistance", 24f);
            SetBoolProp(so, "m_SoftShadowsSupported", false);
            SetInt(so, "m_AdditionalLightsRenderingMode", 1);
            SetBoolProp(so, "m_AdditionalLightShadowsSupported", false);
            SetBoolProp(so, "m_RequireDepthTexture", false);
            SetBoolProp(so, "m_RequireOpaqueTexture", false);
            SetInt(so, "m_AdditionalLightsPerObjectLimit", 2); // the map has its lamps painted in (Stills.cs)
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(asset);

            GraphicsSettings.defaultRenderPipeline = asset;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        static void SetBoolProp(SerializedObject so, string field, bool value)
        {
            var p = so.FindProperty(field);
            if (p != null) p.boolValue = value;
        }

        static void SetFloatProp(SerializedObject so, string field, float value)
        {
            var p = so.FindProperty(field);
            if (p != null) p.floatValue = value;
        }

        static void SetInt(SerializedObject so, string field, int value)
        {
            var p = so.FindProperty(field);
            if (p != null) p.intValue = value;
        }

        static void CreateMaterials()
        {
            EnsureFolder(MaterialFolder);
            foreach (var kv in Palette.Entries)
            {
                string path = $"{MaterialFolder}/{kv.Key}.mat";
                var shader = Shader.Find(Palette.ShaderFor(kv.Value.Kind));
                if (shader == null) { Debug.LogError("[Boscis] Missing shader " + Palette.ShaderFor(kv.Value.Kind)); continue; }
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = shader;
                Palette.Setup(mat, kv.Value);
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
            }
        }

        // ---------------------------------------------------------------- XR

        /// <summary>WebXR Export's settings (standing on the real floor, hand tracking). Without this file PLAY IN VR does nothing.</summary>
        static void ConfigureWebXR()
        {
            const string key = "WebXR.Settings", path = "Assets/XR/WebXRSettings.asset";
            EnsureFolder("Assets/XR");
            var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance("WebXR.WebXRSettings");
                if (settings == null) throw new Exception("WebXR settings type not found");
                AssetDatabase.CreateAsset(settings, path);
                AssetDatabase.SaveAssets();
            }
            // A headset's browser has less to spend than the app: a slightly smaller picture there.
            var so = new SerializedObject(settings);
            SetBoolProp(so, "UseFramebufferScaleFactor", true);
            SetFloatProp(so, "FramebufferScaleFactor", 0.85f);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(settings);
            EditorBuildSettings.AddConfigObject(key, settings, true);
            Log("WebXR settings ready");
        }

        static void ConfigureXR(BuildTargetGroup group, string loader)
        {
            XRGeneralSettingsPerBuildTarget perTarget;
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out perTarget);
            if (perTarget == null)
            {
                EnsureFolder("Assets/XR");
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }
            if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
            if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
            var general = perTarget.SettingsForBuildTarget(group);
            general.InitManagerOnStart = true;
            bool assigned = XRPackageMetadataStore.AssignLoader(general.AssignedSettings, loader, group);
            Log($"XR loader {loader} for {group}: {assigned}");
            EditorUtility.SetDirty(perTarget);
            EditorUtility.SetDirty(general);
            AssetDatabase.SaveAssets();
        }

        static void ConfigureOpenXR()
        {
            FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
            var openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (openxr == null) { Debug.LogError("[Boscis] OpenXR settings for Android not found"); return; }
            openxr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            openxr.foveatedRenderingApi = OpenXRSettings.BackendFovationApi.SRPFoveation;
            foreach (var feature in openxr.GetFeatures())
            {
                bool want = feature is MetaQuestFeature || feature is OculusTouchControllerProfile || feature is MetaQuestTouchPlusControllerProfile || feature is FoveatedRenderingFeature;
                if (feature is MetaQuestFeature)
                {
                    var so = new SerializedObject(feature);
                    SetInt(so, "m_foveatedRenderingApi", (int)OpenXRSettings.BackendFovationApi.SRPFoveation);
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(feature);
                }
                if (want && !feature.enabled) { feature.enabled = true; EditorUtility.SetDirty(feature); }
            }
            EditorUtility.SetDirty(openxr);
        }

        static void FixOpenXRIssues()
        {
            var issues = new List<OpenXRFeature.ValidationRule>();
            for (int pass = 0; pass < 3; pass++)
            {
                issues.Clear();
                OpenXRProjectValidation.GetCurrentValidationIssues(issues, BuildTargetGroup.Android);
                if (issues.Count == 0) break;
                foreach (var issue in issues)
                {
                    Log($"OpenXR check{(issue.error ? " (error)" : "")}: {issue.message}");
                    if (issue.fixIt != null && issue.fixItAutomatic)
                    {
                        try { issue.fixIt(); }
                        catch (Exception e) { Debug.LogWarning("[Boscis] fix failed: " + e.Message); }
                    }
                }
                AssetDatabase.SaveAssets();
            }
        }

        // ---------------------------------------------------------------- scene

        static void CreateBootScene()
        {
            EnsureFolder("Assets/Scenes");
            if (!File.Exists(BootScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, BootScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootScenePath, true) };
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        /// <summary>GitHub's run number (from the environment, or build-number.txt written by the workflow).</summary>
        static string BuildNumber()
        {
            string n = Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER");
            string file = Path.Combine(ProjectRoot, "build-number.txt");
            if (string.IsNullOrEmpty(n) && File.Exists(file)) n = File.ReadAllText(file).Trim();
            return string.IsNullOrEmpty(n) ? "0" : n;
        }
        static void Log(string msg) => Debug.Log("[Boscis] " + msg);
    }

    /// <summary>Textures repeat, stay sharp at an angle, and the "_n" ones are directions, not colours.</summary>
    class BoscisTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            if (assetPath.StartsWith("Assets/Boscis/Resources/Loading"))
            {
                // Fat pixels stay fat pixels.
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaIsTransparency = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }
            if (assetPath.StartsWith("Assets/Boscis/Resources/Icons"))
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }
            if (!assetPath.StartsWith("Assets/Boscis/Resources/Textures")) return;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.mipmapEnabled = true;
            importer.sRGBTexture = !System.IO.Path.GetFileNameWithoutExtension(assetPath).EndsWith("_n");
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Compressed;
            if (assetPath.Contains("Textures/Flag")) importer.wrapMode = TextureWrapMode.Clamp;
            if (assetPath.Contains("Textures/Kit")) { importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = 2048; }
            if (!assetPath.EndsWith("Textures/Signs.png")) return;
            importer.wrapMode = TextureWrapMode.Clamp; // (letters: small ones have to stay sharp)
            importer.maxTextureSize = 2048;
            importer.alphaIsTransparency = true;
        }
    }

    /// <summary>Models come in without materials (the game paints them by part name) and stay readable.</summary>
    class BoscisModelImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Boscis/Resources/Models")) return;
            var importer = (ModelImporter)assetImporter;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.isReadable = true;
            importer.preserveHierarchy = true; // a one-part model must still have its part, or it can't be painted by name
        }
    }
}
