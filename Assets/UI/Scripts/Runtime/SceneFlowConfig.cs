using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PenguinGame
{
    /// <summary>
    /// The scene references used by the game flow:
    /// MainMenu -> OpeningCutscene -> the levels in story order -> EndingCutscene -> MainMenu.
    /// With the team's scenes: Scene_01_Snow -> Scene_02_Cave -> Scene_03_Beach.
    /// The asset lives at Resources/PenguinGame/SceneFlowConfig so SceneFlow can load it from any scene.
    /// Point the fields at the team's scenes; nothing else needs to change.
    /// </summary>
    [CreateAssetMenu(menuName = "Penguin Game/Scene Flow Config", fileName = "SceneFlowConfig")]
    public class SceneFlowConfig : ScriptableObject
    {
        [Serializable]
        public class Level
        {
            [Tooltip("Stable id written to the save. Keep it unchanged after release, even if the scene is renamed.")]
            public string levelId = "";
            [Tooltip("Shown on the main menu next to Continue.")]
            public string displayName = "";
            public SceneReference scene = new SceneReference();
        }

        [Header("Menus and cutscenes")]
        public SceneReference mainMenu = new SceneReference();
        public SceneReference openingCutscene = new SceneReference();
        public SceneReference endingCutscene = new SceneReference();

        [Header("Gameplay levels in story order (a new game starts at the first one)")]
        public List<Level> levels = new List<Level>();

        [Tooltip("Level id loaded when the player falls into the hole at the end of Level 1.")]
        public string holeLeadsToLevelId = "Level02_Cave";

        [Header("Save")]
        [Tooltip("PlayerPrefs key that stores the last reached level id. Game-specific, so it cannot clash with other projects.")]
        public string saveKey = ProgressSave.DefaultKey;

        [Header("Transitions")]
        [Min(0f)] public float fadeOutSeconds = 0.3f;
        [Min(0f)] public float fadeInSeconds = 0.3f;
        public Color fadeColor = new Color(0.03f, 0.06f, 0.14f, 1f);
        [Tooltip("Sets Time.timeScale to 1 after each scene load, so a new scene never starts frozen or in slow motion.")]
        public bool resetTimeScaleOnSceneLoad = true;

        public Level FirstLevel => levels.Count > 0 ? levels[0] : null;

        public Level FindLevel(string levelId)
        {
            if (string.IsNullOrEmpty(levelId)) return null;
            foreach (var level in levels)
                if (level != null && string.Equals(level.levelId, levelId, StringComparison.Ordinal)) return level;
            return null;
        }

        public Level FindLevel(Scene scene)
        {
            foreach (var level in levels)
                if (level != null && level.scene.Matches(scene)) return level;
            return null;
        }

        /// <summary>The level whose scene has this name or path, for example the target of a scene portal.</summary>
        public Level FindLevelByScene(string sceneNameOrPath)
        {
            foreach (var level in levels)
                if (level != null && level.scene.Matches(sceneNameOrPath)) return level;
            return null;
        }

        /// <summary>Lists configuration problems (missing scenes, scenes not in the build list, duplicate ids).</summary>
        public List<string> Validate()
        {
            var problems = new List<string>();
            Check(mainMenu, "Main Menu", problems);
            Check(openingCutscene, "Opening Cutscene", problems);
            Check(endingCutscene, "Ending Cutscene", problems);
            if (levels.Count == 0) problems.Add("No gameplay levels are configured.");
            var ids = new HashSet<string>();
            foreach (var level in levels)
            {
                if (level == null) { problems.Add("A level entry is empty."); continue; }
                if (string.IsNullOrEmpty(level.levelId)) problems.Add("A level has no id.");
                else if (!ids.Add(level.levelId)) problems.Add($"Duplicate level id '{level.levelId}'.");
                Check(level.scene, $"Level '{level.levelId}'", problems);
            }
            if (FindLevel(holeLeadsToLevelId) == null) problems.Add($"'Hole Leads To Level Id' = '{holeLeadsToLevelId}' does not match any level id.");
            if (string.IsNullOrEmpty(saveKey)) problems.Add("Save key is empty.");
            return problems;
        }

        private static void Check(SceneReference reference, string label, List<string> problems)
        {
            if (reference == null || !reference.IsAssigned) problems.Add($"{label}: no scene assigned.");
            else if (!reference.IsLoadable) problems.Add($"{label}: scene '{reference}' is not in the build scene list.");
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            mainMenu?.EditorSync();
            openingCutscene?.EditorSync();
            endingCutscene?.EditorSync();
            foreach (var level in levels) level?.scene?.EditorSync();
        }
#endif
    }
}
