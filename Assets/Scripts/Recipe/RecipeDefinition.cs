using System;
using System.Collections.Generic;
using UnityEngine;

namespace RaccoonFeast
{
    [CreateAssetMenu(menuName = "Raccoon Feast/Recipe Definition")]
    public class RecipeDefinition : UniqueIdAsset
    {
        [Header("Recipe Info")]
        [SerializeField] private string displayName = "Recipe";

        [Header("Scoring")]
        [SerializeField] private int completionBonus = 1000;

        [Header("Required Ingredients")]
        [SerializeField] private List<RecipeIngredientRequirement> requiredIngredients = new List<RecipeIngredientRequirement>();

        protected override string IdPrefix => "recipe";

        public string DisplayName => displayName;
        public int CompletionBonus => completionBonus;
        public IReadOnlyList<RecipeIngredientRequirement> RequiredIngredients => requiredIngredients;
    }

    [Serializable]
    public class RecipeIngredientRequirement
    {
        [SerializeField] private LootDefinition loot;
        [SerializeField] private int requiredAmount = 1;

        public LootDefinition Loot => loot;
        public int RequiredAmount => Mathf.Max(1, requiredAmount);

        public string DisplayName => loot != null ? loot.DisplayName : "Missing Loot";
        public string LootId => loot != null ? loot.Id : string.Empty;
    }
}