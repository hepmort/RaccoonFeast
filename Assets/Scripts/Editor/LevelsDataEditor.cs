#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RaccoonFeast.EditorTools
{
    public static class LevelsDataUpdateTool
    {
        private const string DefaultLevelsDataFolder = "Assets/Data";
        private const string DefaultLevelsDataPath = "Assets/Data/LevelsData.asset";

        [MenuItem("Raccoon Feast/Update Levels Data")]
        public static void UpdateLevelsDataFromMenu()
        {
            List<LevelsData> allLevelsData = FindAllLevelsDataAssets();

            if (allLevelsData.Count == 0)
            {
                LevelsData created = CreateDefaultLevelsData();
                allLevelsData.Add(created);
            }

            for (int i = 0; i < allLevelsData.Count; i++)
            {
                UpdateLevelsData(allLevelsData[i], false);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[LevelsDataUpdateTool] Updated LevelsData assets: {allLevelsData.Count}");
        }

        public static void UpdateLevelsData(LevelsData levelsData, bool logResult)
        {
            if (levelsData == null)
            {
                Debug.LogError("[LevelsDataUpdateTool] LevelsData is null.");
                return;
            }

            List<LevelDefinition> levels = FindAllLevelDefinitions();

            levelsData.EditorSetLevels(levels);

            EditorUtility.SetDirty(levelsData);

            if (logResult)
            {
                Debug.Log(
                    $"[LevelsDataUpdateTool] Updated LevelsData: {levelsData.name}. " +
                    $"Levels found: {levels.Count}",
                    levelsData
                );
            }
        }

        private static List<LevelsData> FindAllLevelsDataAssets()
        {
            List<LevelsData> result = new List<LevelsData>();

            string[] guids = AssetDatabase.FindAssets("t:LevelsData");

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                LevelsData levelsData = AssetDatabase.LoadAssetAtPath<LevelsData>(path);

                if (levelsData != null)
                    result.Add(levelsData);
            }

            result.Sort((a, b) =>
                string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase)
            );

            return result;
        }

        private static LevelsData CreateDefaultLevelsData()
        {
            if (!AssetDatabase.IsValidFolder(DefaultLevelsDataFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Data");
            }

            LevelsData created = ScriptableObject.CreateInstance<LevelsData>();

            AssetDatabase.CreateAsset(created, DefaultLevelsDataPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[LevelsDataUpdateTool] Created LevelsData at: {DefaultLevelsDataPath}", created);

            return created;
        }

        private static List<LevelDefinition> FindAllLevelDefinitions()
        {
            List<LevelDefinition> result = new List<LevelDefinition>();

            string[] guids = AssetDatabase.FindAssets("t:LevelDefinition");

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                LevelDefinition level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);

                if (level != null)
                    result.Add(level);
            }

            result.Sort((a, b) =>
                string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase)
            );

            return result;
        }
    }

    [CustomEditor(typeof(LevelsData))]
    public class LevelsDataEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space(12f);

            if (GUILayout.Button("Update Levels Data", GUILayout.Height(32f)))
            {
                LevelsData levelsData = target as LevelsData;

                LevelsDataUpdateTool.UpdateLevelsData(levelsData, true);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
        }
    }
}
#endif