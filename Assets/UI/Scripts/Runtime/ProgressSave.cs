using System;
using UnityEngine;

namespace PenguinGame
{
    /// <summary>Storage used by <see cref="ProgressSave"/>. Implement it to route progress into the team's own save system.</summary>
    public interface IProgressStore
    {
        bool TryGetLastLevel(out string levelId);
        void SetLastLevel(string levelId);
        void Clear();
    }

    /// <summary>Default store: one PlayerPrefs string under a game-specific key, written to disk immediately.</summary>
    public sealed class PlayerPrefsProgressStore : IProgressStore
    {
        private readonly string key;

        public PlayerPrefsProgressStore(string key)
        {
            this.key = string.IsNullOrEmpty(key) ? ProgressSave.DefaultKey : key;
        }

        public string Key => key;

        public bool TryGetLastLevel(out string levelId)
        {
            levelId = PlayerPrefs.GetString(key, string.Empty);
            return !string.IsNullOrEmpty(levelId);
        }

        public void SetLastLevel(string levelId)
        {
            PlayerPrefs.SetString(key, levelId);
            PlayerPrefs.Save();
        }

        public void Clear()
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Remembers the last level the player successfully entered, so Continue can load the beginning of that level.
    /// SceneFlow updates it whenever a configured level scene finishes loading, sets it to Level 1 on a new game,
    /// and clears it after the final ending shot. Quitting from the pause menu leaves it unchanged.
    /// To use the team's save system instead: <c>ProgressSave.Store = new MyTeamSaveAdapter();</c>
    /// </summary>
    public static class ProgressSave
    {
        public const string DefaultKey = "UntilWeMeetAgain.Progress.LastLevelId";

        private static IProgressStore store;

        /// <summary>Raised after the saved level changes (null when cleared).</summary>
        public static event Action<string> Changed;

        public static IProgressStore Store
        {
            get
            {
                if (store == null)
                {
                    var config = SceneFlow.Config;
                    store = new PlayerPrefsProgressStore(config != null ? config.saveKey : DefaultKey);
                }
                return store;
            }
            set => store = value;
        }

        public static bool HasProgress => TryGetLastLevel(out _);

        public static bool TryGetLastLevel(out string levelId) => Store.TryGetLastLevel(out levelId);

        public static void SetLastLevel(string levelId)
        {
            if (string.IsNullOrEmpty(levelId)) return;
            Store.SetLastLevel(levelId);
            Changed?.Invoke(levelId);
        }

        public static void Clear()
        {
            Store.Clear();
            Changed?.Invoke(null);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            store = null;
            Changed = null;
        }
    }
}
