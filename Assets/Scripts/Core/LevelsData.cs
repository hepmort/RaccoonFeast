using System.Collections.Generic;
using UnityEngine;

namespace RaccoonFeast
{
    [CreateAssetMenu(menuName = "Raccoon Feast/Levels Data")]
    public class LevelsData : ScriptableObject
    {
        [Header("Levels")]
        [SerializeField] private List<LevelDefinition> levels = new List<LevelDefinition>();

        public IReadOnlyList<LevelDefinition> Levels => levels;

#if UNITY_EDITOR
        public void EditorSetLevels(List<LevelDefinition> newLevels)
        {
            levels = newLevels != null
                ? new List<LevelDefinition>(newLevels)
                : new List<LevelDefinition>();
        }
#endif
    }
}