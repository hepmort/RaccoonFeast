using System;
using System.Collections.Generic;
using UnityEngine;

namespace RaccoonFeast
{
    public class RoundAwardsManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RoundManager roundManager;

        [Header("Settings")]
        [SerializeField] private bool calculateOnRoundEnded = true;
        [SerializeField] private bool includeZeroValueAwards = false;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;

        private readonly List<PlayerAwardResult> currentAwards = new List<PlayerAwardResult>();

        public IReadOnlyList<PlayerAwardResult> CurrentAwards => currentAwards;

        public event Action<IReadOnlyList<PlayerAwardResult>> AwardsCalculated;

        private void Awake()
        {
            if (roundManager == null)
                roundManager = RoundManager.Instance;
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            if (roundManager == null)
                roundManager = RoundManager.Instance;

            TrySubscribe();
        }

        private void OnDisable()
        {
            if (roundManager != null)
                roundManager.RoundEnded -= HandleRoundEnded;
        }

        private void TrySubscribe()
        {
            if (roundManager == null)
                roundManager = RoundManager.Instance;

            if (roundManager == null)
                return;

            roundManager.RoundEnded -= HandleRoundEnded;
            roundManager.RoundEnded += HandleRoundEnded;
        }

        private void HandleRoundEnded()
        {
            if (!calculateOnRoundEnded)
                return;

            CalculateAwards();
        }

        public void CalculateAwards()
        {
            currentAwards.Clear();

            PlayerStats[] players = FindObjectsOfType<PlayerStats>();

            if (players == null || players.Length == 0)
            {
                AwardsCalculated?.Invoke(currentAwards);
                return;
            }

            AddAward(
                "El Más Ladrón",
                "entregó más objetos",
                players,
                p => p.ItemsDelivered
            );

            AddAward(
                "Chef de la Noche",
                "aportó más ingredientes de receta",
                players,
                p => p.RequiredIngredientsDelivered
            );

            AddAward(
                "Recolector de Extras",
                "robó más cosas que nadie pidió",
                players,
                p => p.ExtraLootDelivered
            );

            AddAward(
                "Manos de Mantequilla",
                "soltó más objetos",
                players,
                p => p.ItemsDropped
            );

            AddAward(
                "El Más Payaso",
                "hizo más torpezas",
                players,
                p => p.ClumsyScore
            );

            AddAward(
                "El Más Ruidoso",
                "generó más ruido",
                players,
                p => p.NoiseGenerated
            );

            if (debugLogs)
            {
                for (int i = 0; i < currentAwards.Count; i++)
                {
                    PlayerAwardResult award = currentAwards[i];
                    string winnerName = award.Winner != null ? award.Winner.PlayerDisplayName : "Nobody";
                    Debug.Log($"[Awards] {award.AwardName}: {winnerName} ({award.Value})", this);
                }
            }

            AwardsCalculated?.Invoke(currentAwards);
        }

        private void AddAward(string awardName, string description, PlayerStats[] players, Func<PlayerStats, int> valueGetter)
        {
            PlayerStats winner = null;
            int bestValue = int.MinValue;

            for (int i = 0; i < players.Length; i++)
            {
                PlayerStats player = players[i];

                if (player == null)
                    continue;

                int value = valueGetter(player);

                if (winner == null || value > bestValue)
                {
                    winner = player;
                    bestValue = value;
                }
            }

            if (winner == null)
                return;

            if (!includeZeroValueAwards && bestValue <= 0)
                return;

            currentAwards.Add(new PlayerAwardResult(awardName, description, winner, bestValue));
        }
    }
}