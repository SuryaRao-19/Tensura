using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TempestOrigins.Runtime
{
    public sealed class SceneTransitionManager : MonoBehaviour
    {
        public bool Busy { get; private set; }
        private CanvasGroup curtain;
        private RectTransform seal;

        private void Awake()
        {
            var root = new GameObject("Seal transition", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            curtain = root.GetComponent<CanvasGroup>();
            var black = Panel(root.transform, new Color32(11, 13, 16, 255));
            black.anchorMin = Vector2.zero;
            black.anchorMax = Vector2.one;
            black.sizeDelta = Vector2.zero;
            seal = Panel(root.transform, Color.clear);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3;
                var bar = Panel(seal, new Color32(255, 217, 146, 255));
                bar.sizeDelta = new Vector2(58, 3);
                bar.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 50;
                bar.localRotation = Quaternion.Euler(0, 0, i * 60 + 90);
            }
            curtain.alpha = 0;
            curtain.blocksRaycasts = false;
        }

        private static RectTransform Panel(Transform parent, Color color)
        {
            var go = new GameObject("Seal", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return (RectTransform)go.transform;
        }

        public bool Go(string scene)
        {
            if (Busy || !Application.CanStreamedLevelBeLoaded(scene)) return false;
            StartCoroutine(Transfer(scene));
            return true;
        }

        private IEnumerator Transfer(string scene)
        {
            Busy = curtain.blocksRaycasts = true;
            yield return Fade(false);
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return Fade(true);
            Busy = curtain.blocksRaycasts = false;
        }

        private IEnumerator Fade(bool reveal)
        {
            for (float elapsed = 0; elapsed < 0.25f; elapsed += Time.unscaledDeltaTime)
            {
                float t = Mathf.SmoothStep(0, 1, elapsed * 4);
                curtain.alpha = reveal ? 1 - t : t;
                if (!GameKernel.Instance.Settings.ReducedMotion) seal.localRotation = Quaternion.Euler(0, 0, (reveal ? 1 + t : t) * 60);
                yield return null;
            }
            curtain.alpha = reveal ? 0 : 1;
        }
    }
}
