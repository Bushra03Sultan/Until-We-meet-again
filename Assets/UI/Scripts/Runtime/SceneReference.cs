using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PenguinGame
{
    /// <summary>
    /// A scene reference that can be edited in the Inspector. Drag a scene asset into "Scene Asset"; the stored path and name
    /// are what the game uses at runtime. A scene only counts as loadable when it is in the build scene list.
    /// </summary>
    [Serializable]
    public class SceneReference
    {
        [Tooltip("Drag the scene asset here. The path and name below update automatically in the Editor.")]
        [SerializeField] private UnityEngine.Object sceneAsset;
        [SerializeField] private string scenePath = "";
        [SerializeField] private string sceneName = "";

        public string ScenePath => scenePath;

        public string Name => !string.IsNullOrEmpty(sceneName)
            ? sceneName
            : System.IO.Path.GetFileNameWithoutExtension(scenePath ?? "");

        public bool IsAssigned => !string.IsNullOrEmpty(scenePath) || !string.IsNullOrEmpty(sceneName);

        /// <summary>Build index of the scene, or -1 when it is not in the build scene list.</summary>
        public int BuildIndex
        {
            get
            {
                if (!string.IsNullOrEmpty(scenePath))
                {
                    int byPath = SceneUtility.GetBuildIndexByScenePath(scenePath);
                    if (byPath >= 0) return byPath;
                }
                string name = Name;
                if (string.IsNullOrEmpty(name)) return -1;
                for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
                {
                    string path = SceneUtility.GetScenePathByBuildIndex(i);
                    if (string.Equals(System.IO.Path.GetFileNameWithoutExtension(path), name, StringComparison.OrdinalIgnoreCase))
                        return i;
                }
                return -1;
            }
        }

        /// <summary>True when the scene is assigned and registered in the build scene list.</summary>
        public bool IsLoadable => BuildIndex >= 0;

        public bool Matches(Scene scene)
        {
            if (!scene.IsValid()) return false;
            if (!string.IsNullOrEmpty(scenePath) && string.Equals(scene.path, scenePath, StringComparison.OrdinalIgnoreCase)) return true;
            return !string.IsNullOrEmpty(Name) && string.Equals(scene.name, Name, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>True when the text is this scene's name or its asset path (as used by SceneManager.LoadScene).</summary>
        public bool Matches(string sceneNameOrPath)
        {
            if (string.IsNullOrEmpty(sceneNameOrPath)) return false;
            if (!string.IsNullOrEmpty(scenePath) && string.Equals(scenePath, sceneNameOrPath, StringComparison.OrdinalIgnoreCase)) return true;
            string name = System.IO.Path.GetFileNameWithoutExtension(sceneNameOrPath);
            return !string.IsNullOrEmpty(Name) && string.Equals(Name, name, StringComparison.OrdinalIgnoreCase);
        }

        public override string ToString() => string.IsNullOrEmpty(scenePath) ? Name : scenePath;

#if UNITY_EDITOR
        /// <summary>Editor only: refreshes the stored path/name from the dragged scene asset (handles renamed or moved scenes).</summary>
        public void EditorSync()
        {
            if (sceneAsset == null) return;
            string path = UnityEditor.AssetDatabase.GetAssetPath(sceneAsset);
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)) return;
            scenePath = path;
            sceneName = System.IO.Path.GetFileNameWithoutExtension(path);
        }

        public static SceneReference FromPath(string path)
        {
            var reference = new SceneReference
            {
                sceneAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(path),
                scenePath = path,
                sceneName = System.IO.Path.GetFileNameWithoutExtension(path)
            };
            return reference;
        }
#endif
    }
}
