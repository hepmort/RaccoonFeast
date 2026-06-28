using UnityEngine;

namespace RaccoonFeast
{
    public class PlayerSpawnManager : MonoBehaviour
    {
        public static PlayerSpawnManager Instance { get; private set; }

        [Header("Spawn Points")]
        [SerializeField] private Transform[] spawnPoints;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;

        private int nextSpawnIndex;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[PlayerSpawnManager] Duplicate manager found. Destroying duplicate.", this);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            nextSpawnIndex = 0;
        }

        public Transform GetNextSpawnPoint()
        {
            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                Debug.LogWarning("[PlayerSpawnManager] No spawn points assigned.", this);
                return null;
            }

            int index = nextSpawnIndex;
            nextSpawnIndex++;

            if (index >= spawnPoints.Length)
                index = spawnPoints.Length - 1;

            Transform spawnPoint = spawnPoints[index];

            if (debugLogs)
            {
                Debug.Log(
                    $"[PlayerSpawnManager] Giving spawn {index}: " +
                    $"{(spawnPoint != null ? spawnPoint.name : "NULL")}",
                    this
                );
            }

            return spawnPoint;
        }

        public void ResetSpawnIndex()
        {
            nextSpawnIndex = 0;
        }
    }
}