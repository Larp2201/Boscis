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
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace Boscis.EditorTools
{
    /// <summary>
    /// Sets up the whole project from code and builds the Quest APK.
    /// GitHub Actions calls BuildQuest(); in the Editor use the Boscis menu.
    /// </summary>
    public static class BoscisBuild
    {
        const string BootScenePath = "Assets/Scenes/Boot.unity";
        const string SettingsFolder = "Assets/Boscis/Settings";
        const string MaterialFolder = "Assets/Boscis/Resources/Materials";
        const string ApkPath = "build/Android/Boscis.apk";
        const string AppId = "com.larpfx.boscis";

        [MenuItem("Boscis/Configure Project")]
        public static void ConfigureProject()
        {
            Log("Configuring project");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            EnsureFolder(SettingsFolder);
            ConfigurePlayer();
            ConfigureRenderPipeline();
            CreateMaterials();
            ConfigureXR();
            CreateBootScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            FixOpenXRIssues();
            AssetDatabase.SaveAssets();
            Log("Configure done");
        }

        [MenuItem("Boscis/Build Quest APK")]
        public static void BuildQuest()
        {
            try
            {
                ConfigureProject();
                string apk = Path.Combine(ProjectRoot, ApkPath);
                Directory.CreateDirectory(Path.GetDirectoryName(apk));
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { BootScenePath },
                    locationPathName = apk,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                Log($"Build result: {report.summary.result}, size {report.summary.totalSize} bytes, errors {report.summary.totalErrors}");
                if (report.summary.result != BuildResult.Succeeded)
                    throw new Exception("Build failed: " + report.summary.result);
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[Boscis] " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }

        // ---------------------------------------------------------------- player

        static void ConfigurePlayer()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.companyName = "Larpfx";
            PlayerSettings.productName = "Boscis";
            PlayerSettings.SetApplicationIdentifier(android, AppId);
            PlayerSettings.bundleVersion = "0.1." + (Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER") ?? "0");
            int code;
            if (int.TryParse(Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER"), out code))
                PlayerSettings.Android.bundleVersionCode = code;

            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            // Fixed signing key so new versions install over old ones on the Quest.
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Path.Combine(ProjectRoot, "Signing", "boscis-sideload.keystore");
            PlayerSettings.Android.keystorePass = "boscis-sideload";
            PlayerSettings.Android.keyaliasName = "boscis";
            PlayerSettings.Android.keyaliasPass = "boscis-sideload";

            // Input: allow both the Input System package (needed by OpenXR) and the XR feature API we read from.
            var playerSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (playerSettings != null)
            {
                var so = new SerializedObject(playerSettings);
                var input = so.FindProperty("activeInputHandler");
                if (input != null)
                {
                    input.intValue = 2;
                    so.ApplyModifiedProperties();
                }
            }

            QualitySettings.vSyncCount = 0;
            QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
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
            asset.msaaSampleCount = 4;
            asset.renderScale = 1f;
            var so = new SerializedObject(asset);
            SetBool(so, "m_SupportsHDR", false);
            SetBool(so, "m_MainLightShadowsSupported", false);
            SetBool(so, "m_AdditionalLightShadowsSupported", false);
            SetBool(so, "m_SupportsCameraDepthTexture", false);
            SetBool(so, "m_SupportsCameraOpaqueTexture", false);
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

        static void SetBool(SerializedObject so, string field, bool value)
        {
            var p = so.FindProperty(field);
            if (p != null) p.boolValue = value;
            else Log("URP field not found: " + field);
        }

        static void CreateMaterials()
        {
            EnsureFolder(MaterialFolder);
            foreach (var kv in Palette.Entries)
            {
                string path = $"{MaterialFolder}/{kv.Key}.mat";
                var shader = Shader.Find(Palette.ShaderFor(kv.Value.Kind));
                if (shader == null)
                {
                    Debug.LogError("[Boscis] Missing shader " + Palette.ShaderFor(kv.Value.Kind));
                    continue;
                }
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = shader;
                mat.SetColor("_BaseColor", kv.Value.Color);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
            }
        }

        // ---------------------------------------------------------------- XR

        static void ConfigureXR()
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
            if (!perTarget.HasSettingsForBuildTarget(BuildTargetGroup.Android))
                perTarget.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Android);
            if (!perTarget.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android))
                perTarget.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);

            var general = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
            general.InitManagerOnStart = true;
            bool assigned = XRPackageMetadataStore.AssignLoader(general.AssignedSettings,
                typeof(OpenXRLoader).FullName, BuildTargetGroup.Android);
            Log("OpenXR loader assigned: " + assigned);
            EditorUtility.SetDirty(perTarget);
            EditorUtility.SetDirty(general);
            AssetDatabase.SaveAssets();

            FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
            var openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (openxr == null)
            {
                Debug.LogError("[Boscis] OpenXR settings for Android not found");
                return;
            }
            openxr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            foreach (var feature in openxr.GetFeatures())
            {
                bool want = feature is MetaQuestFeature
                            || feature is OculusTouchControllerProfile
                            || feature is MetaQuestTouchPlusControllerProfile;
                if (want && !feature.enabled)
                {
                    feature.enabled = true;
                    EditorUtility.SetDirty(feature);
                }
                if (want) Log("OpenXR feature on: " + feature.GetType().Name);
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
                // The game builds itself at runtime (Boscis.Bootstrap); this scene only needs to exist.
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, BootScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootScenePath, true) };
        }

        // ---------------------------------------------------------------- helpers

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        static void Log(string msg) => Debug.Log("[Boscis] " + msg);
    }

    /// <summary>Models come in without materials; the game paints them by part name.</summary>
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
        }
    }
}
