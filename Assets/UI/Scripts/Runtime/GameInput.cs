using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PenguinGame
{
    /// <summary>
    /// Small input facade that works with the Input System package, the legacy Input Manager, or both.
    /// Pause = Escape (or gamepad Start).
    /// If the team has its own input actions, call PauseMenuController.TogglePause() from them instead and
    /// untick "Escape Toggles Pause" on the prefab.
    /// </summary>
    public static class GameInput
    {
#if ENABLE_INPUT_SYSTEM
        private static InputAction pauseAction;

        private static void EnsureActions()
        {
            if (pauseAction != null) return;
            pauseAction = new InputAction("Pause", InputActionType.Button);
            pauseAction.AddBinding("<Keyboard>/escape");
            pauseAction.AddBinding("<Gamepad>/start");
            pauseAction.Enable();
        }
#endif

        public static bool PausePressedThisFrame()
        {
            bool pressed = false;
#if ENABLE_INPUT_SYSTEM
            EnsureActions();
            pressed |= pauseAction.WasPressedThisFrame();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed |= Input.GetKeyDown(KeyCode.Escape);
#endif
            return pressed;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
#if ENABLE_INPUT_SYSTEM
            pauseAction?.Dispose();
            pauseAction = null;
#endif
        }
    }
}
