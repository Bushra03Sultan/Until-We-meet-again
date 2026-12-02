using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PenguinGame
{
    /// <summary>One cutscene shot: an illustration and a short caption, both editable in the Inspector.</summary>
    [Serializable]
    public class CutsceneShot
    {
        public Sprite image;
        [TextArea(2, 4)] public string caption = "";
    }

    public enum CutsceneEndAction
    {
        /// <summary>Opening: the last button reads "Start Level" and loads the beginning of Level 1.</summary>
        StartFirstLevel,
        /// <summary>Ending: the last button reads "Back to Main Menu", clears the completed session and loads the main menu.</summary>
        CompleteSessionAndReturnToMainMenu
    }

    /// <summary>
    /// Reusable still-image cutscene, used by both the opening and the ending scenes. Next advances one shot; the last shot's
    /// button runs the end action. Clicks during a shot change are ignored, so a double click cannot skip a shot.
    /// </summary>
    public class CutsceneController : MonoBehaviour
    {
        [SerializeField] private List<CutsceneShot> shots = new List<CutsceneShot>();

        [Header("Wiring")]
        [SerializeField] private Image shotImage;
        [SerializeField] private Text captionText;
        [SerializeField] private Text counterText;
        [SerializeField] private Button nextButton;
        [SerializeField] private Text nextButtonLabel;
        [Tooltip("Faded out and in when the shot changes (the image and caption).")]
        [SerializeField] private CanvasGroup[] fadeGroups = Array.Empty<CanvasGroup>();

        [Header("Editable labels")]
        [SerializeField] private string nextLabel = "Next";
        [SerializeField] private string lastShotLabel = "Start Level";
        [SerializeField] private string counterFormat = "{0} / {1}";

        [Header("Flow")]
        [SerializeField] private CutsceneEndAction endAction = CutsceneEndAction.StartFirstLevel;
        [Tooltip("Lets SceneFlow choose the first shot. The ending uses it when gameplay already showed the thank-you or the question.")]
        [SerializeField] private bool acceptStartShotFromSceneFlow;
        [SerializeField, Min(0f)] private float shotFadeSeconds = 0.25f;

        private bool switching;
        private bool finished;

        public int CurrentIndex { get; private set; }
        public int ShotCount => shots.Count;
        public bool IsLastShot => CurrentIndex >= shots.Count - 1;
        public bool IsSwitching => switching;
        public Button NextButton => nextButton;
        public Image ShotImage => shotImage;
        public Text CaptionText => captionText;
        public Text CounterText => counterText;
        public Text NextButtonLabel => nextButtonLabel;
        public IReadOnlyList<CutsceneShot> Shots => shots;

        private void Awake()
        {
            UIEventSystemBootstrap.Ensure();
        }

        private void Start()
        {
            int start = acceptStartShotFromSceneFlow ? SceneFlow.ConsumeCutsceneStartShot() : 0;
            Show(Mathf.Clamp(start, 0, Mathf.Max(0, shots.Count - 1)));
            UISelection.Select(nextButton);
        }

        private void Update()
        {
            if (!finished) UISelection.KeepSelectionWithin(nextButton, nextButton);
        }

        /// <summary>Wired to the Next / Start Level / Back to Main Menu button.</summary>
        public void OnNextPressed()
        {
            if (switching || finished || SceneFlow.IsTransitioning) return;
            if (shots.Count == 0 || IsLastShot) Finish();
            else StartCoroutine(SwitchTo(CurrentIndex + 1));
        }

        private void Finish()
        {
            bool started = endAction == CutsceneEndAction.StartFirstLevel
                ? SceneFlow.StartFirstLevel()
                : SceneFlow.CompleteSessionAndReturnToMainMenu();
            if (started) finished = true;
        }

        private IEnumerator SwitchTo(int index)
        {
            switching = true;
            float half = shotFadeSeconds * 0.5f;
            yield return FadeGroups(1f, 0f, half);
            Show(index);
            yield return FadeGroups(0f, 1f, half);
            switching = false;
        }

        private IEnumerator FadeGroups(float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                SetGroupsAlpha(Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            SetGroupsAlpha(to);
        }

        private void SetGroupsAlpha(float alpha)
        {
            foreach (var group in fadeGroups)
                if (group != null) group.alpha = alpha;
        }

        private void Show(int index)
        {
            CurrentIndex = index;
            var shot = shots.Count > 0 ? shots[index] : null;
            if (shotImage != null)
            {
                shotImage.sprite = shot?.image;
                shotImage.enabled = shot?.image != null;
            }
            if (captionText != null) captionText.text = shot?.caption ?? string.Empty;
            if (counterText != null) counterText.text = shots.Count > 0 ? string.Format(counterFormat, index + 1, shots.Count) : string.Empty;
            if (nextButtonLabel != null) nextButtonLabel.text = shots.Count == 0 || IsLastShot ? lastShotLabel : nextLabel;
        }
    }
}
