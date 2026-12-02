using System;
using UnityEngine;

namespace PenguinGame
{
    /// <summary>
    /// Global pause state. Pausing stores the current Time.timeScale, sets it to 0 and pauses audio.
    /// Resuming restores the stored value. SceneFlow releases the pause right before every scene change.
    /// Gameplay scripts that read input in Update (which still runs at timeScale 0) should skip input while
    /// <see cref="GameplayInputBlocked"/> is true.
    /// </summary>
    public static class GamePause
    {
        /// <summary>Pause AudioListener while paused. UI sounds that must keep playing should set AudioSource.ignoreListenerPause.</summary>
        public static bool PauseAudio = true;

        private static float timeScaleBeforePause = 1f;
        private static bool audioPausedByUs;
        private static bool audioPausedBefore;
        private static int resumedFrame = -1;

        public static bool IsPaused { get; private set; }

        /// <summary>The Time.timeScale that was active when the game was paused (restored on resume).</summary>
        public static float TimeScaleBeforePause => timeScaleBeforePause;

        /// <summary>Raised with true when the game pauses and false when it resumes.</summary>
        public static event Action<bool> PauseChanged;

        /// <summary>
        /// True while paused, during a scene transition, and on the frame the game resumes. That last frame matters because the key
        /// or click that closed the pause menu must not also make the penguin jump or attack.
        /// </summary>
        public static bool GameplayInputBlocked => IsPaused || SceneFlow.IsTransitioning || Time.frameCount == resumedFrame;

        public static bool Pause()
        {
            if (IsPaused) return false;
            timeScaleBeforePause = Time.timeScale;
            Time.timeScale = 0f;
            audioPausedByUs = PauseAudio;
            if (audioPausedByUs)
            {
                audioPausedBefore = AudioListener.pause;
                AudioListener.pause = true;
            }
            IsPaused = true;
            PauseChanged?.Invoke(true);
            return true;
        }

        public static bool Resume()
        {
            if (!IsPaused) return false;
            Time.timeScale = timeScaleBeforePause;
            if (audioPausedByUs) AudioListener.pause = audioPausedBefore;
            audioPausedByUs = false;
            IsPaused = false;
            resumedFrame = Time.frameCount;
            PauseChanged?.Invoke(false);
            return true;
        }

        /// <summary>Called by SceneFlow before a scene changes, so the next scene never starts frozen.</summary>
        public static void ReleaseForSceneChange() => Resume();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsPaused = false;
            timeScaleBeforePause = 1f;
            audioPausedByUs = false;
            resumedFrame = -1;
            PauseChanged = null;
        }
    }
}
