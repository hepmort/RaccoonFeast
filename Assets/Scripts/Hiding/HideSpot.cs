using System.Collections.Generic;
using UnityEngine;

namespace RaccoonFeast
{
    [RequireComponent(typeof(Collider2D))]
    public class HideSpot : MonoBehaviour
    {
        [Header("Hide Spot")]
        [SerializeField] private Transform hidePoint;
        [SerializeField] private Transform exitPoint;
        [SerializeField] private int capacity = 1;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;

        private readonly List<PlayerHideController> hiddenPlayers = new List<PlayerHideController>();

        public bool HasSpace => hiddenPlayers.Count < capacity;
        public Transform HidePoint => hidePoint != null ? hidePoint : transform;
        public Transform ExitPoint => exitPoint != null ? exitPoint : transform;

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
        }

        public bool CanHide(PlayerHideController player)
        {
            if (player == null)
                return false;

            if (hiddenPlayers.Contains(player))
                return true;

            return HasSpace;
        }

        public bool TryEnter(PlayerHideController player)
        {
            if (!CanHide(player))
                return false;

            if (!hiddenPlayers.Contains(player))
                hiddenPlayers.Add(player);

            if (debugLogs)
                Debug.Log($"[HideSpot] {player.name} entered {name}", this);

            return true;
        }

        public void Exit(PlayerHideController player)
        {
            if (player == null)
                return;

            hiddenPlayers.Remove(player);

            if (debugLogs)
                Debug.Log($"[HideSpot] {player.name} exited {name}", this);
        }

        public Vector2 GetHidePosition()
        {
            return HidePoint.position;
        }

        public Vector2 GetExitPosition(PlayerHideController player)
        {
            if (exitPoint != null)
                return exitPoint.position;

            Vector2 direction = player != null
                ? ((Vector2)player.transform.position - (Vector2)transform.position).normalized
                : Vector2.down;

            if (direction.sqrMagnitude < 0.01f)
                direction = Vector2.down;

            return (Vector2)transform.position + direction * 0.75f;
        }
    }
}