using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PenguinGame
{
    /// <summary>
    /// Root of the PauseMenu prefab. Drop the prefab into each gameplay level.
    /// The pause button sits in the top-right corner. Clicking it or pressing Escape opens a centered panel over a translucent
    /// dimming layer, with Resume, Restart and Quit. While the menu is open, the game is frozen by <see cref="GamePause"/>
    /// (Time.timeScale = 0, audio paused, gameplay input blocked) and the listed behaviours are disabled.
    /// </summary>
    public class PauseMenuController : MonoBehaviour
    {
        [Header("Wiring (inside the prefab)")]
        [SerializeField] private Button pauseButton;
        [SerializeField] private GameObject overlay;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button quitButton;

        [Header("Layout")]
        [Tooltip("Moves the pause button away from the top-right corner (reference pixels at 1920x1080), for example to clear the team's HUD.")]
        [SerializeField] private Vector2 pauseButtonHudOffset = Vector2.zero;

        [Header("Input")]
        [Tooltip("Escape (or gamepad Start) opens and closes the menu. Untick it if the team's input actions call TogglePause() instead.")]
        [SerializeField] private bool escapeTogglesPause = true;

        [Header("Gameplay to freeze")]
        [Tooltip("Scripts to disable while paused. Use it for logic that keeps running at timeScale 0, such as code that reads input in Update, " +
                 "uses unscaled time, or a PlayerInput component.")]
        [SerializeField] private List<Behaviour> disableWhilePaused = new List<Behaviour>();

        [Header("Events")]
        public UnityEvent onPaused = new UnityEvent();
        public UnityEvent onResumed = new UnityEvent();

        private readonly List<Behaviour> disabledByMenu = new List<Behaviour>();
        private bool pausedByMenu;
        private bool leaving;

        public bool IsOpen => overlay != null && overlay.activeSelf;
        public Button PauseButton => pauseButton;
        public Button ResumeButton => resumeButton;
        public Button RestartButton => restartButton;
        public Button QuitButton => quitButton;

        private void Awake()
        {
            UIEventSystemBootstrap.Ensure();
            if (overlay != null) overlay.SetActive(false);
            if (pauseButton != null)
            {
                pauseButton.navigation = new Navigation { mode = Navigation.Mode.None };
                var rect = (RectTransform)pauseButton.transform;
                rect.anchoredPosition += new Vector2(-pauseButtonHudOffset.x, -pauseButtonHudOffset.y);
            }
        }

        private void Update()
        {
            if (leaving || SceneFlow.IsTransitioning) return;
            if (escapeTogglesPause && GameInput.PausePressedThisFrame())
            {
                TogglePause();
                return;
            }
            if (IsOpen) UISelection.KeepSelectionWithin(resumeButton, resumeButton, restartButton, quitButton);
        }

        public void TogglePause()
        {
            if (IsOpen) Resume();
            else Pause();
        }

        /// <summary>Opens the pause menu (wired to the pause button).</summary>
        public void Pause()
        {
            if (IsOpen || leaving || SceneFlow.IsTransitioning) return;
            pausedByMenu = GamePause.Pause();
            disabledByMenu.Clear();
            foreach (var behaviour in disableWhilePaused)
            {
                if (behaviour != null && behaviour.enabled)
                {
                    behaviour.enabled = false;
                    disabledByMenu.Add(behaviour);
                }
            }
            overlay.SetActive(true);
            if (pauseButton != null) pauseButton.gameObject.SetActive(false);
            // Wired after the overlay is visible: navigation only links buttons that are active and interactable.
            UISelection.WireVertical(resumeButton, restartButton, quitButton);
            UISelection.Select(resumeButton);
            onPaused.Invoke();
        }

        /// <summary>Resume: closes the overlay and continues from the exact moment of pausing.</summary>
        public void Resume()
        {
            if (!IsOpen || leaving) return;
            overlay.SetActive(false);
            if (pauseButton != null) pauseButton.gameObject.SetActive(true);
            // Re-enabled one frame later, so the click or key that pressed Resume is not also read by gameplay scripts
            // that poll Input in Update (for example an attack on left click, or a jump on Space).
            if (disabledByMenu.Count > 0) StartCoroutine(ReenableNextFrame(new List<Behaviour>(disabledByMenu)));
            disabledByMenu.Clear();
            if (pausedByMenu) GamePause.Resume();
            pausedByMenu = false;
            // Nothing stays selected, so Space/Enter in gameplay cannot press a hidden UI button.
            UISelection.Clear();
            onResumed.Invoke();
        }

        /// <summary>Restart: reloads the current level from its beginning. SceneFlow releases the pause before the scene changes.</summary>
        public void Restart()
        {
            if (!IsOpen || leaving) return;
            if (SceneFlow.RestartCurrentLevel()) leaving = true;
        }

        /// <summary>Quit: returns to the main menu. Saved progress is kept.</summary>
        public void QuitToMainMenu()
        {
            if (!IsOpen || leaving) return;
            if (SceneFlow.ReturnToMainMenu()) leaving = true;
        }

        private System.Collections.IEnumerator ReenableNextFrame(List<Behaviour> behaviours)
        {
            yield return null;
            foreach (var behaviour in behaviours)
            {
                if (behaviour == null) continue;
                // Paused again within that frame: keep them disabled, and remember to re-enable them on the next Resume.
                if (IsOpen) { if (!disabledByMenu.Contains(behaviour)) disabledByMenu.Add(behaviour); }
                else behaviour.enabled = true;
            }
        }

        private void OnDestroy()
        {
            // Safety net if the level is unloaded by other code while the menu is open.
            if (pausedByMenu && GamePause.IsPaused) GamePause.Resume();
        }
    }
}
