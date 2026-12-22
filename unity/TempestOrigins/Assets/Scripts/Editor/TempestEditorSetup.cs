#if UNITY_EDITOR
using System;
using System.IO;
using TempestOrigins.Runtime;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TempestOrigins.EditorTools
{
    /// <summary>
    /// One-click Unity 6.7 URP 2D setup, Bloom Volume, Sanctuary scene builder,
    /// and standalone Windows x64 release builder.
    /// </summary>
    public static class TempestEditorSetup
    {
        private const string SettingsDir = "Assets/Settings";
        private const string RendererPath = SettingsDir + "/TempestURP2D_Renderer.asset";
        private const string PipelinePath = SettingsDir + "/TempestURP2D_Asset.asset";
        private const string VolumePath = SettingsDir + "/TempestBloomProfile.asset";
        private const string ScenePath = "Assets/Scenes/Sanctuary.unity";
        private const string BuildOutputPath = "../../builds/unity/TempestOrigins.exe";

        [InitializeOnLoadMethod]
        private static void WarnIfPipelineMissing()
        {
            EditorApplication.delayCall += () =>
            {
                if (GraphicsSettings.defaultRenderPipeline == null)
                    Debug.Log("[Tempest Origins] Run menu: Tempest Origins -> Setup URP 2D & Build Sanctuary Scene");
            };
        }

        [MenuItem("Tempest Origins/Setup URP 2D & Build Sanctuary Scene")]
        public static void SetupAll()
        {
            ConfigureUrp2D();
            BuildSanctuaryScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Tempest Origins] URP 2D + Bloom configured and Sanctuary.unity ready. Press Play!");
        }

        [MenuItem("Tempest Origins/1. Configure URP 2D Pipeline")]
        public static void ConfigureUrp2D()
        {
            if (!Directory.Exists(SettingsDir))
                Directory.CreateDirectory(SettingsDir);

            var rendererData = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(rendererData, RendererPath);
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            int currentLevel = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, applyExpensiveChanges: false);
                QualitySettings.renderPipeline = urpAsset;
            }
            QualitySettings.SetQualityLevel(currentLevel, applyExpensiveChanges: false);

            PlayerSettings.productName = "Tempest Origins";
            PlayerSettings.companyName = "TempestFanProject";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            EditorUtility.SetDirty(rendererData);
            EditorUtility.SetDirty(urpAsset);
        }

        [MenuItem("Tempest Origins/2. Build Playable Sanctuary Scene")]
        public static void BuildSanctuaryScene()
        {
            if (!Directory.Exists("Assets/Scenes"))
                Directory.CreateDirectory("Assets/Scenes");
            if (!Directory.Exists(SettingsDir))
                Directory.CreateDirectory(SettingsDir);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.2f;
            cam.backgroundColor = new Color(0.043f, 0.051f, 0.063f, 1f);
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            var lightGo = new GameObject("Global Light 2D");
            var globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = new Color(0.68f, 0.66f, 0.84f, 1f);
            globalLight.intensity = 0.44f;

            // Global URP Bloom Volume for crystals, portals, flames, and lightning bolts
            var volProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (volProfile == null)
            {
                volProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                var bloom = volProfile.Add<Bloom>(true);
                bloom.threshold.value = 0.92f;
                bloom.intensity.value = 0.45f;
                bloom.scatter.value = 0.62f;
                AssetDatabase.CreateAsset(volProfile, VolumePath);
            }
            var volGo = new GameObject("Global PostProcess Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volProfile;

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            var bootGo = new GameObject("TempestSandbox");
            bootGo.AddComponent<TempestSandboxBootstrap>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        [MenuItem("Tempest Origins/3. Build Windows x64 Standalone")]
        public static void BuildWindows()
        {
            string fullExe = Path.GetFullPath(Path.Combine(Application.dataPath, BuildOutputPath));
            string outDir = Path.GetDirectoryName(fullExe);
            if (!Directory.Exists(outDir))
                Directory.CreateDirectory(outDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = fullExe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                string msg = $"[Tempest Origins] Win64 build FAILED: {report.summary.result} ({report.summary.totalErrors} errors)";
                Debug.LogError(msg);
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
                throw new InvalidOperationException(msg);
            }

            Debug.Log($"[Tempest Origins] Win64 build SUCCEEDED: {fullExe} ({report.summary.totalSize / (1024 * 1024)} MB)");
        }
    }
}
#endif
