using TMPro;
using UnityEngine;

namespace RaccoonFeast
{
    public class RecipeIngredientUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TMP_Text labelText;

        [Header("Text")]
        [SerializeField] private string incompletePrefix = "[ ]";
        [SerializeField] private string completePrefix = "[✓]";

        private LootDefinition loot;

        public LootDefinition Loot => loot;

        private void Reset()
        {
            labelText = GetComponentInChildren<TMP_Text>();
        }

        public void Setup(LootDefinition lootDefinition)
        {
            loot = lootDefinition;
            Refresh();
        }

        public void Refresh()
        {
            if (labelText == null)
                return;

            if (loot == null)
            {
                labelText.text = "[?] Missing Loot";
                return;
            }

            RecipeManager recipeManager = RecipeManager.Instance;

            if (recipeManager == null)
            {
                labelText.text = $"{incompletePrefix} {loot.DisplayName}";
                return;
            }

            int delivered = recipeManager.GetDeliveredAmount(loot);
            int required = recipeManager.GetRequiredAmount(loot);
            bool complete = required > 0 && delivered >= required;

            string prefix = complete ? completePrefix : incompletePrefix;

            if (required <= 1)
                labelText.text = $"{prefix} {loot.DisplayName}";
            else
                labelText.text = $"{prefix} {loot.DisplayName} {delivered}/{required}";
        }
    }
}