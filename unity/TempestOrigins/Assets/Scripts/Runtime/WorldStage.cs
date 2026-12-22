using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TempestOrigins.Runtime
{
    public sealed class WorldStage : MonoBehaviour
    {
        private VolumeProfile profile;

        private void Start()
        {
            var kernel = GameKernel.Instance;
            if (kernel == null) { SceneManager.LoadScene("Boot"); return; }
            if (kernel.Active == null) { kernel.Home(); return; }
            var cameraObject = new GameObject("Field camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0, 0, -10);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            if (kernel.Settings.Bloom)
            {
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                var volume = gameObject.AddComponent<Volume>();
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                var bloom = profile.Add<Bloom>(true);
                bloom.threshold.value = 0.92f;
                bloom.intensity.value = 0.45f;
                volume.sharedProfile = profile;
                volume.isGlobal = true;
            }
            gameObject.AddComponent<Chapter1GameController>();
        }

        private void OnDestroy()
        {
            if (profile != null)
            {
                foreach (var item in profile.components) Destroy(item);
                Destroy(profile);
            }
        }
    }
}
