using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace RaccoonFeast
{
    public class RecipeUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RecipeManager recipeManager;
        [SerializeField] private TMP_Text recipeTitleText;
        [SerializeField] private Transform ingredientListRoot;
        [SerializeField] private RecipeIngredientUI ingredientRowPrefab;

        [Header("Text")]
        [SerializeField] private string noRecipeText = "No Recipe";

        private readonly List<RecipeIngredientUI> spawnedRows = new List<RecipeIngredientUI>();
        private bool subscribed;

        private void Awake()
        {
            if (recipeManager == null)
                recipeManager = RecipeManager.Instance;
        }

        private void OnEnable()
        {
            TrySubscribe();
            Rebuild();
        }

        private void Start()
        {
            if (recipeManager == null)
                recipeManager = RecipeManager.Instance;

            TrySubscribe();
            Rebuild();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void TrySubscribe()
        {
            if (subscribed)
                return;

            if (recipeManager == null)
                recipeManager = RecipeManager.Instance;

            if (recipeManager == null)
                return;

            recipeManager.RecipeStarted += HandleRecipeStarted;
            recipeManager.RecipeProgressChanged += HandleRecipeProgressChanged;
            recipeManager.RecipeCompletedEvent += HandleRecipeCompleted;

            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed)
                return;

            if (recipeManager != null)
            {
                recipeManager.RecipeStarted -= HandleRecipeStarted;
                recipeManager.RecipeProgressChanged -= HandleRecipeProgressChanged;
                recipeManager.RecipeCompletedEvent -= HandleRecipeCompleted;
            }

            subscribed = false;
        }

        private void HandleRecipeStarted(RecipeDefinition recipe)
        {
            Rebuild();
        }

        private void HandleRecipeProgressChanged()
        {
            RefreshRows();
        }

        private void HandleRecipeCompleted(RecipeDefinition recipe)
        {
            RefreshRows();
        }

        public void Rebuild()
        {
            ClearRows();

            if (recipeManager == null)
                recipeManager = RecipeManager.Instance;

            RecipeDefinition recipe = recipeManager != null ? recipeManager.ActiveRecipe : null;

            if (recipeTitleText != null)
                recipeTitleText.text = recipe != null ? recipe.DisplayName : noRecipeText;

            if (recipe == null)
                return;

            if (ingredientListRoot == null || ingredientRowPrefab == null)
                return;

            IReadOnlyList<RecipeIngredientRequirement> requirements = recipe.RequiredIngredients;

            for (int i = 0; i < requirements.Count; i++)
            {
                RecipeIngredientRequirement requirement = requirements[i];

                if (requirement == null || requirement.Loot == null)
                    continue;

                RecipeIngredientUI row = Instantiate(ingredientRowPrefab, ingredientListRoot);
                row.Setup(requirement.Loot);

                spawnedRows.Add(row);
            }

            RefreshRows();
        }

        private void RefreshRows()
        {
            for (int i = 0; i < spawnedRows.Count; i++)
            {
                if (spawnedRows[i] != null)
                    spawnedRows[i].Refresh();
            }
        }

        private void ClearRows()
        {
            for (int i = spawnedRows.Count - 1; i >= 0; i--)
            {
                if (spawnedRows[i] != null)
                    Destroy(spawnedRows[i].gameObject);
            }

            spawnedRows.Clear();
        }
    }
}