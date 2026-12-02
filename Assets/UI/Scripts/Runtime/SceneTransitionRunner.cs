using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PenguinGame
{
    /// <summary>
    /// Runs SceneFlow transitions on a persistent object. It draws the fade overlay, blocks clicks while a scene is
    /// loading and releases the pause state right before the new scene activates. It is created on demand, so do not add it to a scene.
    /// </summary>
    [AddComponentMenu("")]
    public class SceneTransitionRunner : MonoBehaviour
    {
        private static SceneTransitionRunner instance;

        private CanvasGroup group;
        private Image fade;

        public static bool IsBusy { get; private set; }

        public static void Run(int buildIndex, SceneFlowConfig config)
        {
            if (IsBusy) return;
            var runner = GetOrCreate();
            IsBusy = true;
            runner.StartCoroutine(runner.Transition(buildIndex, config));
        }

        private static SceneTransitionRunner GetOrCreate()
        {
            if (instance != null) return instance;

            var go = new GameObject("[SceneTransition]");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            go.AddComponent<GraphicRaycaster>();
            instance = go.AddComponent<SceneTransitionRunner>();
            instance.group = go.AddComponent<CanvasGroup>();
            instance.group.alpha = 0f;
            instance.group.blocksRaycasts = false;
            instance.group.interactable = false;

            var fadeGo = new GameObject("Fade", typeof(RectTransform));
            fadeGo.transform.SetParent(go.transform, false);
            var rect = (RectTransform)fadeGo.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            instance.fade = fadeGo.AddComponent<Image>();
            instance.fade.raycastTarget = true;
            return instance;
        }

        private IEnumerator Transition(int buildIndex, SceneFlowConfig config)
        {
            try
            {
                fade.color = config != null ? config.fadeColor : Color.black;
                group.blocksRaycasts = true; // swallows every click until the new scene has faded in
                yield return FadeTo(1f, config != null ? config.fadeOutSeconds : 0.3f);

                var op = SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Single);
                if (op == null)
                {
                    Debug.LogError($"[SceneFlow] Failed to start loading scene #{buildIndex}.");
                    GamePause.ReleaseForSceneChange();
                    yield break;
                }
                op.allowSceneActivation = false;
                while (op.progress < 0.9f) yield return null;

                GamePause.ReleaseForSceneChange();
                op.allowSceneActivation = true;
                while (!op.isDone) yield return null;

                if (config == null || config.resetTimeScaleOnSceneLoad) Time.timeScale = 1f;
                yield return null; // let the new scene run Start() behind the fade
                yield return FadeTo(0f, config != null ? config.fadeInSeconds : 0.3f);
            }
            finally
            {
                group.alpha = 0f;
                group.blocksRaycasts = false;
                IsBusy = false;
            }
        }

        private IEnumerator FadeTo(float target, float seconds)
        {
            float start = group.alpha;
            if (seconds <= 0f)
            {
                group.alpha = target;
                yield break;
            }
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(start, target, t / seconds);
                yield return null;
            }
            group.alpha = target;
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
                IsBusy = false;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            IsBusy = false;
        }
    }
}
