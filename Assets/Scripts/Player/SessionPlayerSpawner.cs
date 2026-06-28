using UnityEngine;
using UnityEngine.InputSystem;

namespace RaccoonFeast
{
    public class SessionPlayerSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private PlayerInputManager playerInputManager;

        [Header("Behaviour")]
        [SerializeField] private bool spawnPlayersOnStart = true;
        [SerializeField] private bool disableJoiningWhenUsingSession = true;
        [SerializeField] private bool clearSessionAfterSpawn = false;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;

        private bool spawned;

        private void Awake()
        {
            if (playerInputManager == null)
                playerInputManager = FindObjectOfType<PlayerInputManager>();
        }

        private void Start()
        {
            if (spawnPlayersOnStart)
                SpawnSessionPlayers();
        }

        public void SpawnSessionPlayers()
        {
            if (spawned)
                return;

            spawned = true;

            GameSessionManager session = GameSessionManager.Instance;

            if (session == null || !session.HasJoinedPlayers)
            {
                if (debugLogs)
                    Debug.Log("[SessionPlayerSpawner] No session players found. PlayerInputManager can be used for manual joining.", this);

                return;
            }

            if (playerPrefab == null)
            {
                Debug.LogError("[SessionPlayerSpawner] Missing Player Prefab.", this);
                return;
            }

            if (playerInputManager != null && disableJoiningWhenUsingSession)
                playerInputManager.DisableJoining();

            for (int i = 0; i < session.JoinedPlayers.Count; i++)
            {
                JoinedPlayerData data = session.JoinedPlayers[i];

                if (data == null || data.Device == null)
                    continue;

                PlayerInput playerInput = PlayerInput.Instantiate(
                    playerPrefab,
                    data.PlayerIndex,
                    null,
                    -1,
                    data.Device
                );

                if (playerInput != null)
                {
                    int playerNumber = data.PlayerIndex + 1;

                    playerInput.gameObject.name = $"Player_Raccoon_{playerNumber}";

                    PlayerStats stats = playerInput.GetComponent<PlayerStats>();

                    if (stats != null)
                        stats.SetPlayerDisplayNameBySlot(data.PlayerIndex);

                    if (debugLogs)
                    {
                        Debug.Log(
                            $"[SessionPlayerSpawner] Spawned Player {playerNumber} with device {data.DeviceName}",
                            playerInput
                        );
                    }
                }
            }

            if (clearSessionAfterSpawn)
                session.ClearSession();
        }
    }
}