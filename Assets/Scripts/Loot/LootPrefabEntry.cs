using System;
using UnityEngine;

namespace RaccoonFeast
{
    [Serializable]
    public class LootPrefabEntry
    {
        [SerializeField] private LootDefinition definition;
        [SerializeField] private GameObject prefab;

        public LootDefinition Definition => definition;
        public GameObject Prefab => prefab;
    }
}