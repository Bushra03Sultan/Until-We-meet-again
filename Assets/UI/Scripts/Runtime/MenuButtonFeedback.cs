using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PenguinGame
{
    /// <summary>
    /// Makes the selected button obvious for both mouse and keyboard players: hovering selects the button, the selected button
    /// shows a bobbing arrow marker and a highlighted label, and disabled buttons get a muted label.
    /// The Button's own Sprite Swap transition shows the highlighted sprite.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class MenuButtonFeedback : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        [SerializeField] private RectTransform selectionMarker;
        [SerializeField] private Text label;
        [SerializeField] private Color labelNormal = new Color(0.93f, 0.97f, 1f);
        [SerializeField] private Color labelSelected = new Color(1f, 0.82f, 0.4f);
        [SerializeField] private Color labelDisabled = new Color(0.55f, 0.6f, 0.68f);
        [Tooltip("Hovering with the mouse selects the button, so mouse and keyboard share one visible selection.")]
        [SerializeField] private bool selectOnHover = true;
        [SerializeField] private float markerBobPixels = 6f;

        private Selectable selectable;
        private bool selected;
        private bool lastInteractable;
        private Vector2 markerHome;

        public bool ShowsSelection => selectionMarker != null && selectionMarker.gameObject.activeSelf;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            if (selectionMarker != null) markerHome = selectionMarker.anchoredPosition;
        }

        private void OnEnable()
        {
            var es = EventSystem.current;
            selected = es != null && es.currentSelectedGameObject == gameObject;
            Refresh();
        }

        private void OnDisable()
        {
            selected = false;
            Refresh();
        }

        public void OnSelect(BaseEventData eventData)
        {
            selected = true;
            Refresh();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            selected = false;
            Refresh();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!selectOnHover || selectable == null || !selectable.IsInteractable()) return;
            var es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject != gameObject) es.SetSelectedGameObject(gameObject);
        }

        private void Update()
        {
            if (selectable != null && selectable.IsInteractable() != lastInteractable) Refresh();
            if (selectionMarker != null && selectionMarker.gameObject.activeSelf)
            {
                float offset = Mathf.Round(Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) * markerBobPixels / 2f) * 2f;
                selectionMarker.anchoredPosition = markerHome + new Vector2(-offset, 0f);
            }
        }

        private void Refresh()
        {
            if (selectable == null) selectable = GetComponent<Selectable>();
            bool interactable = selectable != null && selectable.IsInteractable();
            lastInteractable = interactable;
            bool show = selected && interactable && isActiveAndEnabled;
            if (selectionMarker != null) selectionMarker.gameObject.SetActive(show);
            if (label != null) label.color = !interactable ? labelDisabled : show ? labelSelected : labelNormal;
        }
    }
}
