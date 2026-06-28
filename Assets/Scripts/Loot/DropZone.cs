using UnityEngine;
using UnityEngine.Events;

namespace RaccoonFeast
{
    [RequireComponent(typeof(Collider2D))]
    public class DropZone : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private bool autoDepositOnEnter = true;
        [SerializeField] private bool destroyLootOnDeposit = true;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;

        [Header("Events")]
        public UnityEvent OnLootDeposited;

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!autoDepositOnEnter)
                return;

            TryDepositFromCollider(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!autoDepositOnEnter)
                return;

            TryDepositFromCollider(other);
        }

        private void TryDepositFromCollider(Collider2D other)
        {
            PlayerInteractor playerInteractor = other.GetComponentInParent<PlayerInteractor>();

            if (playerInteractor == null)
                return;

            if (!playerInteractor.IsCarrying)
                return;

            if (!playerInteractor.TryDepositCarriedObject(out Carryable carryable, out LootItem lootItem))
                return;

            RecipeDepositResult depositResult = RecipeDepositResult.Failed();

            if (lootItem != null)
            {
                if (RecipeManager.Instance != null)
                {
                    depositResult = RecipeManager.Instance.DepositLoot(lootItem);
                }
                else if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.AddScore(lootItem.Points);

                    depositResult = new RecipeDepositResult
                    {
                        Success = true,
                        LootItem = lootItem,
                        LootDefinition = lootItem.Definition,
                        LootPoints = lootItem.Points,
                        Kind = RecipeDepositKind.NoActiveRecipe
                    };
                }
            }

            if (playerInteractor.PlayerStats != null && depositResult.Success)
                playerInteractor.PlayerStats.RegisterDeposit(depositResult);

            if (debugLogs)
            {
                string lootName = lootItem != null ? lootItem.DisplayName : carryable != null ? carryable.name : "Unknown";
                string playerName = playerInteractor.PlayerStats != null ? playerInteractor.PlayerStats.PlayerDisplayName : playerInteractor.name;

                Debug.Log($"[DropZone] {playerName} deposited: {lootName}", this);
            }

            OnLootDeposited?.Invoke();

            if (destroyLootOnDeposit && carryable != null)
                Destroy(carryable.gameObject);
        }
    }
}