using System;
using UnityEngine;

namespace RaccoonFeast
{
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; }

        [Header("Score")]
        [SerializeField] private int currentScore;

        public int CurrentScore => currentScore;

        public event Action<int> OnScoreChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            OnScoreChanged?.Invoke(currentScore);
        }

        public void AddScore(int amount)
        {
            if (amount <= 0)
                return;

            currentScore += amount;
            OnScoreChanged?.Invoke(currentScore);

            Debug.Log($"[Score] +{amount} | Total: {currentScore}");
        }

        public void ResetScore()
        {
            currentScore = 0;
            OnScoreChanged?.Invoke(currentScore);
        }
    }
}