using UnityEngine;

namespace RaccoonFeast
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerSpawnOnJoin : MonoBehaviour
    {
        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;

        private bool spawned;

        private void Start()
        {
            Spawn();
        }

        private void Spawn()
        {
            if (spawned)
                return;

            spawned = true;

            if (PlayerSpawnManager.Instance == null)
            {
                Debug.LogWarning("[PlayerSpawnOnJoin] No PlayerSpawnManager found in scene.", this);
                return;
            }

            Transform spawnPoint = PlayerSpawnManager.Instance.GetNextSpawnPoint();

            if (spawnPoint == null)
            {
                Debug.LogWarning("[PlayerSpawnOnJoin] Spawn point is null.", this);
                return;
            }

            PlayerController controller = GetComponent<PlayerController>();

            if (controller != null)
            {
                controller.Teleport(spawnPoint.position);
            }
            else
            {
                transform.position = spawnPoint.position;
            }

            transform.rotation = spawnPoint.rotation;

            if (debugLogs)
            {
                Debug.Log(
                    $"[PlayerSpawnOnJoin] {name} moved to {spawnPoint.name} at {spawnPoint.position}",
                    this
                );
            }
        }
    }
}