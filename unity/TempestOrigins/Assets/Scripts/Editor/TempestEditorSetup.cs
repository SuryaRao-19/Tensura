#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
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
        private const string Chapter1ScenePath = "Assets/Scenes/Chapter1.unity";
        private const string Chapter2ScenePath = "Assets/Scenes/Chapter2.unity";
        private const string Chapter3ScenePath = "Assets/Scenes/Chapter3.unity";
        private const string Chapter4ScenePath = "Assets/Scenes/Chapter4.unity";
        private const string Chapter5ScenePath = "Assets/Scenes/Chapter5.unity";
        private const string Chapter6ScenePath = "Assets/Scenes/Chapter6.unity";
        private const string Chapter7ScenePath = "Assets/Scenes/Chapter7.unity";
        private const string BossBattleScenePath = "Assets/Scenes/BossBattle.unity";
        private const string ActStageScenePath = "Assets/Scenes/ActStage.unity";
        private const string BuildOutputPath = "../../builds/TempestOrigins.exe";
        private static string[] Routes => new[] { "Assets/Scenes/Boot.unity", "Assets/Scenes/MainMenu.unity", "Assets/Scenes/WorldStage.unity", Chapter2ScenePath, Chapter3ScenePath, Chapter4ScenePath, Chapter5ScenePath, Chapter6ScenePath, Chapter7ScenePath, ActStageScenePath, BossBattleScenePath, Chapter1ScenePath, ScenePath };
        private static void RegisterScenes()
        {
            EditorBuildSettings.scenes = Routes.Where(File.Exists).Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
        }

        // The repository does not redistribute the font and shaders from the
        // editor package. Import its essentials locally on a fresh checkout.
        [MenuItem("Tempest Origins/Prepare local TextMeshPro resources")]
        public static void EnsureTextResources()
        {
            if (Resources.Load<TMPro.TMP_Settings>("TMP Settings") != null) return;
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMPro.TMP_Text).Assembly);
            if (package == null) throw new InvalidOperationException("The installed uGUI package is required");
            string archive = Directory.EnumerateFiles(package.resolvedPath, "TMP Essential Resources.unitypackage",
                SearchOption.AllDirectories).FirstOrDefault();
            if (archive == null) throw new FileNotFoundException("Missing TMP Essential Resources in " + package.name);
            AssetDatabase.ImportPackage(archive, false);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        [InitializeOnLoadMethod]
        private static void WarnIfPipelineMissing()
        {
            EditorApplication.delayCall += () =>
            {
                if (!Application.isBatchMode && !EditorApplication.isPlayingOrWillChangePlaymode)
                    EnsureTextResources();
                if (GraphicsSettings.defaultRenderPipeline == null)
                    Debug.Log("[Tempest Origins] Run menu: Tempest Origins -> Setup URP 2D & Build Sanctuary Scene");
            };
        }

        [MenuItem("Tempest Origins/Setup URP 2D & Build Sanctuary Scene")]
        public static void SetupAll()
        {
            ConfigureUrp2D();
            BuildSanctuaryScene();
            BuildChapter1Scene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Tempest Origins] URP 2D + Bloom configured. Open Boot.unity to play.");
        }

        [MenuItem("Tempest Origins/Build Chapter 1 Scene (Full Game)", priority = 0)]
        public static void BuildChapter1Scene()
        {
            ConfigureUrp2D();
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
            cam.backgroundColor = new Color(0.03f, 0.04f, 0.08f, 1f);
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            var lightGo = new GameObject("Global Light 2D");
            var globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = new Color(0.66f, 0.72f, 0.92f, 1f);
            globalLight.intensity = 0.62f;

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

            var gameGo = new GameObject("Chapter1Game");
            gameGo.AddComponent<Chapter1GameController>();

            EditorSceneManager.SaveScene(scene, Chapter1ScenePath);
            RegisterScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Tempest Origins] Chapter1.unity built. Start from Boot.unity.");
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
            RegisterScenes();
        }

        [MenuItem("Tempest Origins/Build Boss Battle Scene (JRPG Mode)")]
        public static void BuildBossBattleScene()
        {
            ConfigureUrp2D();
            if (!Directory.Exists("Assets/Scenes"))
                Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("BossBattle");
            go.AddComponent<BossBattleController>();
            EditorSceneManager.SaveScene(scene, BossBattleScenePath);
            RegisterScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Tempest Origins] BossBattle.unity built & registered!");
        }

        [MenuItem("Tempest Origins/Build Chapter 1 + Windows x64 Desktop App")]
        public static void BuildChapter1AndWindows()
        {
            BuildBossBattleScene();
            BuildChapter1Scene();
            BuildWindows();
        }

        public static void BuildBossAndWindows()
        {
            BuildBossBattleScene();
            BuildActStageScene();
            BuildChapter2Scene();
            BuildChapter3Scene();
            BuildChapter4Scene();
            BuildChapter5Scene();
            BuildChapter6Scene();
            BuildChapter7Scene();
            BuildWindows();
        }

        [MenuItem("Tempest Origins/Build Chapter 7 Scene (The Orc Disaster)")]
        public static void BuildChapter7Scene()
        {
            ConfigureUrp2D();
            if (!Directory.Exists("Assets/Scenes"))
                Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Chapter7Game");
            go.AddComponent<Chapter7GameController>();
            EditorSceneManager.SaveScene(scene, Chapter7ScenePath);
            RegisterScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Tempest Origins] Chapter7.unity built & registered!");
        }

        [MenuItem("Tempest Origins/Build Chapter 6 Scene (Marshland Alliance)")]
        public static void BuildChapter6Scene()
        {
            ConfigureUrp2D();
            if (!Directory.Exists("Assets/Scenes"))
                Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Chapter6Game");
            go.AddComponent<Chapter6GameController>();
            EditorSceneManager.SaveScene(scene, Chapter6ScenePath);
            RegisterScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Tempest Origins] Chapter6.unity built & registered!");
        }

        [MenuItem("Tempest Origins/Build Chapter 5 Scene (Six Ogre Survivors)")]
        public static void BuildChapter5Scene()
        {
            ConfigureUrp2D();
            if (!Directory.Exists("Assets/Scenes"))
                Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Chapter5Game");
            go.AddComponent<Chapter5GameController>();
            EditorSceneManager.SaveScene(scene, Chapter5ScenePath);
            RegisterScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Tempest Origins] Chapter5.unity built & registered!");
        }

        [MenuItem("Tempest Origins/Build Chapter 4 Scene (Flame and Mask)")]
        public static void BuildChapter4Scene()
        {
            ConfigureUrp2D();
            if (!Directory.Exists("Assets/Scenes"))
                Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Chapter4Game");
            go.AddComponent<Chapter4GameController>();
            EditorSceneManager.SaveScene(scene, Chapter4ScenePath);
            RegisterScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Tempest Origins] Chapter4.unity built & registered!");
        }

        [MenuItem("Tempest Origins/Build Chapter 3 Scene (Dwargon)")]
        public static void BuildChapter3Scene()
        {
            ConfigureUrp2D();
            if (!Directory.Exists("Assets/Scenes"))
                Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Chapter3Game");
            go.AddComponent<Chapter3GameController>();
            EditorSceneManager.SaveScene(scene, Chapter3ScenePath);
            RegisterScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Tempest Origins] Chapter3.unity built & registered!");
        }

        [MenuItem("Tempest Origins/Build Chapter 2 Scene (Village of the Weak)")]
        public static void BuildChapter2Scene()
        {
            ConfigureUrp2D();
            if (!Directory.Exists("Assets/Scenes"))
                Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Chapter2Game");
            go.AddComponent<Chapter2GameController>();
            EditorSceneManager.SaveScene(scene, Chapter2ScenePath);
            RegisterScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Tempest Origins] Chapter2.unity built & registered!");
        }

        [MenuItem("Tempest Origins/Build Act Stage Scene (Acts 02-11)")]
        public static void BuildActStageScene()
        {
            ConfigureUrp2D();
            if (!Directory.Exists("Assets/Scenes"))
                Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("ActCampaign");
            go.AddComponent<ActCampaignController>();
            EditorSceneManager.SaveScene(scene, ActStageScenePath);
            RegisterScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Tempest Origins] ActStage.unity built & registered!");
        }

        [MenuItem("Tempest Origins/3. Build Windows x64 Standalone")]
        public static void BuildWindows()
        {
            EnsureTextResources();
            if (Resources.Load<TMPro.TMP_Settings>("TMP Settings") == null)
                throw new InvalidOperationException("TextMeshPro resources unavailable. Finish the essentials import before building.");
            string fullExe = Path.GetFullPath(Path.Combine(Application.dataPath, BuildOutputPath));
            string outDir = Path.GetDirectoryName(fullExe);
            if (!Directory.Exists(outDir))
                Directory.CreateDirectory(outDir);

            var options = new BuildPlayerOptions
            {
                scenes = Routes,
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
