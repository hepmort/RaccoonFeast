using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace RaccoonFeast
{
    public class ConfirmationPopup : MonoBehaviour
    {
        public static bool AnyOpen { get; private set; }

        [Header("References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button acceptButton;
        [SerializeField] private Button cancelButton;

        [Header("Selection")]
        [SerializeField] private GameObject firstSelectedObject;
        [SerializeField] private bool selectCancelByDefault = true;
        [SerializeField] private bool disableOtherMenuSelectionControllers = true;

        [Header("Input")]
        [SerializeField] private bool closeWithBackInput = true;
        [SerializeField] private float buttonPressThreshold = 0.5f;
        [SerializeField] private float ignoreInputAfterOpeningTime = 0.2f;

        [Header("Behaviour")]
        [SerializeField] private bool closeOnStart = true;


        [Header("Input Blocking")]
        [SerializeField] private bool disableOtherSelectables = true;
        [SerializeField] private bool forceSelectionInsidePopup = true;

        private readonly List<SelectableState> disabledSelectables = new List<SelectableState>();

        private struct SelectableState
        {
            public Selectable Selectable;
            public bool WasInteractable;

            public SelectableState(Selectable selectable, bool wasInteractable)
            {
                Selectable = selectable;
                WasInteractable = wasInteractable;
            }
        }

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;

        private readonly List<MenuSelectionController> disabledSelectionControllers = new List<MenuSelectionController>();

        private Action onAccepted;
        private Action onCancelled;

        private bool isOpen;
        private float ignoreInputUntilTime;
        private Coroutine selectRoutine;

        public bool IsOpen => isOpen;

        private void Awake()
        {
            if (acceptButton != null)
                acceptButton.onClick.AddListener(Accept);

            if (cancelButton != null)
                cancelButton.onClick.AddListener(Cancel);

            if (closeOnStart)
                CloseImmediate();
        }

        private void LateUpdate()
        {
            if (!isOpen)
                return;

            if (!forceSelectionInsidePopup)
                return;

            if (EventSystem.current == null)
                return;

            GameObject currentSelected = EventSystem.current.currentSelectedGameObject;

            if (currentSelected == null)
            {
                ForceSelectFirstButton();
                return;
            }

            if (!IsInsidePopup(currentSelected))
            {
                ForceSelectFirstButton();
            }
        }

        private void OnEnable()
        {
            InputSystem.onEvent += HandleInputEvent;
        }

        private void OnDisable()
        {
            InputSystem.onEvent -= HandleInputEvent;
        }

        private void OnDestroy()
        {
            if (acceptButton != null)
                acceptButton.onClick.RemoveListener(Accept);

            if (cancelButton != null)
                cancelButton.onClick.RemoveListener(Cancel);

            RestoreDisabledSelectableButtons();
            RestoreDisabledSelectionControllers();

            if (isOpen)
                AnyOpen = false;
        }

        public void Show(string message, Action acceptedCallback, Action cancelledCallback = null)
        {
            onAccepted = acceptedCallback;
            onCancelled = cancelledCallback;

            isOpen = true;
            AnyOpen = true;
            ignoreInputUntilTime = Time.unscaledTime + ignoreInputAfterOpeningTime;

            if (messageText != null)
                messageText.text = message;

            if (disableOtherMenuSelectionControllers)
                DisableOtherSelectionControllers();

            if (disableOtherSelectables)
                DisableOtherSelectableButtons();

            if (panelRoot != null)
                panelRoot.SetActive(true);

            StartSelectionRoutine();

            if (debugLogs)
                Debug.Log($"[ConfirmationPopup] Opened: {message}", this);
        }

        public void Accept()
        {
            if (!isOpen)
                return;

            Action callback = onAccepted;

            Close();

            callback?.Invoke();
        }

        public void Cancel()
        {
            if (!isOpen)
                return;

            Action callback = onCancelled;

            Close();

            callback?.Invoke();
        }

        public void Close()
        {
            if (!isOpen)
                return;

            isOpen = false;
            AnyOpen = false;

            if (selectRoutine != null)
            {
                StopCoroutine(selectRoutine);
                selectRoutine = null;
            }

            if (panelRoot != null)
                panelRoot.SetActive(false);

            RestoreDisabledSelectableButtons();
            RestoreDisabledSelectionControllers();

            onAccepted = null;
            onCancelled = null;

            if (debugLogs)
                Debug.Log("[ConfirmationPopup] Closed.", this);
        }

        private void CloseImmediate()
        {
            isOpen = false;
            AnyOpen = false;

            if (panelRoot != null)
                panelRoot.SetActive(false);
        }

        private void HandleInputEvent(InputEventPtr eventPtr, InputDevice device)
        {
            if (!isOpen)
                return;

            if (!closeWithBackInput)
                return;

            if (Time.unscaledTime < ignoreInputUntilTime)
                return;

            if (device == null)
                return;

            if (!eventPtr.IsA<StateEvent>() && !eventPtr.IsA<DeltaStateEvent>())
                return;

            ButtonControl pressedButton = GetPressedButton(eventPtr, device);

            if (pressedButton == null)
                return;

            if (IsBackButton(pressedButton))
                Cancel();
        }

        private ButtonControl GetPressedButton(InputEventPtr eventPtr, InputDevice device)
        {
            foreach (InputControl control in eventPtr.EnumerateChangedControls(device))
            {
                ButtonControl button = control as ButtonControl;

                if (button == null)
                    continue;

                float value;

                if (!button.ReadValueFromEvent(eventPtr, out value))
                    continue;

                if (value >= buttonPressThreshold)
                    return button;
            }

            return null;
        }

        private bool IsBackButton(ButtonControl button)
        {
            if (button == null)
                return false;

            string name = button.name.ToLowerInvariant();
            InputDevice device = button.device;

            if (device is Keyboard)
            {
                return name == "escape" ||
                       name == "backspace" ||
                       name == "q";
            }

            if (device is Gamepad)
            {
                return name == "buttoneast" ||
                       name == "select";
            }

            if (device is Mouse)
            {
                return name == "rightbutton";
            }

            return false;
        }

        private void StartSelectionRoutine()
        {
            if (selectRoutine != null)
                StopCoroutine(selectRoutine);

            selectRoutine = StartCoroutine(SelectAfterFrame());
        }

        private IEnumerator SelectAfterFrame()
        {
            yield return null;

            ForceSelectFirstButton();

            selectRoutine = null;
        }

        private void ForceSelectFirstButton()
        {
            if (EventSystem.current == null)
                return;

            GameObject target = GetFirstSelectable();

            if (target == null)
                return;

            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(target);
        }

        private GameObject GetFirstSelectable()
        {
            if (firstSelectedObject != null && IsValidSelectable(firstSelectedObject))
                return firstSelectedObject;

            if (selectCancelByDefault && cancelButton != null && IsValidSelectable(cancelButton.gameObject))
                return cancelButton.gameObject;

            if (acceptButton != null && IsValidSelectable(acceptButton.gameObject))
                return acceptButton.gameObject;

            if (cancelButton != null && IsValidSelectable(cancelButton.gameObject))
                return cancelButton.gameObject;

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

        private void DisableOtherSelectionControllers()
        {
            disabledSelectionControllers.Clear();

            MenuSelectionController[] controllers = FindObjectsOfType<MenuSelectionController>(true);

            for (int i = 0; i < controllers.Length; i++)
            {
                MenuSelectionController controller = controllers[i];

                if (controller == null)
                    continue;

                if (!controller.enabled)
                    continue;

                if (panelRoot != null && controller.transform.IsChildOf(panelRoot.transform))
                    continue;

                controller.enabled = false;
                disabledSelectionControllers.Add(controller);
            }
        }

        private void RestoreDisabledSelectionControllers()
        {
            for (int i = 0; i < disabledSelectionControllers.Count; i++)
            {
                if (disabledSelectionControllers[i] != null)
                    disabledSelectionControllers[i].enabled = true;
            }

            disabledSelectionControllers.Clear();
        }

        private void DisableOtherSelectableButtons()
        {
            disabledSelectables.Clear();

            Selectable[] selectables = FindObjectsOfType<Selectable>(true);

            for (int i = 0; i < selectables.Length; i++)
            {
                Selectable selectable = selectables[i];

                if (selectable == null)
                    continue;

                if (!selectable.gameObject.activeInHierarchy)
                    continue;

                if (IsInsidePopup(selectable.gameObject))
                    continue;

                disabledSelectables.Add(new SelectableState(selectable, selectable.interactable));
                selectable.interactable = false;
            }
        }

        private void RestoreDisabledSelectableButtons()
        {
            for (int i = 0; i < disabledSelectables.Count; i++)
            {
                SelectableState state = disabledSelectables[i];

                if (state.Selectable != null)
                    state.Selectable.interactable = state.WasInteractable;
            }

            disabledSelectables.Clear();
        }

        private bool IsInsidePopup(GameObject obj)
        {
            if (obj == null)
                return false;

            if (panelRoot == null)
                return false;

            Transform root = panelRoot.transform;
            Transform target = obj.transform;

            return target == root || target.IsChildOf(root);
        }
    }
}