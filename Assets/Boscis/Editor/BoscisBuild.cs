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
        const string WebXRPackage = "com.de-panther.webxr";
        const string WebTemplate = "WebXRFullView2020";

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
                else { ConfigureWeb(); ConfigureXR(group, "WebXR.WebXRLoader"); }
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
            PlayerSettings.bundleVersion = "0.2." + run;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
            QualitySettings.antiAliasing = 0;

            // Multiplayer: the Unity Cloud project (Lobby + Relay) comes from the repo variable BOSCIS_UNITY_PROJECT_ID.
            string projectId = Environment.GetEnvironmentVariable("BOSCIS_UNITY_PROJECT_ID");
            if (string.IsNullOrEmpty(projectId))
            {
                string file = Path.Combine(ProjectRoot, "unity-cloud-project-id.txt");
                if (File.Exists(file)) projectId = File.ReadAllText(file).Trim();
            }
            if (!string.IsNullOrEmpty(projectId))
            {
                var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
                if (ps != null)
                {
                    var so = new SerializedObject(ps);
                    var p = so.FindProperty("cloudProjectId");
                    if (p != null) { p.stringValue = projectId; so.ApplyModifiedProperties(); Log("Unity Cloud project id set"); }
                }
            }
            else Log("No Unity Cloud project id: multiplayer will say it isn't set up yet");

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
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.runInBackground = true;
            // WebXR's page template ("Enter VR" button) copied from the package into Assets/WebGLTemplates.
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/" + WebXRPackage);
            if (info != null)
            {
                string src = Path.Combine(info.resolvedPath, "Hidden~", "WebGLTemplates", WebTemplate);
                string dst = Path.Combine(ProjectRoot, "Assets", "WebGLTemplates", WebTemplate);
                if (Directory.Exists(src))
                {
                    CopyDir(src, dst);
                    PatchTemplate(Path.Combine(dst, "index.html"));
                    AssetDatabase.Refresh();
                    PlayerSettings.WebGL.template = "PROJECT:" + WebTemplate;
                    Log("WebXR template: " + WebTemplate);
                }
                else Log("WebXR template folder missing: " + src);
            }
            else Log("WebXR package not found - building without the VR button");
        }

        /// <summary>
        /// If the browser refuses to capture the mouse (pointer lock), Unity's page treats the refusal as a crash and
        /// stops the game. This little script, loaded before Unity, swallows just that error.
        /// </summary>
        static void PatchTemplate(string indexPath)
        {
            if (!File.Exists(indexPath)) { Log("Template index.html not found: " + indexPath); return; }
            string html = File.ReadAllText(indexPath);
            const string marker = "<!-- boscis-pointerlock-guard -->";
            if (html.Contains(marker)) return;
            string guard = marker + @"
    <script>
      (function () {
        function isPointerLock(x) { var s = String((x && (x.message || x.name)) || x || ''); return /pointer ?lock/i.test(s) || /WrongDocumentError/.test(s); }
        window.addEventListener('unhandledrejection', function (e) { if (isPointerLock(e.reason)) { e.preventDefault(); e.stopImmediatePropagation(); } }, true);
        window.addEventListener('error', function (e) { if (isPointerLock(e.error || e.message)) { e.preventDefault(); e.stopImmediatePropagation(); } }, true);
      })();
    </script>
";
            int head = html.IndexOf("<head>", System.StringComparison.OrdinalIgnoreCase);
            html = head >= 0 ? html.Insert(head + 6, "\n    " + guard) : guard + html;
            File.WriteAllText(indexPath, html);
            Log("Patched web page: pointer lock refusals no longer stop the game");
        }

        static void CopyDir(string src, string dst)
        {
            Directory.CreateDirectory(dst);
            foreach (var f in Directory.GetFiles(src))
                if (!f.EndsWith(".meta")) File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
            foreach (var d in Directory.GetDirectories(src)) CopyDir(d, Path.Combine(dst, Path.GetFileName(d)));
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
            SetBoolProp(so, "m_SupportsHDR", false);
            SetBoolProp(so, "m_MainLightShadowsSupported", false);
            SetBoolProp(so, "m_AdditionalLightShadowsSupported", false);
            SetBoolProp(so, "m_RequireDepthTexture", false);
            SetBoolProp(so, "m_RequireOpaqueTexture", false);
            SetInt(so, "m_AdditionalLightsPerObjectLimit", 4);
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
                mat.SetColor("_BaseColor", kv.Value.Color);
                mat.enableInstancing = true;
                if (kv.Value.Kind == Palette.Kind.Lit)
                {
                    float s = kv.Value.Smooth;
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", s);
                    if (s > 0.3f && mat.HasProperty("_SpecColor"))
                    {
                        mat.EnableKeyword("_SPECULAR_COLOR");
                        mat.SetColor("_SpecColor", Color.white * (0.15f + s * 0.35f));
                    }
                    else mat.DisableKeyword("_SPECULAR_COLOR");
                }
                EditorUtility.SetDirty(mat);
            }
        }

        // ---------------------------------------------------------------- XR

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
            foreach (var feature in openxr.GetFeatures())
            {
                bool want = feature is MetaQuestFeature || feature is OculusTouchControllerProfile || feature is MetaQuestTouchPlusControllerProfile;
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
        }
    }
}
