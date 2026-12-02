using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PenguinGame
{
    /// <summary>Helpers for keyboard/gamepad selection, shared by the main menu, the pause menu and the cutscenes.</summary>
    public static class UISelection
    {
        public static void Select(Selectable selectable)
        {
            var es = EventSystem.current;
            if (es == null || selectable == null) return;
            es.SetSelectedGameObject(null);
            es.SetSelectedGameObject(selectable.gameObject);
        }

        public static void Clear()
        {
            var es = EventSystem.current;
            if (es != null) es.SetSelectedGameObject(null);
        }

        /// <summary>
        /// Restores a selection when the current one is empty, hidden, non-interactable or outside the allowed list.
        /// This happens, for example, after a mouse click on empty space, and it keeps arrow keys and Enter working.
        /// </summary>
        public static void KeepSelectionWithin(Selectable fallback, params Selectable[] allowed)
        {
            var es = EventSystem.current;
            if (es == null) return;
            var current = es.currentSelectedGameObject;
            if (current != null && current.activeInHierarchy)
            {
                var selectable = current.GetComponent<Selectable>();
                if (selectable != null && selectable.IsInteractable())
                {
                    foreach (var candidate in allowed)
                        if (candidate == selectable) return;
                }
            }
            if (fallback != null && fallback.IsInteractable() && fallback.gameObject.activeInHierarchy)
            {
                Select(fallback);
                return;
            }
            foreach (var candidate in allowed)
            {
                if (candidate != null && candidate.IsInteractable() && candidate.gameObject.activeInHierarchy)
                {
                    Select(candidate);
                    return;
                }
            }
        }

        /// <summary>Wires explicit up/down navigation (with wrap-around) through the interactable buttons in order.</summary>
        public static void WireVertical(params Selectable[] items)
        {
            var active = new System.Collections.Generic.List<Selectable>();
            foreach (var item in items)
                if (item != null && item.IsInteractable() && item.gameObject.activeInHierarchy) active.Add(item);

            foreach (var item in items)
            {
                if (item == null) continue;
                var nav = new Navigation { mode = Navigation.Mode.Explicit };
                int index = active.IndexOf(item);
                if (index >= 0 && active.Count > 1)
                {
                    nav.selectOnUp = active[(index - 1 + active.Count) % active.Count];
                    nav.selectOnDown = active[(index + 1) % active.Count];
                }
                item.navigation = nav;
            }
        }
    }
}
