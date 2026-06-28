using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace RaccoonFeast
{
    public class MainMenuManager : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private PlayerJoinMenuManager joinMenuManager;
        [SerializeField] private ConfirmationPopup confirmationPopup;

        [Header("Buttons")]
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button exitGameButton;

        private void Awake()
        {
            if (newGameButton != null)
                newGameButton.onClick.AddListener(NewGame);

            if (exitGameButton != null)
                exitGameButton.onClick.AddListener(ExitGame);

            if (mainPanel != null)
                mainPanel.SetActive(true);
        }

        private void OnDestroy()
        {
            if (newGameButton != null)
                newGameButton.onClick.RemoveListener(NewGame);

            if (exitGameButton != null)
                exitGameButton.onClick.RemoveListener(ExitGame);
        }

        public void NewGame()
        {
            if (joinMenuManager == null)
            {
                Debug.LogError("[MainMenuManager] Missing PlayerJoinMenuManager.", this);
                return;
            }

            joinMenuManager.OpenJoinMenu();
        }

        public void ExitGame()
        {
            if (confirmationPopup == null)
            {
                ExitGameConfirmed();
                return;
            }

            confirmationPopup.Show(
                "¿Seguro que quieres salir del juego?",
                ExitGameConfirmed
            );
        }

        private void ExitGameConfirmed()
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
    Application.Quit();
#endif
        }
    }
}