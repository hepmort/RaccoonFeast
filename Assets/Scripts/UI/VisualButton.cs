using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RaccoonFeast
{
    public class VisualButton : MonoBehaviour,
        ISelectHandler,
        IDeselectHandler,
        IPointerEnterHandler,
        IPointerExitHandler
    {
        [Header("References")]
        [SerializeField] private Selectable selectable;

        [Header("Visual")]
        [SerializeField] private GameObject selectedGO;

        [Header("Pointer")]
        [SerializeField] private bool selectOnPointerEnter = true;

        [Header("Behaviour")]
        [SerializeField] private bool keepSyncedWithEventSystem = true;

        private bool pointerInside;

        private void Reset()
        {
            selectable = GetComponent<Selectable>();
        }

        private void Awake()
        {
            if (selectable == null)
                selectable = GetComponent<Selectable>();

            RefreshVisual();
        }

        private void OnEnable()
        {
            RefreshVisual();
        }

        private void OnDisable()
        {
            SetSelectedVisual(false);
        }

        private void LateUpdate()
        {
            if (!keepSyncedWithEventSystem)
                return;

            RefreshVisual();
        }

        public void OnSelect(BaseEventData eventData)
        {
            SetSelectedVisual(true);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            SetSelectedVisual(false);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerInside = true;

            if (!selectOnPointerEnter)
                return;

            if (EventSystem.current == null)
                return;

            if (selectable != null && !selectable.IsInteractable())
                return;

            EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
            RefreshVisual();
        }

        private void RefreshVisual()
        {
            SetSelectedVisual(IsSelected());
        }

        private bool IsSelected()
        {
            if (EventSystem.current == null)
                return false;

            GameObject currentSelected = EventSystem.current.currentSelectedGameObject;

            if (currentSelected == null)
                return false;

            if (currentSelected == gameObject)
                return true;

            if (selectable != null && currentSelected == selectable.gameObject)
                return true;

            return pointerInside && currentSelected == gameObject;
        }

        private void SetSelectedVisual(bool value)
        {
            if (selectedGO != null)
                selectedGO.SetActive(value);
        }
    }
}