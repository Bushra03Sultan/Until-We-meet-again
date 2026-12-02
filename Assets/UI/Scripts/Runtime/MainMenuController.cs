using UnityEngine;
using UnityEngine.UI;

namespace PenguinGame
{
    /// <summary>
    /// Main menu: Start, Continue and Exit. Each Button's OnClick calls the matching public method, so the wiring shows in the Inspector.
    /// Continue is disabled, both visually and functionally, when there is no save or the saved level cannot be loaded.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Editable text")]
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [Tooltip("Optional line under Continue that names the saved level.")]
        [SerializeField] private Text continueInfoText;
        [SerializeField] private string continueInfoFormat = "Saved: {0}";

        [Header("Buttons")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button exitButton;
        [Tooltip("Fades the whole Continue button (sprite and label) when it is unavailable.")]
        [SerializeField] private CanvasGroup continueGroup;
        [SerializeField, Range(0f, 1f)] private float unavailableAlpha = 0.6f;

        private bool leaving;

        public Button StartButton => startButton;
        public Button ContinueButton => continueButton;
        public Button ExitButton => exitButton;
        public Text TitleText => titleText;
        public Text SubtitleText => subtitleText;

        private Button DefaultButton => continueButton != null && continueButton.interactable ? continueButton : startButton;

        private void Awake()
        {
            UIEventSystemBootstrap.Ensure();
            // The menu must never inherit a frozen game (for example when the team loads it directly while paused).
            if (GamePause.IsPaused) GamePause.ReleaseForSceneChange();
            if (Time.timeScale <= 0f) Time.timeScale = 1f;
        }

        private void OnEnable()
        {
            leaving = false;
            RefreshContinueButton();
        }

        private void Start()
        {
            UISelection.Select(DefaultButton);
        }

        private void Update()
        {
            if (!leaving) UISelection.KeepSelectionWithin(DefaultButton, startButton, continueButton, exitButton);
        }

        /// <summary>Re-reads the save and enables or disables Continue.</summary>
        public void RefreshContinueButton()
        {
            bool canContinue = SceneFlow.CanContinue(out var level);
            if (continueButton != null) continueButton.interactable = canContinue;
            if (continueGroup != null) continueGroup.alpha = canContinue ? 1f : unavailableAlpha;
            if (continueInfoText != null)
            {
                string label = canContinue ? (string.IsNullOrEmpty(level.displayName) ? level.levelId : level.displayName) : null;
                continueInfoText.text = canContinue ? string.Format(continueInfoFormat, label) : string.Empty;
            }
            UISelection.WireVertical(startButton, continueButton, exitButton);
        }

        public void OnStartPressed()
        {
            if (leaving || SceneFlow.IsTransitioning) return;
            if (SceneFlow.StartNewGame()) leaving = true;
        }

        public void OnContinuePressed()
        {
            if (leaving || SceneFlow.IsTransitioning) return;
            if (continueButton != null && !continueButton.interactable) return;
            if (SceneFlow.ContinueGame()) leaving = true;
            else RefreshContinueButton();
        }

        public void OnExitPressed()
        {
            if (leaving) return;
            Debug.Log("[MainMenu] Exit pressed: calling Application.Quit(). In the Editor this also stops Play Mode.");
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
