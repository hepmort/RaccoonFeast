using TMPro;
using UnityEngine;

namespace RaccoonFeast
{
    public class ScoreUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private TMP_Text scoreText;

        [Header("Text")]
        [SerializeField] private string prefix = "Score: ";

        private bool subscribed;

        private void Reset()
        {
            scoreText = GetComponent<TMP_Text>();
        }

        private void Awake()
        {
            if (scoreManager == null)
                scoreManager = ScoreManager.Instance;
        }

        private void OnEnable()
        {
            TrySubscribe();
            Refresh();
        }

        private void Start()
        {
            if (scoreManager == null)
                scoreManager = ScoreManager.Instance;

            TrySubscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void TrySubscribe()
        {
            if (subscribed)
                return;

            if (scoreManager == null)
                scoreManager = ScoreManager.Instance;

            if (scoreManager == null)
                return;

            scoreManager.OnScoreChanged += HandleScoreChanged;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed)
                return;

            if (scoreManager != null)
                scoreManager.OnScoreChanged -= HandleScoreChanged;

            subscribed = false;
        }

        private void HandleScoreChanged(int newScore)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (scoreText == null)
                return;

            int score = scoreManager != null ? scoreManager.CurrentScore : 0;
            scoreText.text = $"{prefix}{score}";
        }
    }
}