using UnityEngine;

namespace RaccoonFeast
{
    [CreateAssetMenu(menuName = "Raccoon Feast/Loot Definition")]
    public class LootDefinition : UniqueIdAsset
    {
        [Header("Loot Info")]
        [SerializeField] private string displayName = "Loot";

        [Header("Scoring")]
        [SerializeField] private int points = 10;

        [Header("Weight")]
        [SerializeField] private float weight = 1f;

        [Header("Noise")]
        [SerializeField] private float noiseOnDrop = 5f;
        [SerializeField] private float noiseOnHardCollision = 8f;

        protected override string IdPrefix => "loot";

        public string DisplayName => displayName;
        public int Points => points;
        public float Weight => weight;
        public float NoiseOnDrop => noiseOnDrop;
        public float NoiseOnHardCollision => noiseOnHardCollision;
    }
}