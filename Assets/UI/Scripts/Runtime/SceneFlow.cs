using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PenguinGame
{
    /// <summary>Where the ending cutscene starts. Skip a beat only if gameplay already showed it, so every beat plays once and in order.</summary>
    public enum EndingEntry
    {
        /// <summary>Shot 1: the colony thanks the hero on the beach (default).</summary>
        FromThanks = 0,
        /// <summary>Shot 2: gameplay already showed the thank-you; start with the question about the missing friend.</summary>
        FromQuestion = 1,
        /// <summary>Shot 3: gameplay already showed the thank-you and the question; start with the reveal.</summary>
        FromReveal = 2
    }

    /// <summary>
    /// The single entry point for changing scenes:
    /// MainMenu -> OpeningCutscene -> Scene_01_Snow -> Scene_02_Cave -> Scene_03_Beach -> EndingCutscene -> MainMenu.
    /// Every call validates the target scene first, ignores requests while a transition is running (no overlapping loads
    /// from repeated clicks), releases the pause state before the scene changes and fades in and out with unscaled time.
    /// All methods return true when a transition was started.
    ///
    /// Integration points for gameplay code:
    ///   SceneFlow.OnPlayerFellIntoHole()        - Level 1 hole -> start of Level 2   (or use the HoleTrigger2D component)
    ///   SceneFlow.LoadLevelForScene(name)       - a portal to another level scene    (the team's ScenePortal calls it)
    ///   SceneFlow.OnSealDefeated(EndingEntry)   - seal defeated -> Ending Cutscene  (or use the SealDefeatedHandoff component)
    /// </summary>
    public static class SceneFlow
    {
        public const string ConfigResourcePath = "PenguinGame/SceneFlowConfig";

        private static SceneFlowConfig config;
        private static int pendingCutsceneStartShot;

        /// <summary>Raised when a transition starts, with the target scene name.</summary>
        public static event Action<string> TransitionStarted;

        /// <summary>Raised after a configured level scene has loaded and the save has been updated, with the level id.</summary>
        public static event Action<string> LevelEntered;

        public static SceneFlowConfig Config
        {
            get
            {
                if (config == null) config = Resources.Load<SceneFlowConfig>(ConfigResourcePath);
                return config;
            }
            set => config = value;
        }

        public static bool IsTransitioning => SceneTransitionRunner.IsBusy;

        // ------------------------------------------------------------------ main menu

        /// <summary>True when there is a save and its level is configured and loadable.</summary>
        public static bool CanContinue(out SceneFlowConfig.Level level)
        {
            level = null;
            var cfg = Config;
            if (cfg == null || !ProgressSave.TryGetLastLevel(out string levelId)) return false;
            level = cfg.FindLevel(levelId);
            return level != null && level.scene.IsLoadable;
        }

        /// <summary>Start: begins a new session at Level 1 and plays the opening cutscene.</summary>
        public static bool StartNewGame()
        {
            if (!CanStartTransition(nameof(StartNewGame))) return false;
            var first = Config.FirstLevel;
            if (first == null || !first.scene.IsLoadable)
            {
                Debug.LogError("[SceneFlow] Cannot start a new game: the first level is missing from the config or the build scene list. The save was not changed.");
                return false;
            }
            SceneReference target = Config.openingCutscene;
            if (!target.IsLoadable)
            {
                Debug.LogWarning("[SceneFlow] The opening cutscene is not in the build scene list; starting Level 1 directly.");
                target = first.scene;
            }
            ProgressSave.SetLastLevel(first.levelId);
            return Go(target);
        }

        /// <summary>Continue: loads the beginning of the most recently saved level.</summary>
        public static bool ContinueGame()
        {
            if (!CanStartTransition(nameof(ContinueGame))) return false;
            if (!CanContinue(out var level))
            {
                Debug.LogWarning("[SceneFlow] Continue ignored: there is no save, or the saved level cannot be loaded.");
                return false;
            }
            return Go(level.scene);
        }

        /// <summary>Back to the main menu without touching the save (used by the pause menu's Quit).</summary>
        public static bool ReturnToMainMenu()
        {
            if (!CanStartTransition(nameof(ReturnToMainMenu))) return false;
            if (!Config.mainMenu.IsLoadable)
            {
                Debug.LogError("[SceneFlow] The main menu scene is not in the build scene list.");
                return false;
            }
            return Go(Config.mainMenu);
        }

        // ------------------------------------------------------------------ cutscenes

        /// <summary>Last opening shot: loads the beginning of Level 1.</summary>
        public static bool StartFirstLevel()
        {
            if (!CanStartTransition(nameof(StartFirstLevel))) return false;
            var first = Config.FirstLevel;
            if (first == null || !first.scene.IsLoadable)
            {
                Debug.LogError("[SceneFlow] The first level is missing from the config or the build scene list.");
                return false;
            }
            return Go(first.scene);
        }

        /// <summary>Last ending shot: the session is complete, so the save is cleared and the main menu loads.</summary>
        public static bool CompleteSessionAndReturnToMainMenu()
        {
            if (!CanStartTransition(nameof(CompleteSessionAndReturnToMainMenu))) return false;
            if (!Config.mainMenu.IsLoadable)
            {
                Debug.LogError("[SceneFlow] The main menu scene is not in the build scene list. The save was not cleared.");
                return false;
            }
            ProgressSave.Clear();
            return Go(Config.mainMenu);
        }

        /// <summary>Read by the ending CutsceneController to pick its first shot. Resets to 0 after reading.</summary>
        public static int ConsumeCutsceneStartShot()
        {
            int value = pendingCutsceneStartShot;
            pendingCutsceneStartShot = 0;
            return value;
        }

        // ------------------------------------------------------------------ gameplay integration points

        /// <summary>INTEGRATION POINT 1: call when the player falls into the hole at the end of Level 1. Loads the start of Level 2.</summary>
        public static bool OnPlayerFellIntoHole() => LoadLevel(Config != null ? Config.holeLeadsToLevelId : null);

        /// <summary>
        /// INTEGRATION POINT 2: call once the seal is defeated. Loads the ending cutscene.
        /// Pass a later <see cref="EndingEntry"/> if the beach gameplay already shows the thank-you or the question about the friend.
        /// </summary>
        public static bool OnSealDefeated(EndingEntry entry = EndingEntry.FromThanks)
        {
            if (!CanStartTransition(nameof(OnSealDefeated))) return false;
            if (!Config.endingCutscene.IsLoadable)
            {
                Debug.LogError("[SceneFlow] The ending cutscene scene is not in the build scene list.");
                return false;
            }
            pendingCutsceneStartShot = (int)entry;
            if (Go(Config.endingCutscene)) return true;
            pendingCutsceneStartShot = 0;
            return false;
        }

        /// <summary>Loads the beginning of a configured level by id.</summary>
        public static bool LoadLevel(string levelId)
        {
            if (!CanStartTransition(nameof(LoadLevel))) return false;
            var level = Config.FindLevel(levelId);
            if (level == null || !level.scene.IsLoadable)
            {
                Debug.LogError($"[SceneFlow] Level '{levelId}' is not configured or its scene is not in the build scene list.");
                return false;
            }
            return Go(level.scene);
        }

        /// <summary>True when the scene (name or asset path) is one of the configured levels, so SceneFlow can load it.</summary>
        public static bool IsLevelScene(string sceneNameOrPath)
        {
            var cfg = Config;
            return cfg != null && cfg.FindLevelByScene(sceneNameOrPath) != null;
        }

        /// <summary>
        /// Loads the beginning of the configured level that uses this scene (name or asset path).
        /// The team's ScenePortal uses it, so walking through a portal gets the fade, the save and the double-trigger guard.
        /// </summary>
        public static bool LoadLevelForScene(string sceneNameOrPath)
        {
            if (!CanStartTransition(nameof(LoadLevelForScene))) return false;
            var level = Config.FindLevelByScene(sceneNameOrPath);
            if (level == null)
            {
                Debug.LogError($"[SceneFlow] No configured level uses the scene '{sceneNameOrPath}'.");
                return false;
            }
            return LoadLevel(level.levelId);
        }

        /// <summary>Restart from the pause menu: reloads the active level from its beginning.</summary>
        public static bool RestartCurrentLevel()
        {
            if (!CanStartTransition(nameof(RestartCurrentLevel))) return false;
            var active = SceneManager.GetActiveScene();
            if (active.buildIndex < 0)
            {
                Debug.LogError($"[SceneFlow] Cannot restart '{active.name}': it is not in the build scene list.");
                return false;
            }
            return Go(active.buildIndex, active.name);
        }

        // ------------------------------------------------------------------ internals

        private static bool CanStartTransition(string request)
        {
            if (Config == null)
            {
                Debug.LogError($"[SceneFlow] No SceneFlowConfig found at Resources/{ConfigResourcePath}.");
                return false;
            }
            if (IsTransitioning)
            {
                Debug.Log($"[SceneFlow] Ignored {request}: a scene transition is already running.");
                return false;
            }
            return true;
        }

        private static bool Go(SceneReference reference) => Go(reference.BuildIndex, reference.Name);

        private static bool Go(int buildIndex, string label)
        {
            if (buildIndex < 0 || IsTransitioning) return false;
            TransitionStarted?.Invoke(label);
            SceneTransitionRunner.Run(buildIndex, Config);
            return true;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var cfg = Config;
            if (cfg == null) return;
            var level = cfg.FindLevel(scene);
            if (level == null) return;
            ProgressSave.SetLastLevel(level.levelId);
            LevelEntered?.Invoke(level.levelId);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            config = null;
            pendingCutsceneStartShot = 0;
            TransitionStarted = null;
            LevelEntered = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void HookSceneLoaded()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
    }
}
