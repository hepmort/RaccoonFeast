using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RaccoonFeast
{
    public class PlayerJoinSlotUI : MonoBehaviour
    {
        [Header("Roots")]
        [SerializeField] private GameObject emptyRoot;
        [SerializeField] private GameObject joinedRoot;

        [Header("Texts")]
        [SerializeField] private TMP_Text slotTitleText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text deviceText;

        [Header("Buttons")]
        [SerializeField] private Button readyButton;
        [SerializeField] private Button cancelButton;

        [Header("Internal Selection Visuals")]
        [SerializeField] private GameObject readySelectedGO;
        [SerializeField] private GameObject cancelSelectedGO;

        [Header("Text Values")]
        [SerializeField] private string emptyStatus = "Press Submit to Join";
        [SerializeField] private string joinedStatus = "Not Ready";
        [SerializeField] private string readyStatus = "Ready";

        private int slotIndex;

        public event Action<int> ReadyClicked;
        public event Action<int> CancelClicked;

        private void Awake()
        {
            if (readyButton != null)
                readyButton.onClick.AddListener(HandleReadyClicked);

            if (cancelButton != null)
                cancelButton.onClick.AddListener(HandleCancelClicked);
        }

        private void OnDestroy()
        {
            if (readyButton != null)
                readyButton.onClick.RemoveListener(HandleReadyClicked);

            if (cancelButton != null)
                cancelButton.onClick.RemoveListener(HandleCancelClicked);
        }

        public void SetSlotIndex(int index)
        {
            slotIndex = index;
        }

        public void SetEmpty()
        {
            if (emptyRoot != null)
                emptyRoot.SetActive(true);

            if (joinedRoot != null)
                joinedRoot.SetActive(false);

            if (slotTitleText != null)
                slotTitleText.text = $"Slot {slotIndex + 1}";

            if (statusText != null)
                statusText.text = emptyStatus;

            if (deviceText != null)
                deviceText.text = string.Empty;

            if (readyButton != null)
                readyButton.gameObject.SetActive(false);

            if (cancelButton != null)
                cancelButton.gameObject.SetActive(false);

            SetOptionSelection(JoinSlotOption.Ready);
        }

        public void SetJoined(int playerNumber, string deviceName, bool ready, JoinSlotOption selectedOption)
        {
            if (emptyRoot != null)
                emptyRoot.SetActive(false);

            if (joinedRoot != null)
                joinedRoot.SetActive(true);

            if (slotTitleText != null)
                slotTitleText.text = $"Player {playerNumber}";

            if (statusText != null)
                statusText.text = ready ? readyStatus : joinedStatus;

            if (deviceText != null)
                deviceText.text = deviceName;

            if (readyButton != null)
                readyButton.gameObject.SetActive(!ready);

            if (cancelButton != null)
                cancelButton.gameObject.SetActive(true);

            if (ready && selectedOption == JoinSlotOption.Ready)
                selectedOption = JoinSlotOption.Cancel;

            SetOptionSelection(selectedOption);
        }

        public void SetOptionSelection(JoinSlotOption selectedOption)
        {
            if (readySelectedGO != null)
                readySelectedGO.SetActive(selectedOption == JoinSlotOption.Ready);

            if (cancelSelectedGO != null)
                cancelSelectedGO.SetActive(selectedOption == JoinSlotOption.Cancel);
        }

        private void HandleReadyClicked()
        {
            ReadyClicked?.Invoke(slotIndex);
        }

        private void HandleCancelClicked()
        {
            CancelClicked?.Invoke(slotIndex);
        }
    }
}