using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace RaccoonFeast
{
    public class RecipeManager : MonoBehaviour
    {
        public static RecipeManager Instance { get; private set; }

        [Header("Recipe")]
        [SerializeField] private RecipeDefinition activeRecipe;
        [SerializeField] private bool startRecipeOnStart = false;

        [Header("Scoring")]
        [SerializeField] private bool addLootPointsOnDeposit = true;
        [SerializeField] private bool addCompletionBonus = true;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;

        [Header("Events")]
        public UnityEvent OnRecipeStarted;
        public UnityEvent OnRecipeProgressChanged;
        public UnityEvent OnRecipeCompleted;

        private readonly Dictionary<string, RecipeIngredientRequirement> requirementsByLootId = new Dictionary<string, RecipeIngredientRequirement>();
        private readonly Dictionary<string, int> deliveredAmountsByLootId = new Dictionary<string, int>();

        private bool recipeCompleted;

        public RecipeDefinition ActiveRecipe => activeRecipe;
        public bool RecipeCompleted => recipeCompleted;

        public event Action<RecipeDefinition> RecipeStarted;
        public event Action RecipeProgressChanged;
        public event Action<RecipeDefinition> RecipeCompletedEvent;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            if (startRecipeOnStart && activeRecipe != null)
                StartRecipe(activeRecipe);
        }

        public void StartRecipe(RecipeDefinition recipe)
        {
            activeRecipe = recipe;
            recipeCompleted = false;

            requirementsByLootId.Clear();
            deliveredAmountsByLootId.Clear();

            if (activeRecipe == null)
            {
                Debug.LogWarning("[RecipeManager] Tried to start a null recipe.", this);
                return;
            }

            IReadOnlyList<RecipeIngredientRequirement> requirements = activeRecipe.RequiredIngredients;

            for (int i = 0; i < requirements.Count; i++)
            {
                RecipeIngredientRequirement requirement = requirements[i];

                if (requirement == null || requirement.Loot == null)
                    continue;

                string lootId = requirement.Loot.Id;

                if (string.IsNullOrWhiteSpace(lootId))
                    continue;

                if (requirementsByLootId.ContainsKey(lootId))
                {
                    Debug.LogWarning(
                        $"[RecipeManager] Duplicate ingredient in recipe: {requirement.Loot.DisplayName}. Only the first one will be used.",
                        activeRecipe
                    );

                    continue;
                }

                requirementsByLootId.Add(lootId, requirement);
                deliveredAmountsByLootId.Add(lootId, 0);
            }

            if (debugLogs)
                Debug.Log($"[RecipeManager] Started recipe: {activeRecipe.DisplayName}", this);

            OnRecipeStarted?.Invoke();
            RecipeStarted?.Invoke(activeRecipe);

            NotifyProgressChanged();
        }

        public RecipeDepositResult DepositLoot(LootItem lootItem)
        {
            if (lootItem == null)
                return RecipeDepositResult.Failed();

            if (!lootItem.HasDefinition)
            {
                Debug.LogWarning($"[RecipeManager] LootItem has no LootDefinition: {lootItem.name}", lootItem);
                return RecipeDepositResult.Failed();
            }

            RecipeDepositResult result = new RecipeDepositResult
            {
                Success = true,
                LootItem = lootItem,
                LootDefinition = lootItem.Definition,
                LootPoints = lootItem.Points,
                Kind = RecipeDepositKind.Invalid,
                CountedForRecipe = false,
                CompletedRecipe = false
            };

            if (addLootPointsOnDeposit && ScoreManager.Instance != null)
                ScoreManager.Instance.AddScore(lootItem.Points);

            if (activeRecipe == null)
            {
                result.Kind = RecipeDepositKind.NoActiveRecipe;

                if (debugLogs)
                    Debug.Log($"[RecipeManager] Deposited loot with no active recipe: {lootItem.DisplayName}", lootItem);

                NotifyProgressChanged();
                return result;
            }

            string lootId = lootItem.Id;

            if (string.IsNullOrWhiteSpace(lootId))
                return RecipeDepositResult.Failed();

            bool isRequiredIngredient = requirementsByLootId.ContainsKey(lootId);

            if (!isRequiredIngredient)
            {
                result.Kind = RecipeDepositKind.ExtraLoot;

                if (debugLogs)
                    Debug.Log($"[RecipeManager] Extra loot deposited: {lootItem.DisplayName} | +{lootItem.Points}", lootItem);

                NotifyProgressChanged();
                return result;
            }

            RecipeIngredientRequirement requirement = requirementsByLootId[lootId];
            int currentDelivered = deliveredAmountsByLootId[lootId];
            int requiredAmount = requirement.RequiredAmount;

            if (currentDelivered >= requiredAmount)
            {
                result.Kind = RecipeDepositKind.RequiredDuplicate;

                if (debugLogs)
                    Debug.Log($"[RecipeManager] Extra copy deposited: {lootItem.DisplayName}. Recipe already has enough.", lootItem);

                NotifyProgressChanged();
                return result;
            }

            deliveredAmountsByLootId[lootId] = currentDelivered + 1;

            result.Kind = RecipeDepositKind.RequiredProgress;
            result.CountedForRecipe = true;

            if (debugLogs)
            {
                Debug.Log(
                    $"[RecipeManager] Required ingredient delivered: {lootItem.DisplayName} " +
                    $"{deliveredAmountsByLootId[lootId]}/{requiredAmount}",
                    lootItem
                );
            }

            NotifyProgressChanged();

            if (!recipeCompleted && IsRecipeComplete())
            {
                CompleteRecipe();
                result.CompletedRecipe = true;
            }

            return result;
        }

        private bool IsRecipeComplete()
        {
            if (activeRecipe == null)
                return false;

            foreach (KeyValuePair<string, RecipeIngredientRequirement> pair in requirementsByLootId)
            {
                string lootId = pair.Key;
                int requiredAmount = pair.Value.RequiredAmount;

                deliveredAmountsByLootId.TryGetValue(lootId, out int deliveredAmount);

                if (deliveredAmount < requiredAmount)
                    return false;
            }

            return true;
        }

        private void CompleteRecipe()
        {
            recipeCompleted = true;

            if (addCompletionBonus && activeRecipe != null && ScoreManager.Instance != null)
                ScoreManager.Instance.AddScore(activeRecipe.CompletionBonus);

            if (debugLogs)
                Debug.Log($"[RecipeManager] Recipe completed: {activeRecipe.DisplayName}", this);

            OnRecipeCompleted?.Invoke();
            RecipeCompletedEvent?.Invoke(activeRecipe);
        }

        private void NotifyProgressChanged()
        {
            OnRecipeProgressChanged?.Invoke();
            RecipeProgressChanged?.Invoke();
        }

        public int GetDeliveredAmount(LootDefinition loot)
        {
            if (loot == null)
                return 0;

            string lootId = loot.Id;

            if (deliveredAmountsByLootId.TryGetValue(lootId, out int delivered))
                return delivered;

            return 0;
        }

        public int GetRequiredAmount(LootDefinition loot)
        {
            if (loot == null)
                return 0;

            string lootId = loot.Id;

            if (requirementsByLootId.TryGetValue(lootId, out RecipeIngredientRequirement requirement))
                return requirement.RequiredAmount;

            return 0;
        }

        public bool IsLootRequired(LootDefinition loot)
        {
            if (loot == null)
                return false;

            return requirementsByLootId.ContainsKey(loot.Id);
        }

        public bool IsLootRequirementComplete(LootDefinition loot)
        {
            if (loot == null)
                return false;

            int required = GetRequiredAmount(loot);

            if (required <= 0)
                return false;

            int delivered = GetDeliveredAmount(loot);
            return delivered >= required;
        }
    }
}