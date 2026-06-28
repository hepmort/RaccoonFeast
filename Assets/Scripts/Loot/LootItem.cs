using UnityEngine;

namespace RaccoonFeast
{
    public class LootItem : MonoBehaviour
    {
        [Header("Definition")]
        [SerializeField] private LootDefinition definition;

        [Header("Optional Overrides")]
        [SerializeField] private bool overridePoints = false;
        [SerializeField] private int pointsOverride = 10;

        [SerializeField] private bool overrideWeight = false;
        [SerializeField] private float weightOverride = 1f;

        [SerializeField] private bool overrideNoise = false;
        [SerializeField] private float noiseOnDropOverride = 5f;
        [SerializeField] private float noiseOnHardCollisionOverride = 8f;

        public LootDefinition Definition => definition;

        public string Id => definition != null ? definition.Id : string.Empty;
        public string DisplayName => definition != null ? definition.DisplayName : gameObject.name;

        public int Points => overridePoints ? pointsOverride : definition != null ? definition.Points : 0;
        public float Weight => overrideWeight ? weightOverride : definition != null ? definition.Weight : 1f;

        public float NoiseOnDrop => overrideNoise ? noiseOnDropOverride : definition != null ? definition.NoiseOnDrop : 5f;
        public float NoiseOnHardCollision => overrideNoise ? noiseOnHardCollisionOverride : definition != null ? definition.NoiseOnHardCollision : 8f;

        public bool HasDefinition => definition != null;
    }
}