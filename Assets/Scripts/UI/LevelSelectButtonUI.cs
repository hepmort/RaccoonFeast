using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RaccoonFeast
{
    public class LevelSelectButtonUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private GameObject selectedObject;

        private LevelDefinition level;

        public LevelDefinition Level => level;

        public event Action<LevelDefinition> Clicked;

        private void Reset()
        {
            button = GetComponent<Button>();
            nameText = GetComponentInChildren<TMP_Text>();
        }

        private void Awake()
        {
            if (button != null)
                button.onClick.AddListener(HandleClicked);
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(HandleClicked);
        }

        public void Setup(LevelDefinition levelDefinition)
        {
            level = levelDefinition;

            if (nameText != null)
                nameText.text = level != null ? level.DisplayName : "Missing Level";

            if (descriptionText != null)
                descriptionText.text = level != null ? level.Description : string.Empty;

            SetSelected(false);
        }

        public void SetSelected(bool selected)
        {
            if (selectedObject != null)
                selectedObject.SetActive(selected);
        }

        private void HandleClicked()
        {
            if (level == null)
                return;

            Clicked?.Invoke(level);
        }
    }
}