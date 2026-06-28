using TMPro;
using UnityEngine;

namespace RaccoonFeast
{
    public class RoundResultUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RoundManager roundManager;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text resultText;
        [SerializeField] private TMP_Text scoreText;

        [Header("Text")]
        [SerializeField] private string winText = "Recipe Complete!";
        [SerializeField] private string loseText = "Time's Up!";
        [SerializeField] private string scorePrefix = "Final Score: ";

        private bool subscribed;

        private void Awake()
        {
            if (roundManager == null)
                roundManager = RoundManager.Instance;

            if (scoreManager == null)
                scoreManager = ScoreManager.Instance;

            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            if (roundManager == null)
                roundManager = RoundManager.Instance;

            if (scoreManager == null)
                scoreManager = ScoreManager.Instance;

            TrySubscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void TrySubscribe()
        {
            if (subscribed)
                return;

            if (roundManager == null)
                roundManager = RoundManager.Instance;

            if (roundManager == null)
                return;

            roundManager.RoundWon += HandleRoundWon;
            roundManager.RoundLost += HandleRoundLost;
            roundManager.RoundStarted += HandleRoundStarted;

            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed)
                return;

            if (roundManager != null)
            {
                roundManager.RoundWon -= HandleRoundWon;
                roundManager.RoundLost -= HandleRoundLost;
                roundManager.RoundStarted -= HandleRoundStarted;
            }

            subscribed = false;
        }

        private void HandleRoundStarted()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void HandleRoundWon()
        {
            ShowResult(true);
        }

        private void HandleRoundLost()
        {
            ShowResult(false);
        }

        private void ShowResult(bool won)
        {
            if (root != null)
                root.SetActive(true);

            if (resultText != null)
                resultText.text = won ? winText : loseText;

            if (scoreText != null)
            {
                int score = scoreManager != null ? scoreManager.CurrentScore : 0;
                scoreText.text = $"{scorePrefix}{score}";
            }
        }
    }
}