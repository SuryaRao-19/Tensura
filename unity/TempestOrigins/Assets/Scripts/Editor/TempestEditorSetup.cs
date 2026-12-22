#if UNITY_EDITOR
using System.IO;
using TempestOrigins.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TempestOrigins.EditorTools
{
    /// <summary>
    /// One-click Unity 6.7 URP 2D setup and Sanctuary scene builder.
    /// Assigns a UniversalRenderPipelineAsset (clearing Unity Hub's Built-In warning)
    /// and creates Assets/Scenes/Sanctuary.unity ready to hit Play.
    /// </summary>
    public static class TempestEditorSetup
    {
        private const string SettingsDir = "Assets/Settings";
        private const string RendererPath = SettingsDir + "/TempestURP2D_Renderer.asset";
        private const string PipelinePath = SettingsDir + "/TempestURP2D_Asset.asset";
        private const string ScenePath = "Assets/Scenes/Sanctuary.unity";

        [InitializeOnLoadMethod]
        private static void WarnIfPipelineMissing()
        {
            EditorApplication.delayCall += () =>
            {
                if (GraphicsSettings.defaultRenderPipeline == null)
                {
                    Debug.Log("[Tempest Origins] Run menu: Tempest Origins -> Setup URP 2D & Build Sanctuary Scene");
                }
            };
        }

        [MenuItem("Tempest Origins/Setup URP 2D & Build Sanctuary Scene")]
        public static void SetupAll()
        {
            ConfigureUrp2D();
            BuildSanctuaryScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Tempest Origins] URP 2D pipeline configured and Sanctuary.unity ready. Press Play!");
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
            string[] levels = QualitySettings.names;
            for (int i = 0; i < levels.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, applyExpensiveChanges: false);
                QualitySettings.renderPipeline = urpAsset;
            }
            QualitySettings.SetQualityLevel(currentLevel, applyExpensiveChanges: false);

            PlayerSettings.productName = "Tempest Origins";
            PlayerSettings.companyName = "TempestFanProject";
            EditorUtility.SetDirty(rendererData);
            EditorUtility.SetDirty(urpAsset);
        }

        [MenuItem("Tempest Origins/2. Build Playable Sanctuary Scene")]
        public static void BuildSanctuaryScene()
        {
            if (!Directory.Exists("Assets/Scenes"))
                Directory.CreateDirectory("Assets/Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Main orthographic camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.2f;
            cam.backgroundColor = new Color(0.043f, 0.051f, 0.063f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            // Ambient Global Light 2D (moonlit obsidian cavern tone)
            var lightGo = new GameObject("Global Light 2D");
            var globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = new Color(0.76f, 0.72f, 0.92f, 1f);
            globalLight.intensity = 0.65f;

            // EventSystem using new Input System module
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // Playable Sanctuary Bootstrap
            var bootGo = new GameObject("TempestSandbox");
            bootGo.AddComponent<TempestSandboxBootstrap>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }
    }
}
#endif
