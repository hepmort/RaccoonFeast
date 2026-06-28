using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RaccoonFeast
{
    public class MenuSelectionController : MonoBehaviour
    {
        [Header("Selection")]
        [SerializeField] private GameObject firstSelectedObject;
        [SerializeField] private Transform searchRoot;

        [Header("Behaviour")]
        [SerializeField] private bool selectOnEnable = true;
        [SerializeField] private bool keepSelectionInsidePanel = true;
        [SerializeField] private bool reselectWhenNothingIsSelected = true;

        [Header("Timing")]
        [SerializeField] private int delayFrames = 1;

        private Coroutine selectRoutine;

        private void Reset()
        {
            searchRoot = transform;
        }

        private void Awake()
        {
            if (searchRoot == null)
                searchRoot = transform;
        }

        private void OnEnable()
        {
            if (!selectOnEnable)
                return;

            StartSelectRoutine();
        }

        private void OnDisable()
        {
            if (selectRoutine != null)
            {
                StopCoroutine(selectRoutine);
                selectRoutine = null;
            }
        }

        private void LateUpdate()
        {
            if (EventSystem.current == null)
                return;

            GameObject currentSelected = EventSystem.current.currentSelectedGameObject;

            if (reselectWhenNothingIsSelected && currentSelected == null)
            {
                SelectBestObject();
                return;
            }

            if (keepSelectionInsidePanel && currentSelected != null && !IsObjectInsidePanel(currentSelected))
            {
                SelectBestObject();
            }
        }

        public void SelectNow()
        {
            SelectBestObject();
        }

        public void SetFirstSelectedObject(GameObject newFirstSelectedObject)
        {
            firstSelectedObject = newFirstSelectedObject;
        }

        private void StartSelectRoutine()
        {
            if (selectRoutine != null)
                StopCoroutine(selectRoutine);

            selectRoutine = StartCoroutine(SelectAfterDelay());
        }

        private IEnumerator SelectAfterDelay()
        {
            for (int i = 0; i < delayFrames; i++)
                yield return null;

            SelectBestObject();
            selectRoutine = null;
        }

        private void SelectBestObject()
        {
            if (EventSystem.current == null)
                return;

            GameObject target = GetBestSelectableObject();

            if (target == null)
                return;

            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(target);
        }

        private GameObject GetBestSelectableObject()
        {
            if (IsValidSelectable(firstSelectedObject))
                return firstSelectedObject;

            Transform root = searchRoot != null ? searchRoot : transform;
            Selectable[] selectables = root.GetComponentsInChildren<Selectable>(true);

            for (int i = 0; i < selectables.Length; i++)
            {
                Selectable selectable = selectables[i];

                if (selectable == null)
                    continue;

                if (!selectable.gameObject.activeInHierarchy)
                    continue;

                if (!selectable.IsInteractable())
                    continue;

                return selectable.gameObject;
            }

            return null;
        }

        private bool IsValidSelectable(GameObject obj)
        {
            if (obj == null)
                return false;

            if (!obj.activeInHierarchy)
                return false;

            Selectable selectable = obj.GetComponent<Selectable>();

            if (selectable == null)
                return false;

            return selectable.IsInteractable();
        }

        private bool IsObjectInsidePanel(GameObject obj)
        {
            if (obj == null)
                return false;

            Transform root = searchRoot != null ? searchRoot : transform;
            return obj.transform == root || obj.transform.IsChildOf(root);
        }
    }
}