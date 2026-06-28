using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RaccoonFeast
{
    public class SettingsMenu : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Button cancelButton;
        [SerializeField] private Button backToMainMenuButton;
        [Header("Confirmation")]
        [SerializeField] private ConfirmationPopup confirmationPopup;
        [SerializeField] private string backToMainMenuMessage = "¿Seguro que quieres volver al menú principal?";

        [Header("Restart Round")]
        [SerializeField] private Button restartRoundButton;
        [SerializeField] private string restartRoundMessage = "¿Reiniciar la ronda actual?";

        [Header("Selection")]
        [SerializeField] private GameObject firstSelectedObject;
        [SerializeField] private bool forceSelectionOnOpen = true;
        [SerializeField] private bool disableOtherMenuSelectionControllers = true;

        [Header("Input")]
        [SerializeField] private bool closeWithBackInput = true;
        [SerializeField] private float buttonPressThreshold = 0.5f;
        [SerializeField] private float ignoreInputAfterOpeningTime = 0.2f;

        [Header("Scenes")]
        [SerializeField] private string mainMenuSceneName = "RF_MainMenu";

        [Header("Behaviour")]
        [SerializeField] private bool closeOnStart = true;
        [SerializeField] private bool pauseGameWhenOpenedFromPlayerManager = true;

        [Header("Input Blocking")]
        [SerializeField] private bool disableOtherSelectables = true;
        [SerializeField] private bool forceSelectionInsideSettings = true;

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
        [SerializeField] private bool debugLogs = true;

        public static bool AnyOpen { get; private set; }

        private static int blockOtherMenuInputUntilFrame;
        private static float blockOtherMenuInputUntilTime;

        public static bool BlocksOtherMenuInput
        {
            get
            {
                return AnyOpen ||
                       Time.frameCount <= blockOtherMenuInputUntilFrame ||
                       Time.unscaledTime < blockOtherMenuInputUntilTime;
            }
        }

        public static void BlockOtherMenuInputFor(float duration, int frames = 5)
        {
            blockOtherMenuInputUntilFrame = Mathf.Max(
                blockOtherMenuInputUntilFrame,
                Time.frameCount + Mathf.Max(1, frames)
            );

            blockOtherMenuInputUntilTime = Mathf.Max(
                blockOtherMenuInputUntilTime,
                Time.unscaledTime + duration
            );
        }
        private readonly List<MenuSelectionController> disabledSelectionControllers = new List<MenuSelectionController>();

        private SettingsOpenMode currentMode;
        private bool isOpen;
        private float previousTimeScale = 1f;
        private float ignoreInputUntilTime;
        private Coroutine selectRoutine;

        public bool IsOpen => isOpen;
        public SettingsOpenMode CurrentMode => currentMode;

        private void Awake()
        {
            if (cancelButton != null)
                cancelButton.onClick.AddListener(Cancel);

            if (restartRoundButton != null)
                restartRoundButton.onClick.AddListener(RestartRound);

            if (backToMainMenuButton != null)
                backToMainMenuButton.onClick.AddListener(BackToMainMenu);

            if (closeOnStart)
                CloseImmediate();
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
            if (isOpen)
                AnyOpen = false;

            if (cancelButton != null)
                cancelButton.onClick.RemoveListener(Cancel);

            if (restartRoundButton != null)
                restartRoundButton.onClick.RemoveListener(RestartRound);

            if (backToMainMenuButton != null)
                backToMainMenuButton.onClick.RemoveListener(BackToMainMenu);

            RestoreDisabledSelectableButtons();
            RestoreDisabledSelectionControllers();
        }

        public void OpenFromMainMenu()
        {
            Open(SettingsOpenMode.MainMenu);
        }

        public void OpenFromPlayerManager()
        {
            Open(SettingsOpenMode.PlayerManager);
        }

        public void Open(SettingsOpenMode mode)
        {
            currentMode = mode;
            isOpen = true;
            AnyOpen = true;

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);

            ignoreInputUntilTime = Time.unscaledTime + ignoreInputAfterOpeningTime;

            if (disableOtherMenuSelectionControllers)
                DisableOtherSelectionControllers();

            if (disableOtherSelectables)
                DisableOtherSelectableButtons();

            if (panelRoot != null)
                panelRoot.SetActive(true);

            bool showBackToMainMenu = currentMode == SettingsOpenMode.PlayerManager;

            bool showGameplayButtons = currentMode == SettingsOpenMode.PlayerManager;

            if (restartRoundButton != null)
                restartRoundButton.gameObject.SetActive(showGameplayButtons);
            if (backToMainMenuButton != null)
                backToMainMenuButton.gameObject.SetActive(showBackToMainMenu);

            if (pauseGameWhenOpenedFromPlayerManager && currentMode == SettingsOpenMode.PlayerManager)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }

            if (forceSelectionOnOpen)
                StartSelectionRoutine();

            if (debugLogs)
                Debug.Log($"[SettingsMenu] Opened as: {currentMode}", this);
        }

        public void RestartRound()
        {
            if (currentMode != SettingsOpenMode.PlayerManager)
                return;

            if (ConfirmationPopup.AnyOpen)
                return;

            ConfirmationPopup popup = confirmationPopup;

            if (popup != null)
            {
                popup.Show(
                    restartRoundMessage,
                    RestartRoundConfirmed
                );

                return;
            }

            RestartRoundConfirmed();
        }

        private void RestartRoundConfirmed()
        {
            BlockOtherMenuInputFor(0.25f);

            RestoreTimeScale();

            GameSessionManager session = GameSessionManager.Instance;

            if (session == null)
            {
                Debug.LogWarning("[SettingsMenu] Cannot restart round. No GameSessionManager found.", this);
                return;
            }

            session.RestartCurrentLevel();
        }

        private void HandleInputEvent(InputEventPtr eventPtr, InputDevice device)
        {
            if (!isOpen)
                return;

            if (ConfirmationPopup.AnyOpen)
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

        public void Cancel()
        {
            Close();
        }

        public void Close()
        {
            if (!isOpen)
                return;

            RestoreTimeScale();

            isOpen = false;
            AnyOpen = false;

            BlockOtherMenuInputFor(0.35f, 8);

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);

            if (selectRoutine != null)
            {
                StopCoroutine(selectRoutine);
                selectRoutine = null;
            }

            if (panelRoot != null)
                panelRoot.SetActive(false);

            RestoreDisabledSelectableButtons();
            RestoreDisabledSelectionControllers();

            if (debugLogs)
                Debug.Log("[SettingsMenu] Closed.", this);
        }

        private void CloseImmediate()
        {
            isOpen = false;
            AnyOpen = false;

            if (panelRoot != null)
                panelRoot.SetActive(false);
        }

        public void BackToMainMenu()
        {
            if (currentMode != SettingsOpenMode.PlayerManager)
                return;

            if (confirmationPopup != null)
            {
                confirmationPopup.Show(
                    backToMainMenuMessage,
                    BackToMainMenuConfirmed
                );

                return;
            }

            BackToMainMenuConfirmed();
        }

        private void BackToMainMenuConfirmed()
        {
            RestoreTimeScale();

            if (GameSessionManager.Instance != null)
                GameSessionManager.Instance.ClearSession();

            if (string.IsNullOrWhiteSpace(mainMenuSceneName))
            {
                Debug.LogError("[SettingsMenu] Main menu scene name is empty.", this);
                return;
            }

            SceneManager.LoadScene(mainMenuSceneName, LoadSceneMode.Single);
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
            if (IsValidSelectable(firstSelectedObject))
                return firstSelectedObject;

            if (cancelButton != null && IsValidSelectable(cancelButton.gameObject))
                return cancelButton.gameObject;

            if (backToMainMenuButton != null && IsValidSelectable(backToMainMenuButton.gameObject))
                return backToMainMenuButton.gameObject;

            if (panelRoot == null)
                return null;

            Selectable[] selectables = panelRoot.GetComponentsInChildren<Selectable>(true);

            for (int i = 0; i < selectables.Length; i++)
            {
                if (selectables[i] == null)
                    continue;

                if (!selectables[i].gameObject.activeInHierarchy)
                    continue;

                if (!selectables[i].IsInteractable())
                    continue;

                return selectables[i].gameObject;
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

        private void RestoreTimeScale()
        {
            if (pauseGameWhenOpenedFromPlayerManager && currentMode == SettingsOpenMode.PlayerManager)
                Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;
        }

        private void LateUpdate()
        {
            if (!isOpen)
                return;

            if (ConfirmationPopup.AnyOpen)
                return;

            if (!forceSelectionInsideSettings)
                return;

            ForceSelectionInsideSettings();
        }

        private void ForceSelectionInsideSettings()
        {
            if (EventSystem.current == null)
                return;

            if (panelRoot == null)
                return;

            GameObject currentSelected = EventSystem.current.currentSelectedGameObject;

            if (currentSelected == null)
            {
                ForceSelectFirstButton();
                return;
            }

            if (!IsInsideSettings(currentSelected))
                ForceSelectFirstButton();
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

                if (IsInsideSettings(selectable.gameObject))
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

        private bool IsInsideSettings(GameObject obj)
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