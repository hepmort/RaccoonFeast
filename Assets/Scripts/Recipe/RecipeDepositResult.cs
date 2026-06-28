namespace RaccoonFeast
{
    public struct RecipeDepositResult
    {
        public bool Success;
        public LootItem LootItem;
        public LootDefinition LootDefinition;

        public RecipeDepositKind Kind;

        public int LootPoints;
        public bool CountedForRecipe;
        public bool CompletedRecipe;

        public bool IsRequiredIngredient =>
            Kind == RecipeDepositKind.RequiredProgress ||
            Kind == RecipeDepositKind.RequiredDuplicate;

        public bool IsExtraLoot =>
            Kind == RecipeDepositKind.ExtraLoot ||
            Kind == RecipeDepositKind.NoActiveRecipe;

        public static RecipeDepositResult Failed()
        {
            return new RecipeDepositResult
            {
                Success = false,
                Kind = RecipeDepositKind.Invalid
            };
        }
    }
}