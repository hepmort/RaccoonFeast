using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace RaccoonFeast
{
    public class RoundResultsContinueMenu : MonoBehaviour
    {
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

        [Header("References")]
        [SerializeField] private GameObject resultPanelRoot;

        [Header("Continue")]
        [SerializeField] private GameObject continueRoot;
        [SerializeField] private Button continueButton;

        [Header("Options Submenu")]
        [SerializeField] private GameObject optionsRoot;
        [SerializeField] private Button backMainMenuButton;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button selectOtherLevelButton;

        [Header("Confirmation")]
        [SerializeField] private ConfirmationPopup confirmationPopup;
        [SerializeField] private string backMainMenuMessage = "¿Seguro que quieres volver al menú principal?";
        [SerializeField] private string playAgainMessage = "¿Jugar otra vez este nivel?";
        [SerializeField] private string selectOtherLevelMessage = "¿Volver a seleccionar nivel?";

        [Header("Input")]
        [SerializeField] private float buttonPressThreshold = 0.5f;
        [SerializeField] private float ignoreInputAfterShowingTime = 0.25f;
        [SerializeField] private bool requireJoinedDeviceForInput = true;

        [Header("Selection Lock")]
        [SerializeField] private bool disableSelectablesOutsideActiveRoot = true;
        [SerializeField] private bool forceSelectionInsideActiveRoot = true;

        [Header("Selection")]
        [SerializeField] private GameObject firstOptionSelectedObject;
        [SerializeField] private bool selectPlayAgainByDefault = true;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;

        private readonly List<SelectableState> disabledSelectables = new List<SelectableState>();

        private GameObject currentSelectableRoot;

        private bool wasResultPanelActive;
        private bool resultsActive;
        private bool optionsOpen;
        private float ignoreInputUntilTime;
        private Coroutine selectRoutine;

        private void Awake()
        {
            if (continueButton != null)
                continueButton.onClick.AddListener(OpenOptions);

            if (backMainMenuButton != null)
                backMainMenuButton.onClick.AddListener(AskBackMainMenu);

            if (playAgainButton != null)
                playAgainButton.onClick.AddListener(AskPlayAgain);

            if (selectOtherLevelButton != null)
                selectOtherLevelButton.onClick.AddListener(AskSelectOtherLevel);

            HideAll();
        }

        private void OnEnable()
        {
            InputSystem.onEvent += HandleInputEvent;
        }

        private void OnDisable()
        {
            InputSystem.onEvent -= HandleInputEvent;
            RestoreDisabledSelectables();
        }

        private void OnDestroy()
        {
            if (continueButton != null)
                continueButton.onClick.RemoveListener(OpenOptions);

            if (backMainMenuButton != null)
                backMainMenuButton.onClick.RemoveListener(AskBackMainMenu);

            if (playAgainButton != null)
                playAgainButton.onClick.RemoveListener(AskPlayAgain);

            if (selectOtherLevelButton != null)
                selectOtherLevelButton.onClick.RemoveListener(AskSelectOtherLevel);

            RestoreDisabledSelectables();
        }

        private void Update()
        {
            if (SettingsMenu.BlocksOtherMenuInput)
                return;

            bool canUseResults = CanUseResultsMenu();

            if (canUseResults && !wasResultPanelActive)
                ShowContinue();

            if (!canUseResults && wasResultPanelActive)
                HideAll();

            wasResultPanelActive = canUseResults;
        }

        private void LateUpdate()
        {
            if (!resultsActive)
                return;

            if (SettingsMenu.BlocksOtherMenuInput)
                return;

            if (ConfirmationPopup.AnyOpen)
                return;

            if (!forceSelectionInsideActiveRoot)
                return;

            ForceSelectionInsideCurrentRoot();
        }

        private bool CanUseResultsMenu()
        {
            if (RoundManager.Instance != null && RoundManager.Instance.IsPlaying)
                return false;

            if (resultPanelRoot == null)
                return false;

            return resultPanelRoot.activeInHierarchy;
        }

        private void HandleInputEvent(InputEventPtr eventPtr, InputDevice device)
        {
            if (!resultsActive)
                return;
            if (SettingsMenu.BlocksOtherMenuInput)
                return;

            if (!CanUseResultsMenu())
                return;

            if (ConfirmationPopup.AnyOpen)
                return;

            if (Time.unscaledTime < ignoreInputUntilTime)
                return;

            if (device == null)
                return;

            if (requireJoinedDeviceForInput && !IsJoinedDevice(device))
                return;

            if (!eventPtr.IsA<StateEvent>() && !eventPtr.IsA<DeltaStateEvent>())
                return;

            ButtonControl pressedButton = GetPressedButton(eventPtr, device);

            if (pressedButton == null)
                return;

            if (!optionsOpen && IsContinueButton(pressedButton))
            {
                OpenOptions();
                return;
            }

            if (optionsOpen && IsBackButton(pressedButton))
            {
                CloseOptions();
                return;
            }
        }

        private void ShowContinue()
        {
            if (SettingsMenu.BlocksOtherMenuInput)
                return;
            resultsActive = true;
            optionsOpen = false;
            ignoreInputUntilTime = Time.unscaledTime + ignoreInputAfterShowingTime;

            if (continueRoot != null)
                continueRoot.SetActive(true);

            if (optionsRoot != null)
                optionsRoot.SetActive(false);

            SetCurrentSelectableRoot(continueRoot);

            SelectObjectAfterFrame(continueButton != null ? continueButton.gameObject : null);

            if (debugLogs)
                Debug.Log("[RoundResultsContinueMenu] Showing continue.", this);
        }

        public void OpenOptions()
        {
            if (!resultsActive)
                return;

            if (SettingsMenu.BlocksOtherMenuInput)
                return;

            if (ConfirmationPopup.AnyOpen)
                return;

            optionsOpen = true;
            ignoreInputUntilTime = Time.unscaledTime + 0.15f;

            if (continueRoot != null)
                continueRoot.SetActive(false);

            if (optionsRoot != null)
                optionsRoot.SetActive(true);

            SetCurrentSelectableRoot(optionsRoot);

            SelectObjectAfterFrame(GetFirstOptionObject());

            if (debugLogs)
                Debug.Log("[RoundResultsContinueMenu] Options opened.", this);
        }

        public void CloseOptions()
        {
            if (!resultsActive)
                return;

            optionsOpen = false;
            ignoreInputUntilTime = Time.unscaledTime + 0.15f;

            if (optionsRoot != null)
                optionsRoot.SetActive(false);

            if (continueRoot != null)
                continueRoot.SetActive(true);

            SetCurrentSelectableRoot(continueRoot);

            SelectObjectAfterFrame(continueButton != null ? continueButton.gameObject : null);
        }

        private void HideAll()
        {
            resultsActive = false;
            optionsOpen = false;
            currentSelectableRoot = null;

            if (continueRoot != null)
                continueRoot.SetActive(false);

            if (optionsRoot != null)
                optionsRoot.SetActive(false);

            RestoreDisabledSelectables();
        }

        private void SetCurrentSelectableRoot(GameObject root)
        {
            currentSelectableRoot = root;

            RestoreDisabledSelectables();

            if (disableSelectablesOutsideActiveRoot)
                DisableSelectablesOutsideRoot(currentSelectableRoot);
        }

        private void DisableSelectablesOutsideRoot(GameObject root)
        {
            if (root == null)
                return;

            Selectable[] selectables = FindObjectsOfType<Selectable>(true);

            for (int i = 0; i < selectables.Length; i++)
            {
                Selectable selectable = selectables[i];

                if (selectable == null)
                    continue;

                if (!selectable.gameObject.activeInHierarchy)
                    continue;

                if (IsInsideRoot(selectable.gameObject, root))
                    continue;

                disabledSelectables.Add(new SelectableState(selectable, selectable.interactable));
                selectable.interactable = false;
            }
        }

        private void RestoreDisabledSelectables()
        {
            for (int i = 0; i < disabledSelectables.Count; i++)
            {
                SelectableState state = disabledSelectables[i];

                if (state.Selectable != null)
                    state.Selectable.interactable = state.WasInteractable;
            }

            disabledSelectables.Clear();
        }

        private void ForceSelectionInsideCurrentRoot()
        {
            if (EventSystem.current == null)
                return;

            if (currentSelectableRoot == null)
                return;

            GameObject currentSelected = EventSystem.current.currentSelectedGameObject;

            if (currentSelected == null)
            {
                SelectCurrentDefault();
                return;
            }

            if (!IsInsideRoot(currentSelected, currentSelectableRoot))
                SelectCurrentDefault();
        }

        private void SelectCurrentDefault()
        {
            GameObject target = null;

            if (optionsOpen)
                target = GetFirstOptionObject();
            else if (continueButton != null)
                target = continueButton.gameObject;

            if (target == null)
                return;

            if (!target.activeInHierarchy)
                return;

            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(target);
        }

        private bool IsInsideRoot(GameObject obj, GameObject root)
        {
            if (obj == null || root == null)
                return false;

            Transform target = obj.transform;
            Transform rootTransform = root.transform;

            return target == rootTransform || target.IsChildOf(rootTransform);
        }

        private void AskBackMainMenu()
        {
            if (confirmationPopup != null)
            {
                confirmationPopup.Show(backMainMenuMessage, BackMainMenuConfirmed);
                return;
            }

            BackMainMenuConfirmed();
        }

        private void AskPlayAgain()
        {
            if (confirmationPopup != null)
            {
                confirmationPopup.Show(playAgainMessage, PlayAgainConfirmed);
                return;
            }

            PlayAgainConfirmed();
        }

        private void AskSelectOtherLevel()
        {
            if (confirmationPopup != null)
            {
                confirmationPopup.Show(selectOtherLevelMessage, SelectOtherLevelConfirmed);
                return;
            }

            SelectOtherLevelConfirmed();
        }

        private void BackMainMenuConfirmed()
        {
            GameSessionManager session = GameSessionManager.Instance;

            if (session != null)
                session.BackToMainMenuAndClearSession();
        }

        private void PlayAgainConfirmed()
        {
            GameSessionManager session = GameSessionManager.Instance;

            if (session != null)
                session.RestartCurrentLevel();
        }

        private void SelectOtherLevelConfirmed()
        {
            GameSessionManager session = GameSessionManager.Instance;

            if (session != null)
                session.GoToLevelSelect();
        }

        private GameObject GetFirstOptionObject()
        {
            if (firstOptionSelectedObject != null)
                return firstOptionSelectedObject;

            if (selectPlayAgainByDefault && playAgainButton != null)
                return playAgainButton.gameObject;

            if (backMainMenuButton != null)
                return backMainMenuButton.gameObject;

            if (playAgainButton != null)
                return playAgainButton.gameObject;

            if (selectOtherLevelButton != null)
                return selectOtherLevelButton.gameObject;

            return null;
        }

        private void SelectObjectAfterFrame(GameObject obj)
        {
            if (selectRoutine != null)
                StopCoroutine(selectRoutine);

            selectRoutine = StartCoroutine(SelectAfterFrameRoutine(obj));
        }

        private IEnumerator SelectAfterFrameRoutine(GameObject obj)
        {
            yield return null;

            if (EventSystem.current != null && obj != null && obj.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(obj);
            }

            selectRoutine = null;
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

        private bool IsJoinedDevice(InputDevice device)
        {
            GameSessionManager session = GameSessionManager.Instance;

            if (session == null || !session.HasJoinedPlayers)
                return true;

            for (int i = 0; i < session.JoinedPlayers.Count; i++)
            {
                JoinedPlayerData playerData = session.JoinedPlayers[i];

                if (playerData == null)
                    continue;

                if (playerData.Device == device)
                    return true;
            }

            return false;
        }

        private bool IsContinueButton(ButtonControl button)
        {
            if (button == null)
                return false;

            string name = button.name.ToLowerInvariant();
            InputDevice device = button.device;

            if (device is Keyboard)
            {
                return name == "enter" ||
                       name == "numpadenter" ||
                       name == "space" ||
                       name == "e";
            }

            if (device is Gamepad)
            {
                return name == "buttonsouth" ||
                       name == "start";
            }

            if (device is Mouse)
            {
                return name == "leftbutton";
            }

            return false;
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
    }
}