using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace RaccoonFeast
{
    public class RoundAwardsUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RoundAwardsManager awardsManager;
        [SerializeField] private Transform awardsRoot;
        [SerializeField] private TMP_Text awardTextPrefab;

        [Header("Text")]
        [SerializeField] private string emptyText = "No awards this round.";

        private readonly List<TMP_Text> spawnedRows = new List<TMP_Text>();

        private void Awake()
        {
            if (awardsManager == null)
                awardsManager = FindObjectOfType<RoundAwardsManager>();
        }

        private void OnEnable()
        {
            TrySubscribe();

            if (awardsManager != null && awardsManager.CurrentAwards.Count > 0)
                Rebuild(awardsManager.CurrentAwards);
        }

        private void Start()
        {
            if (awardsManager == null)
                awardsManager = FindObjectOfType<RoundAwardsManager>();

            TrySubscribe();
        }

        private void OnDisable()
        {
            if (awardsManager != null)
                awardsManager.AwardsCalculated -= HandleAwardsCalculated;
        }

        private void TrySubscribe()
        {
            if (awardsManager == null)
                return;

            awardsManager.AwardsCalculated -= HandleAwardsCalculated;
            awardsManager.AwardsCalculated += HandleAwardsCalculated;
        }

        private void HandleAwardsCalculated(IReadOnlyList<PlayerAwardResult> awards)
        {
            Rebuild(awards);
        }

        private void Rebuild(IReadOnlyList<PlayerAwardResult> awards)
        {
            ClearRows();

            if (awardsRoot == null || awardTextPrefab == null)
                return;

            if (awards == null || awards.Count == 0)
            {
                TMP_Text emptyRow = Instantiate(awardTextPrefab, awardsRoot);
                emptyRow.text = emptyText;
                spawnedRows.Add(emptyRow);
                return;
            }

            for (int i = 0; i < awards.Count; i++)
            {
                PlayerAwardResult award = awards[i];

                if (award == null)
                    continue;

                string winnerName = award.Winner != null ? award.Winner.PlayerDisplayName : "Nobody";

                TMP_Text row = Instantiate(awardTextPrefab, awardsRoot);
                row.text = $"{award.AwardName}: {winnerName}";

                spawnedRows.Add(row);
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