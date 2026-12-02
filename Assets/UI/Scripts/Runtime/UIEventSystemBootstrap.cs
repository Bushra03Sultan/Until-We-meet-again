using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace PenguinGame
{
    /// <summary>
    /// Makes sure the scene has an EventSystem with the input module that matches the project's input handling.
    /// The menu scenes and the PauseMenu prefab do not ship their own EventSystem, so they merge cleanly into
    /// projects that use either the Input System package or the legacy Input Manager. An existing EventSystem is reused as is.
    /// </summary>
    public static class UIEventSystemBootstrap
    {
        public static EventSystem Ensure()
        {
            var current = EventSystem.current;
            if (current != null) return current;
            current = Object.FindAnyObjectByType<EventSystem>();
            if (current != null) return current;

            var go = new GameObject("EventSystem (auto)");
            current = go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            var module = go.AddComponent<InputSystemUIInputModule>();
            if (module.actionsAsset == null) module.AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
            return current;
        }
    }
}
