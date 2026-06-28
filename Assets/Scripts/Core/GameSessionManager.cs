using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RaccoonFeast
{
    public class GameSessionManager : MonoBehaviour
    {
        public static GameSessionManager Instance { get; private set; }

        [Header("Scenes")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private readonly List<JoinedPlayerData> joinedPlayers = new List<JoinedPlayerData>();

        private LevelDefinition selectedLevel;
        private bool isLoadingGame;
        private bool openLevelSelectOnMainMenu;

        public IReadOnlyList<JoinedPlayerData> JoinedPlayers => joinedPlayers;
        public bool HasJoinedPlayers => joinedPlayers.Count > 0;
        public LevelDefinition SelectedLevel => selectedLevel;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public static GameSessionManager EnsureExists()
        {
            if (Instance != null)
                return Instance;

            GameObject go = new GameObject("GameSessionManager");
            return go.AddComponent<GameSessionManager>();
        }

        public void SetJoinedDevices(List<InputDevice> devices)
        {
            joinedPlayers.Clear();

            if (devices == null)
                return;

            for (int i = 0; i < devices.Count; i++)
            {
                InputDevice device = devices[i];

                if (device == null)
                    continue;

                joinedPlayers.Add(new JoinedPlayerData(i, device));
            }
        }

        public void SetSelectedLevel(LevelDefinition level)
        {
            selectedLevel = level;
        }

        public void BeginLoadSelectedLevel(LevelDefinition level)
        {
            if (isLoadingGame)
                return;

            if (level == null)
            {
                Debug.LogError("[GameSessionManager] Cannot load null level.", this);
                return;
            }

            selectedLevel = level;
            StartCoroutine(LoadGameRoutine(level));
        }

        public void RestartCurrentLevel()
        {
            if (selectedLevel == null)
            {
                Debug.LogWarning("[GameSessionManager] Cannot restart. No selected level.", this);
                return;
            }

            Time.timeScale = 1f;
            BeginLoadSelectedLevel(selectedLevel);
        }

        public void BackToMainMenuAndClearSession()
        {
            Time.timeScale = 1f;
            ClearSession();

            if (string.IsNullOrWhiteSpace(mainMenuSceneName))
            {
                Debug.LogError("[GameSessionManager] Main menu scene name is empty.", this);
                return;
            }

            SceneManager.LoadScene(mainMenuSceneName, LoadSceneMode.Single);
        }

        public void GoToLevelSelect()
        {
            Time.timeScale = 1f;

            if (!HasJoinedPlayers)
            {
                Debug.LogWarning("[GameSessionManager] Cannot go to level select. No joined players.", this);
                return;
            }

            openLevelSelectOnMainMenu = true;

            if (string.IsNullOrWhiteSpace(mainMenuSceneName))
            {
                Debug.LogError("[GameSessionManager] Main menu scene name is empty.", this);
                return;
            }

            SceneManager.LoadScene(mainMenuSceneName, LoadSceneMode.Single);
        }

        public bool ConsumeOpenLevelSelectOnMainMenuRequest()
        {
            if (!openLevelSelectOnMainMenu)
                return false;

            openLevelSelectOnMainMenu = false;
            return true;
        }

        private IEnumerator LoadGameRoutine(LevelDefinition level)
        {
            isLoadingGame = true;
            Time.timeScale = 1f;

            if (string.IsNullOrWhiteSpace(level.PlayerManagerSceneName))
            {
                Debug.LogError("[GameSessionManager] PlayerManager scene name is empty.", this);
                isLoadingGame = false;
                yield break;
            }

            if (string.IsNullOrWhiteSpace(level.LevelSceneName))
            {
                Debug.LogError("[GameSessionManager] Level scene name is empty.", this);
                isLoadingGame = false;
                yield break;
            }

            AsyncOperation managerLoad = SceneManager.LoadSceneAsync(level.PlayerManagerSceneName, LoadSceneMode.Single);

            while (managerLoad != null && !managerLoad.isDone)
                yield return null;

            AsyncOperation levelLoad = SceneManager.LoadSceneAsync(level.LevelSceneName, LoadSceneMode.Additive);

            while (levelLoad != null && !levelLoad.isDone)
                yield return null;

            Scene loadedLevelScene = SceneManager.GetSceneByName(level.LevelSceneName);

            if (loadedLevelScene.IsValid())
                SceneManager.SetActiveScene(loadedLevelScene);

            yield return null;

            ApplySelectedLevelToRound(level);
            SpawnSessionPlayers();

            yield return null;

            StartRound();

            isLoadingGame = false;
        }

        private void ApplySelectedLevelToRound(LevelDefinition level)
        {
            RoundManager roundManager = Object.FindObjectOfType<RoundManager>();

            if (roundManager == null)
            {
                Debug.LogWarning("[GameSessionManager] No RoundManager found after loading PlayerManager scene.", this);
                return;
            }

            if (level.RecipeToStart != null)
                roundManager.SetRecipeToStart(level.RecipeToStart);
        }

        private void SpawnSessionPlayers()
        {
            SessionPlayerSpawner spawner = Object.FindObjectOfType<SessionPlayerSpawner>();

            if (spawner == null)
            {
                Debug.LogWarning("[GameSessionManager] No SessionPlayerSpawner found.", this);
                return;
            }

            spawner.SpawnSessionPlayers();
        }

        private void StartRound()
        {
            RoundManager roundManager = Object.FindObjectOfType<RoundManager>();

            if (roundManager == null)
            {
                Debug.LogWarning("[GameSessionManager] No RoundManager found. Cannot start round.", this);
                return;
            }

            roundManager.StartRound();
        }

        public void ClearSession()
        {
            joinedPlayers.Clear();
            selectedLevel = null;
            isLoadingGame = false;
            openLevelSelectOnMainMenu = false;
        }
    }

    public class JoinedPlayerData
    {
        public int PlayerIndex { get; }
        public InputDevice Device { get; }

        public string DeviceName
        {
            get
            {
                if (Device == null)
                    return "Missing Device";

                if (!string.IsNullOrWhiteSpace(Device.displayName))
                    return Device.displayName;

                return Device.name;
            }
        }

        public JoinedPlayerData(int playerIndex, InputDevice device)
        {
            PlayerIndex = playerIndex;
            Device = device;
        }
    }
}