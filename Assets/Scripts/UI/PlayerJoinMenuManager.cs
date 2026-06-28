using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace RaccoonFeast
{
    public class PlayerJoinMenuManager : MonoBehaviour
    {
        private class JoinSlot
        {
            public InputDevice Device;
            public bool Ready;
            public JoinSlotOption SelectedOption = JoinSlotOption.Ready;

            public bool IsJoined => Device != null;

            public void Clear()
            {
                Device = null;
                Ready = false;
                SelectedOption = JoinSlotOption.Ready;
            }
        }

        [Header("Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject joinPanel;

        [Header("Level Select")]
        [SerializeField] private LevelSelectMenuManager levelSelectMenuManager;

        [Header("Slots")]
        [SerializeField] private PlayerJoinSlotUI[] slotUIs = new PlayerJoinSlotUI[4];

        [Header("Buttons")]
        [SerializeField] private Button startGameButton;
        [SerializeField] private Button backButton;

        [Header("Join Settings")]
        [SerializeField] private int maxPlayers = 4;
        [SerializeField] private float buttonPressThreshold = 0.5f;
        [SerializeField] private float ignoreInputAfterOpeningTime = 0.25f;

        [Header("Allowed Devices")]
        [SerializeField] private bool allowKeyboardToJoin = true;
        [SerializeField] private bool allowGamepadToJoin = true;
        [SerializeField] private bool allowMouseToJoin = false;
        [SerializeField] private bool allowOtherDevicesToJoin = false;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;

        private readonly List<JoinSlot> slots = new List<JoinSlot>();

        private bool isOpen;
        private bool isLoadingGame;
        private float ignoreInputUntilTime;

        private void Awake()
        {
            maxPlayers = Mathf.Clamp(maxPlayers, 1, 4);

            slots.Clear();

            for (int i = 0; i < maxPlayers; i++)
                slots.Add(new JoinSlot());

            for (int i = 0; i < slotUIs.Length; i++)
            {
                if (slotUIs[i] == null)
                    continue;

                slotUIs[i].SetSlotIndex(i);
                slotUIs[i].ReadyClicked += SetSlotReadyFromUI;
                slotUIs[i].CancelClicked += CancelSlotFromUI;
            }

            if (startGameButton != null)
                startGameButton.onClick.AddListener(StartGame);

            if (backButton != null)
                backButton.onClick.AddListener(BackButtonPressed);

            if (joinPanel != null)
                joinPanel.SetActive(false);

            RefreshAllSlots();
            RefreshStartButton();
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
            for (int i = 0; i < slotUIs.Length; i++)
            {
                if (slotUIs[i] == null)
                    continue;

                slotUIs[i].ReadyClicked -= SetSlotReadyFromUI;
                slotUIs[i].CancelClicked -= CancelSlotFromUI;
            }

            if (startGameButton != null)
                startGameButton.onClick.RemoveListener(StartGame);

            if (backButton != null)
                backButton.onClick.RemoveListener(BackButtonPressed);
        }

        private void LateUpdate()
        {
            if (!isOpen)
                return;

            if (ConfirmationPopup.AnyOpen)
                return;

            ClearEventSystemSelection();
        }

        public void OpenJoinMenu()
        {
            isOpen = true;
            isLoadingGame = false;
            ignoreInputUntilTime = Time.unscaledTime + ignoreInputAfterOpeningTime;

            ClearAllSlots();

            if (mainPanel != null)
                mainPanel.SetActive(false);

            if (joinPanel != null)
                joinPanel.SetActive(true);

            ClearEventSystemSelection();

            RefreshAllSlots();
            RefreshStartButton();

            if (debugLogs)
                Debug.Log("[PlayerJoinMenu] Opened join menu.", this);
        }

        public void CloseJoinMenu()
        {
            isOpen = false;
            isLoadingGame = false;

            ClearAllSlots();

            if (joinPanel != null)
                joinPanel.SetActive(false);

            if (mainPanel != null)
                mainPanel.SetActive(true);

            RefreshAllSlots();
            RefreshStartButton();

            if (debugLogs)
                Debug.Log("[PlayerJoinMenu] Closed join menu.", this);
        }

        public void ShowJoinMenuFromLevelSelect()
        {
            isOpen = true;
            isLoadingGame = false;
            ignoreInputUntilTime = Time.unscaledTime + ignoreInputAfterOpeningTime;

            if (joinPanel != null)
                joinPanel.SetActive(true);

            if (mainPanel != null)
                mainPanel.SetActive(false);

            ClearEventSystemSelection();

            RefreshAllSlots();
            RefreshStartButton();
        }

        private void HandleInputEvent(InputEventPtr eventPtr, InputDevice device)
        {
            if (!isOpen)
                return;

            if (SettingsMenu.BlocksOtherMenuInput)
                return;

            if (isLoadingGame)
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

            int existingSlotIndex = FindSlotIndexByDevice(device);

            if (existingSlotIndex >= 0)
            {
                HandleJoinedDeviceButton(existingSlotIndex, pressedButton);
                return;
            }

            HandleUnjoinedDeviceButton(device, pressedButton);
        }

        private void HandleUnjoinedDeviceButton(InputDevice device, ButtonControl button)
        {
            if (IsCancelButton(button))
            {
                if (!HasJoinedPlayers())
                    CloseJoinMenu();

                return;
            }

            if (IsStartButton(button))
            {
                if (AllJoinedPlayersReady())
                    StartGame();

                return;
            }

            if (!IsAllowedJoinDevice(device))
                return;

            if (IsSubmitButton(button))
            {
                JoinDevice(device);
                return;
            }
        }

        private void HandleJoinedDeviceButton(int slotIndex, ButtonControl button)
        {
            if (slotIndex < 0 || slotIndex >= slots.Count)
                return;

            if (IsStartButton(button))
            {
                if (AllJoinedPlayersReady())
                    StartGame();

                return;
            }

            if (IsCancelButton(button))
            {
                CancelSlot(slotIndex);
                return;
            }

            if (IsNavigateLeftButton(button) || IsNavigateRightButton(button) ||
                IsNavigateUpButton(button) || IsNavigateDownButton(button))
            {
                ToggleSlotOption(slotIndex);
                return;
            }

            if (IsSubmitButton(button))
            {
                PerformSlotSelectedAction(slotIndex);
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

        private bool IsAllowedJoinDevice(InputDevice device)
        {
            if (device is Keyboard)
                return allowKeyboardToJoin;

            if (device is Gamepad)
                return allowGamepadToJoin;

            if (device is Mouse)
                return allowMouseToJoin;

            return allowOtherDevicesToJoin;
        }

        private void JoinDevice(InputDevice device)
        {
            int freeSlotIndex = FindFirstFreeSlotIndex();

            if (freeSlotIndex < 0)
            {
                if (debugLogs)
                    Debug.Log("[PlayerJoinMenu] No free slot available.", this);

                return;
            }

            JoinSlot slot = slots[freeSlotIndex];
            slot.Device = device;
            slot.Ready = false;
            slot.SelectedOption = JoinSlotOption.Ready;

            RefreshSlot(freeSlotIndex);
            RefreshStartButton();

            if (debugLogs)
                Debug.Log($"[PlayerJoinMenu] Device joined slot {freeSlotIndex + 1}: {GetDeviceDisplayName(device)}", this);
        }

        private void PerformSlotSelectedAction(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= slots.Count)
                return;

            JoinSlot slot = slots[slotIndex];

            if (!slot.IsJoined)
                return;

            switch (slot.SelectedOption)
            {
                case JoinSlotOption.Ready:
                    SetSlotReady(slotIndex, true);
                    break;

                case JoinSlotOption.Cancel:
                    CancelSlot(slotIndex);
                    break;
            }
        }

        private void ToggleSlotOption(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= slots.Count)
                return;

            JoinSlot slot = slots[slotIndex];

            if (!slot.IsJoined)
                return;

            if (slot.Ready)
            {
                slot.SelectedOption = JoinSlotOption.Cancel;
                RefreshSlot(slotIndex);
                return;
            }

            slot.SelectedOption = slot.SelectedOption == JoinSlotOption.Ready
                ? JoinSlotOption.Cancel
                : JoinSlotOption.Ready;

            RefreshSlot(slotIndex);

            if (debugLogs)
                Debug.Log($"[PlayerJoinMenu] Slot {slotIndex + 1} selected option: {slot.SelectedOption}", this);
        }

        private bool IsSubmitButton(ButtonControl button)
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
                return name == "buttonsouth";
            }

            if (device is Mouse)
            {
                return name == "leftbutton";
            }

            return true;
        }

        private bool IsCancelButton(ButtonControl button)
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

        private bool IsNavigateLeftButton(ButtonControl button)
        {
            if (button == null)
                return false;

            string name = button.name.ToLowerInvariant();

            return name == "leftarrow" ||
                   name == "a" ||
                   name == "dpadleft" ||
                   name == "left";
        }

        private bool IsNavigateRightButton(ButtonControl button)
        {
            if (button == null)
                return false;

            string name = button.name.ToLowerInvariant();

            return name == "rightarrow" ||
                   name == "d" ||
                   name == "dpadright" ||
                   name == "right";
        }

        private bool IsNavigateUpButton(ButtonControl button)
        {
            if (button == null)
                return false;

            string name = button.name.ToLowerInvariant();

            return name == "uparrow" ||
                   name == "w" ||
                   name == "dpadup" ||
                   name == "up";
        }

        private bool IsNavigateDownButton(ButtonControl button)
        {
            if (button == null)
                return false;

            string name = button.name.ToLowerInvariant();

            return name == "downarrow" ||
                   name == "s" ||
                   name == "dpaddown" ||
                   name == "down";
        }

        private void SetSlotReadyFromUI(int slotIndex)
        {
            SetSlotReady(slotIndex, true);
        }

        private void CancelSlotFromUI(int slotIndex)
        {
            CancelSlot(slotIndex);
        }

        private void SetSlotReady(int slotIndex, bool ready)
        {
            if (slotIndex < 0 || slotIndex >= slots.Count)
                return;

            JoinSlot slot = slots[slotIndex];

            if (!slot.IsJoined)
                return;

            slot.Ready = ready;

            if (slot.Ready)
                slot.SelectedOption = JoinSlotOption.Cancel;
            else
                slot.SelectedOption = JoinSlotOption.Ready;

            RefreshSlot(slotIndex);
            RefreshStartButton();

            if (debugLogs)
                Debug.Log($"[PlayerJoinMenu] Slot {slotIndex + 1} ready: {ready}", this);
        }

        private void CancelSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= slots.Count)
                return;

            slots[slotIndex].Clear();

            RefreshSlot(slotIndex);
            RefreshStartButton();

            if (debugLogs)
                Debug.Log($"[PlayerJoinMenu] Slot {slotIndex + 1} cancelled.", this);
        }

        private void BackButtonPressed()
        {
            if (HasJoinedPlayers())
                return;

            CloseJoinMenu();
        }

        private int FindFirstFreeSlotIndex()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (!slots[i].IsJoined)
                    return i;
            }

            return -1;
        }

        private int FindSlotIndexByDevice(InputDevice device)
        {
            if (device == null)
                return -1;

            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].Device == device)
                    return i;
            }

            return -1;
        }

        private bool HasJoinedPlayers()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].IsJoined)
                    return true;
            }

            return false;
        }

        private bool AllJoinedPlayersReady()
        {
            bool hasJoined = false;

            for (int i = 0; i < slots.Count; i++)
            {
                JoinSlot slot = slots[i];

                if (!slot.IsJoined)
                    continue;

                hasJoined = true;

                if (!slot.Ready)
                    return false;
            }

            return hasJoined;
        }

        private void StartGame()
        {
            if (isLoadingGame)
                return;

            if (!AllJoinedPlayersReady())
                return;

            List<InputDevice> joinedDevices = new List<InputDevice>();

            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].IsJoined)
                    joinedDevices.Add(slots[i].Device);
            }

            GameSessionManager session = GameSessionManager.EnsureExists();
            session.SetJoinedDevices(joinedDevices);

            if (levelSelectMenuManager == null)
            {
                Debug.LogError("[PlayerJoinMenu] Missing LevelSelectMenuManager.", this);
                return;
            }

            isOpen = false;

            if (joinPanel != null)
                joinPanel.SetActive(false);

            levelSelectMenuManager.OpenLevelSelectMenu();
        }

        private void ClearAllSlots()
        {
            for (int i = 0; i < slots.Count; i++)
                slots[i].Clear();
        }

        private void RefreshAllSlots()
        {
            for (int i = 0; i < slotUIs.Length; i++)
                RefreshSlot(i);
        }

        private void RefreshSlot(int index)
        {
            if (index < 0 || index >= slotUIs.Length)
                return;

            PlayerJoinSlotUI ui = slotUIs[index];

            if (ui == null)
                return;

            if (index >= slots.Count)
            {
                ui.SetEmpty();
                return;
            }

            JoinSlot slot = slots[index];

            if (!slot.IsJoined)
            {
                ui.SetEmpty();
                return;
            }

            ui.SetJoined(
                index + 1,
                GetDeviceDisplayName(slot.Device),
                slot.Ready,
                slot.SelectedOption
            );
        }

        private void RefreshStartButton()
        {
            if (startGameButton == null)
                return;

            startGameButton.interactable = HasJoinedPlayers() && AllJoinedPlayersReady() && !isLoadingGame;
        }

        private string GetDeviceDisplayName(InputDevice device)
        {
            if (device == null)
                return "Missing Device";

            if (!string.IsNullOrWhiteSpace(device.displayName))
                return device.displayName;

            return device.name;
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