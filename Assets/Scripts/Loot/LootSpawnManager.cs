using System.Collections.Generic;
using UnityEngine;

namespace RaccoonFeast
{
    public class LootSpawnManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RecipeManager recipeManager;
        [SerializeField] private RoundManager roundManager;

        [Header("Loot Prefabs")]
        [SerializeField] private List<LootPrefabEntry> lootPrefabs = new List<LootPrefabEntry>();

        [Header("Extra Loot")]
        [SerializeField] private List<LootDefinition> extraLootPool = new List<LootDefinition>();
        [SerializeField] private int extraLootCount = 5;

        [Header("Spawn Points")]
        [SerializeField] private List<LootSpawnPoint> spawnPoints = new List<LootSpawnPoint>();
        [SerializeField] private Transform spawnedLootParent;

        [Header("Behaviour")]
        [SerializeField] private bool spawnOnRoundStarted = true;
        [SerializeField] private bool clearSpawnedLootOnRoundStart = true;
        [SerializeField] private bool shuffleSpawnPoints = true;
        [SerializeField] private bool allowDuplicateExtras = true;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;

        private readonly List<GameObject> spawnedLoot = new List<GameObject>();

        private void Awake()
        {
            if (recipeManager == null)
                recipeManager = RecipeManager.Instance;

            if (roundManager == null)
                roundManager = RoundManager.Instance;
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            if (recipeManager == null)
                recipeManager = RecipeManager.Instance;

            if (roundManager == null)
                roundManager = RoundManager.Instance;

            TrySubscribe();
        }

        private void OnDisable()
        {
            if (roundManager != null)
                roundManager.RoundStarted -= HandleRoundStarted;
        }

        private void TrySubscribe()
        {
            if (roundManager == null)
                roundManager = RoundManager.Instance;

            if (roundManager == null)
                return;

            roundManager.RoundStarted -= HandleRoundStarted;
            roundManager.RoundStarted += HandleRoundStarted;
        }

        private void HandleRoundStarted()
        {
            if (!spawnOnRoundStarted)
                return;

            SpawnForCurrentRecipe();
        }

        [ContextMenu("Spawn For Current Recipe")]
        public void SpawnForCurrentRecipe()
        {
            if (clearSpawnedLootOnRoundStart)
                ClearSpawnedLoot();

            if (recipeManager == null)
                recipeManager = RecipeManager.Instance;

            RecipeDefinition recipe = recipeManager != null ? recipeManager.ActiveRecipe : null;

            if (recipe == null)
            {
                Debug.LogWarning("[LootSpawnManager] No active recipe found.", this);
                return;
            }

            List<LootSpawnPoint> availableRequiredPoints = GetAvailableSpawnPoints(required: true);
            List<LootSpawnPoint> availableExtraPoints = GetAvailableSpawnPoints(required: false);

            if (shuffleSpawnPoints)
            {
                Shuffle(availableRequiredPoints);
                Shuffle(availableExtraPoints);
            }

            int requiredSpawnIndex = 0;
            int extraSpawnIndex = 0;

            IReadOnlyList<RecipeIngredientRequirement> requirements = recipe.RequiredIngredients;

            for (int i = 0; i < requirements.Count; i++)
            {
                RecipeIngredientRequirement requirement = requirements[i];

                if (requirement == null || requirement.Loot == null)
                    continue;

                for (int amount = 0; amount < requirement.RequiredAmount; amount++)
                {
                    if (requiredSpawnIndex >= availableRequiredPoints.Count)
                    {
                        Debug.LogWarning("[LootSpawnManager] Not enough required spawn points.", this);
                        break;
                    }

                    LootSpawnPoint point = availableRequiredPoints[requiredSpawnIndex];
                    requiredSpawnIndex++;

                    SpawnLoot(requirement.Loot, point.transform.position, point.transform.rotation);
                }
            }

            List<LootDefinition> extrasToSpawn = BuildExtraLootList();

            for (int i = 0; i < extrasToSpawn.Count; i++)
            {
                if (extraSpawnIndex >= availableExtraPoints.Count)
                {
                    Debug.LogWarning("[LootSpawnManager] Not enough extra spawn points.", this);
                    break;
                }

                LootSpawnPoint point = availableExtraPoints[extraSpawnIndex];
                extraSpawnIndex++;

                SpawnLoot(extrasToSpawn[i], point.transform.position, point.transform.rotation);
            }

            if (debugLogs)
                Debug.Log($"[LootSpawnManager] Spawned loot count: {spawnedLoot.Count}", this);
        }

        private List<LootDefinition> BuildExtraLootList()
        {
            List<LootDefinition> result = new List<LootDefinition>();

            if (extraLootPool == null || extraLootPool.Count == 0)
                return result;

            List<LootDefinition> pool = new List<LootDefinition>();

            for (int i = 0; i < extraLootPool.Count; i++)
            {
                if (extraLootPool[i] != null)
                    pool.Add(extraLootPool[i]);
            }

            if (pool.Count == 0)
                return result;

            if (!allowDuplicateExtras)
                Shuffle(pool);

            for (int i = 0; i < extraLootCount; i++)
            {
                if (allowDuplicateExtras)
                {
                    int randomIndex = Random.Range(0, pool.Count);
                    result.Add(pool[randomIndex]);
                }
                else
                {
                    if (i >= pool.Count)
                        break;

                    result.Add(pool[i]);
                }
            }

            return result;
        }

        private void SpawnLoot(LootDefinition definition, Vector3 position, Quaternion rotation)
        {
            if (definition == null)
                return;

            GameObject prefab = GetPrefabForDefinition(definition);

            if (prefab == null)
            {
                Debug.LogWarning($"[LootSpawnManager] No prefab found for loot: {definition.DisplayName}", this);
                return;
            }

            GameObject instance = Instantiate(prefab, position, rotation, spawnedLootParent);
            spawnedLoot.Add(instance);

            if (debugLogs)
                Debug.Log($"[LootSpawnManager] Spawned {definition.DisplayName} at {position}", instance);
        }

        private GameObject GetPrefabForDefinition(LootDefinition definition)
        {
            if (definition == null)
                return null;

            string id = definition.Id;

            for (int i = 0; i < lootPrefabs.Count; i++)
            {
                LootPrefabEntry entry = lootPrefabs[i];

                if (entry == null || entry.Definition == null || entry.Prefab == null)
                    continue;

                if (entry.Definition.Id == id)
                    return entry.Prefab;
            }

            return null;
        }

        private List<LootSpawnPoint> GetAvailableSpawnPoints(bool required)
        {
            List<LootSpawnPoint> result = new List<LootSpawnPoint>();

            for (int i = 0; i < spawnPoints.Count; i++)
            {
                LootSpawnPoint point = spawnPoints[i];

                if (point == null)
                    continue;

                if (required && !point.AllowRequiredLoot)
                    continue;

                if (!required && !point.AllowExtraLoot)
                    continue;

                result.Add(point);
            }

            return result;
        }

        [ContextMenu("Clear Spawned Loot")]
        public void ClearSpawnedLoot()
        {
            for (int i = spawnedLoot.Count - 1; i >= 0; i--)
            {
                if (spawnedLoot[i] != null)
                    Destroy(spawnedLoot[i]);
            }

            spawnedLoot.Clear();
        }

        private void Shuffle<T>(List<T> list)
        {
            if (list == null)
                return;

            for (int i = 0; i < list.Count; i++)
            {
                int randomIndex = Random.Range(i, list.Count);
                (list[i], list[randomIndex]) = (list[randomIndex], list[i]);
            }
        }
    }
}