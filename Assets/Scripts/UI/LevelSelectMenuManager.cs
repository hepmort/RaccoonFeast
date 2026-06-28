using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace RaccoonFeast
{
    public class LevelSelectMenuManager : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject levelSelectPanel;

        [Header("References")]
        [SerializeField] private PlayerJoinMenuManager joinMenuManager;

        [Header("Direct Open From Session")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject joinPanel;
        [SerializeField] private bool openIfSessionRequestsOnStart = true;

        [Header("Confirmation")]
        [SerializeField] private ConfirmationPopup confirmationPopup;
        [SerializeField] private string beginLevelMessage = "¿Comenzar este nivel?";

        [Header("Levels Data")]
        [SerializeField] private LevelsData levelsData;

        [Header("Level Buttons")]
        [SerializeField] private Transform levelButtonRoot;
        [SerializeField] private LevelSelectButtonUI levelButtonPrefab;

        [Header("Buttons")]
        [SerializeField] private Button beginButton;
        [SerializeField] private Button backButton;

        [Header("Input")]
        [SerializeField] private float buttonPressThreshold = 0.5f;
        [SerializeField] private float ignoreInputAfterOpeningTime = 0.25f;
        [SerializeField] private bool requireJoinedDeviceForInput = true;

        [Header("Behaviour")]
        [SerializeField] private bool rebuildOnOpen = true;
        [SerializeField] private bool wrapNavigation = true;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;

        private readonly List<LevelSelectButtonUI> spawnedButtons = new List<LevelSelectButtonUI>();

        private LevelDefinition selectedLevel;
        private int selectedLevelIndex = -1;

        private bool isOpen;
        private bool isLoading;
        private float ignoreInputUntilTime;

        private void Awake()
        {
            if (beginButton != null)
                beginButton.onClick.AddListener(BeginSelectedLevel);

            if (backButton != null)
                backButton.onClick.AddListener(BackToJoinMenu);

            if (levelSelectPanel != null)
                levelSelectPanel.SetActive(false);

            RefreshBeginButton();
        }

        private void Start()
        {
            if (!openIfSessionRequestsOnStart)
                return;

            GameSessionManager session = GameSessionManager.Instance;

            if (session == null)
                return;

            if (!session.ConsumeOpenLevelSelectOnMainMenuRequest())
                return;

            if (mainPanel != null)
                mainPanel.SetActive(false);

            if (joinPanel != null)
                joinPanel.SetActive(false);

            OpenLevelSelectMenu();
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
            if (beginButton != null)
                beginButton.onClick.RemoveListener(BeginSelectedLevel);

            if (backButton != null)
                backButton.onClick.RemoveListener(BackToJoinMenu);

            ClearButtons();
        }

        private void LateUpdate()
        {
            if (!isOpen)
                return;

            if (SettingsMenu.BlocksOtherMenuInput)
                return;

            if (ConfirmationPopup.AnyOpen)
                return;

            ClearEventSystemSelection();
        }

        public void OpenLevelSelectMenu()
        {
            isOpen = true;
            isLoading = false;
            ignoreInputUntilTime = Time.unscaledTime + ignoreInputAfterOpeningTime;

            if (levelSelectPanel != null)
                levelSelectPanel.SetActive(true);

            if (rebuildOnOpen)
                RebuildLevelList();

            IReadOnlyList<LevelDefinition> levels = GetLevels();

            if (levels != null && levels.Count > 0)
            {
                if (selectedLevelIndex < 0 || selectedLevelIndex >= levels.Count)
                    SelectLevelByIndex(0);
                else
                    SelectLevelByIndex(selectedLevelIndex);
            }
            else
            {
                selectedLevel = null;
                selectedLevelIndex = -1;
            }

            ClearEventSystemSelection();
            RefreshBeginButton();

            if (debugLogs)
                Debug.Log("[LevelSelectMenu] Opened.", this);
        }

        public void CloseLevelSelectMenu()
        {
            isOpen = false;

            if (levelSelectPanel != null)
                levelSelectPanel.SetActive(false);
        }

        private void HandleInputEvent(InputEventPtr eventPtr, InputDevice device)
        {
            if (!isOpen)
                return;

            if (SettingsMenu.BlocksOtherMenuInput)
                return;

            if (ConfirmationPopup.AnyOpen)
                return;

            if (isLoading)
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

            if (IsBackButton(pressedButton))
            {
                BackToJoinMenu();
                return;
            }

            if (IsStartButton(pressedButton))
            {
                BeginSelectedLevel();
                return;
            }

            if (IsNavigateNextButton(pressedButton))
            {
                SelectNextLevel();
                return;
            }

            if (IsNavigatePreviousButton(pressedButton))
            {
                SelectPreviousLevel();
                return;
            }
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

        private bool IsStartButton(ButtonControl button)
        {
            if (button == null)
                return false;

            string name = button.name.ToLowerInvariant();
            InputDevice device = button.device;

            if (device is Keyboard)
            {
                return name == "enter" ||
                       name == "numpadenter";
            }

            if (device is Gamepad)
            {
                return name == "start";
            }

            return false;
        }

        private bool IsNavigateNextButton(ButtonControl button)
        {
            if (button == null)
                return false;

            string name = button.name.ToLowerInvariant();

            return name == "rightarrow" ||
                   name == "downarrow" ||
                   name == "d" ||
                   name == "s" ||
                   name == "dpadright" ||
                   name == "dpaddown" ||
                   name == "right" ||
                   name == "down";
        }

        private bool IsNavigatePreviousButton(ButtonControl button)
        {
            if (button == null)
                return false;

            string name = button.name.ToLowerInvariant();

            return name == "leftarrow" ||
                   name == "uparrow" ||
                   name == "a" ||
                   name == "w" ||
                   name == "dpadleft" ||
                   name == "dpadup" ||
                   name == "left" ||
                   name == "up";
        }

        private void SelectNextLevel()
        {
            IReadOnlyList<LevelDefinition> levels = GetLevels();

            if (levels == null || levels.Count == 0)
                return;

            int nextIndex = selectedLevelIndex + 1;

            if (nextIndex >= levels.Count)
            {
                if (!wrapNavigation)
                    nextIndex = levels.Count - 1;
                else
                    nextIndex = 0;
            }

            SelectLevelByIndex(nextIndex);
        }

        private void SelectPreviousLevel()
        {
            IReadOnlyList<LevelDefinition> levels = GetLevels();

            if (levels == null || levels.Count == 0)
                return;

            int previousIndex = selectedLevelIndex - 1;

            if (previousIndex < 0)
            {
                if (!wrapNavigation)
                    previousIndex = 0;
                else
                    previousIndex = levels.Count - 1;
            }

            SelectLevelByIndex(previousIndex);
        }

        private void RebuildLevelList()
        {
            ClearButtons();

            IReadOnlyList<LevelDefinition> levels = GetLevels();

            if (levels == null || levels.Count == 0)
            {
                if (debugLogs)
                    Debug.LogWarning("[LevelSelectMenu] No levels found in LevelsData.", this);

                selectedLevel = null;
                selectedLevelIndex = -1;
                RefreshBeginButton();
                return;
            }

            if (levelButtonRoot == null || levelButtonPrefab == null)
            {
                Debug.LogWarning("[LevelSelectMenu] Missing Level Button Root or Level Button Prefab.", this);
                return;
            }

            for (int i = 0; i < levels.Count; i++)
            {
                LevelDefinition level = levels[i];

                if (level == null)
                    continue;

                LevelSelectButtonUI button = Instantiate(levelButtonPrefab, levelButtonRoot);
                button.Setup(level);
                button.Clicked += SelectLevelFromButton;

                spawnedButtons.Add(button);
            }

            if (selectedLevel != null && !ContainsLevel(selectedLevel))
            {
                selectedLevel = null;
                selectedLevelIndex = -1;
            }

            RefreshSelectionVisuals();
        }

        private IReadOnlyList<LevelDefinition> GetLevels()
        {
            if (levelsData == null)
                return null;

            return levelsData.Levels;
        }

        private bool ContainsLevel(LevelDefinition level)
        {
            if (level == null)
                return false;

            IReadOnlyList<LevelDefinition> levels = GetLevels();

            if (levels == null)
                return false;

            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i] == level)
                    return true;
            }

            return false;
        }

        private int GetLevelIndex(LevelDefinition level)
        {
            if (level == null)
                return -1;

            IReadOnlyList<LevelDefinition> levels = GetLevels();

            if (levels == null)
                return -1;

            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i] == level)
                    return i;
            }

            return -1;
        }

        private void SelectLevelFromButton(LevelDefinition level)
        {
            int index = GetLevelIndex(level);

            if (index < 0)
                return;

            SelectLevelByIndex(index);
        }

        private void SelectLevelByIndex(int index)
        {
            IReadOnlyList<LevelDefinition> levels = GetLevels();

            if (levels == null || levels.Count == 0)
                return;

            if (index < 0 || index >= levels.Count)
                return;

            selectedLevelIndex = index;
            selectedLevel = levels[index];

            RefreshSelectionVisuals();
            RefreshBeginButton();

            if (debugLogs && selectedLevel != null)
                Debug.Log($"[LevelSelectMenu] Selected level: {selectedLevel.DisplayName}", this);
        }

        private void RefreshSelectionVisuals()
        {
            for (int i = 0; i < spawnedButtons.Count; i++)
            {
                LevelSelectButtonUI button = spawnedButtons[i];

                if (button == null)
                    continue;

                button.SetSelected(button.Level == selectedLevel);
            }
        }

        private void BeginSelectedLevel()
        {
            if (isLoading)
                return;

            if (selectedLevel == null)
                return;

            if (confirmationPopup != null)
            {
                string message = $"{beginLevelMessage}\n\n{selectedLevel.DisplayName}";

                confirmationPopup.Show(
                    message,
                    BeginSelectedLevelConfirmed
                );

                return;
            }

            BeginSelectedLevelConfirmed();
        }

        private void BeginSelectedLevelConfirmed()
        {
            if (isLoading)
                return;

            if (selectedLevel == null)
                return;

            GameSessionManager session = GameSessionManager.EnsureExists();
            session.SetSelectedLevel(selectedLevel);

            isLoading = true;
            RefreshBeginButton();

            session.BeginLoadSelectedLevel(selectedLevel);
        }

        private void BackToJoinMenu()
        {
            if (isLoading)
                return;

            CloseLevelSelectMenu();

            if (joinMenuManager != null)
                joinMenuManager.ShowJoinMenuFromLevelSelect();
        }

        private void RefreshBeginButton()
        {
            if (beginButton != null)
                beginButton.interactable = selectedLevel != null && !isLoading;
        }

        private void ClearButtons()
        {
            for (int i = spawnedButtons.Count - 1; i >= 0; i--)
            {
                if (spawnedButtons[i] != null)
                {
                    spawnedButtons[i].Clicked -= SelectLevelFromButton;
                    Destroy(spawnedButtons[i].gameObject);
                }
            }

            spawnedButtons.Clear();
        }

        private void ClearEventSystemSelection()
        {
            if (EventSystem.current == null)
                return;

            if (EventSystem.current.currentSelectedGameObject != null)
                EventSystem.current.SetSelectedGameObject(null);
        }
    }
}