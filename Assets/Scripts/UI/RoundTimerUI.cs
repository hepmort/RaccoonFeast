using TMPro;
using UnityEngine;

namespace RaccoonFeast
{
    public class RoundTimerUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RoundManager roundManager;
        [SerializeField] private TMP_Text timerText;

        [Header("Text")]
        [SerializeField] private string prefix = "Time: ";

        private bool subscribed;

        private void Reset()
        {
            timerText = GetComponent<TMP_Text>();
        }

        private void Awake()
        {
            if (roundManager == null)
                roundManager = RoundManager.Instance;
        }

        private void OnEnable()
        {
            TrySubscribe();
            Refresh();
        }

        private void Start()
        {
            if (roundManager == null)
                roundManager = RoundManager.Instance;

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

            if (roundManager == null)
                roundManager = RoundManager.Instance;

            if (roundManager == null)
                return;

            roundManager.RoundTimerChanged += HandleTimerChanged;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed)
                return;

            if (roundManager != null)
                roundManager.RoundTimerChanged -= HandleTimerChanged;

            subscribed = false;
        }

        private void HandleTimerChanged(float timeRemaining, float duration)
        {
            Refresh(timeRemaining);
        }

        private void Refresh()
        {
            if (roundManager != null)
                Refresh(roundManager.TimeRemaining);
            else
                Refresh(0f);
        }

        private void Refresh(float timeRemaining)
        {
            if (timerText == null)
                return;

            int totalSeconds = Mathf.CeilToInt(timeRemaining);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;

            timerText.text = $"{prefix}{minutes:00}:{seconds:00}";
        }
    }
}