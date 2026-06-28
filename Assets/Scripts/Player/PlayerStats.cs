using UnityEngine;

namespace RaccoonFeast
{
    public class PlayerStats : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerInputReader inputReader;

        [Header("Display")]
        [SerializeField] private string playerDisplayName = "";

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;

        public string PlayerDisplayName
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(playerDisplayName))
                    return playerDisplayName;

                int index = PlayerIndex;
                return index >= 0 ? $"Player {index + 1}" : gameObject.name;
            }
        }

        public int PlayerIndex => inputReader != null ? inputReader.PlayerIndex : -1;

        public int ItemsPickedUp { get; private set; }
        public int ItemsDropped { get; private set; }
        public int ItemsDelivered { get; private set; }

        public int RequiredIngredientsDelivered { get; private set; }
        public int ExtraLootDelivered { get; private set; }
        public int DuplicateRequiredLootDelivered { get; private set; }

        public int ScoreContributed { get; private set; }
        public int NoiseGenerated { get; private set; }

        public int EmptyInteractAttempts { get; private set; }
        public int ClumsyScore { get; private set; }

        private void Reset()
        {
            inputReader = GetComponent<PlayerInputReader>();
        }

        private void Awake()
        {
            if (inputReader == null)
                inputReader = GetComponent<PlayerInputReader>();

            if (string.IsNullOrWhiteSpace(playerDisplayName))
                playerDisplayName = GetDefaultDisplayName();
        }

        private string GetDefaultDisplayName()
        {
            int index = PlayerIndex;
            return index >= 0 ? $"Player {index + 1}" : gameObject.name;
        }

        public void SetPlayerDisplayName(string newDisplayName)
        {
            if (string.IsNullOrWhiteSpace(newDisplayName))
                return;

            playerDisplayName = newDisplayName;

            if (debugLogs)
                Debug.Log($"[PlayerStats] Display name set to: {playerDisplayName}", this);
        }

        public void SetPlayerDisplayNameBySlot(int slotIndex)
        {
            int playerNumber = Mathf.Max(1, slotIndex + 1);
            SetPlayerDisplayName($"Player {playerNumber}");
        }

        public void RegisterPickup(Carryable carryable)
        {
            ItemsPickedUp++;

            if (debugLogs)
                Debug.Log($"[{PlayerDisplayName} Stats] Picked up: {(carryable != null ? carryable.name : "Unknown")}", this);
        }

        public void RegisterDrop(Carryable carryable)
        {
            ItemsDropped++;
            ClumsyScore++;

            if (debugLogs)
                Debug.Log($"[{PlayerDisplayName} Stats] Dropped: {(carryable != null ? carryable.name : "Unknown")}", this);
        }

        public void RegisterEmptyInteract()
        {
            EmptyInteractAttempts++;
            ClumsyScore++;

            if (debugLogs)
                Debug.Log($"[{PlayerDisplayName} Stats] Empty interact.", this);
        }

        public void RegisterDeposit(RecipeDepositResult result)
        {
            if (!result.Success)
                return;

            ItemsDelivered++;
            ScoreContributed += result.LootPoints;

            switch (result.Kind)
            {
                case RecipeDepositKind.RequiredProgress:
                    RequiredIngredientsDelivered++;
                    break;

                case RecipeDepositKind.ExtraLoot:
                case RecipeDepositKind.NoActiveRecipe:
                    ExtraLootDelivered++;
                    break;

                case RecipeDepositKind.RequiredDuplicate:
                    DuplicateRequiredLootDelivered++;
                    ExtraLootDelivered++;
                    break;
            }

            if (debugLogs)
            {
                string lootName = result.LootDefinition != null ? result.LootDefinition.DisplayName : "Unknown";
                Debug.Log($"[{PlayerDisplayName} Stats] Delivered: {lootName} | Kind: {result.Kind}", this);
            }
        }

        public void RegisterNoise(int amount)
        {
            if (amount <= 0)
                return;

            NoiseGenerated += amount;

            if (debugLogs)
                Debug.Log($"[{PlayerDisplayName} Stats] Noise +{amount}", this);
        }

        public void ResetStats()
        {
            ItemsPickedUp = 0;
            ItemsDropped = 0;
            ItemsDelivered = 0;

            RequiredIngredientsDelivered = 0;
            ExtraLootDelivered = 0;
            DuplicateRequiredLootDelivered = 0;

            ScoreContributed = 0;
            NoiseGenerated = 0;

            EmptyInteractAttempts = 0;
            ClumsyScore = 0;
        }
    }
}