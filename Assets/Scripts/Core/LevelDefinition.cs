using UnityEngine;

namespace RaccoonFeast
{
    [CreateAssetMenu(menuName = "Raccoon Feast/Level Definition")]
    public class LevelDefinition : UniqueIdAsset
    {
        [Header("Level Info")]
        [SerializeField] private string displayName = "Kitchen";
        [TextArea]
        [SerializeField] private string description = "A tiny kitchen full of snacks.";

        [Header("Scenes")]
        [SerializeField] private string playerManagerSceneName = "RF_PlayerManager";
        [SerializeField] private string levelSceneName = "RF_Level_Kitchen";

        [Header("Recipe")]
        [SerializeField] private RecipeDefinition recipeToStart;

        protected override string IdPrefix => "level";

        public string DisplayName => displayName;
        public string Description => description;
        public string PlayerManagerSceneName => playerManagerSceneName;
        public string LevelSceneName => levelSceneName;
        public RecipeDefinition RecipeToStart => recipeToStart;
    }
}