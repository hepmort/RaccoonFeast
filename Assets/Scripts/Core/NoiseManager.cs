using System;
using UnityEngine;
using UnityEngine.Events;

namespace RaccoonFeast
{
    public class NoiseManager : MonoBehaviour
    {
        public static NoiseManager Instance { get; private set; }

        [Header("Noise")]
        [SerializeField] private float maxNoise = 100f;
        [SerializeField] private float currentNoise = 0f;
        [SerializeField] private float noiseDecayPerSecond = 8f;

        [Header("Behaviour")]
        [SerializeField] private bool decayNoiseOverTime = true;
        [SerializeField] private bool activeOnlyDuringRound = true;
        [SerializeField] private bool resetNoiseOnRoundStart = true;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;

        [Header("Events")]
        public UnityEvent OnNoiseFull;

        public float CurrentNoise => currentNoise;
        public float MaxNoise => maxNoise;
        public float Noise01 => maxNoise <= 0f ? 0f : Mathf.Clamp01(currentNoise / maxNoise);

        public event Action<float, float> NoiseChanged;
        public event Action NoiseFull;

        private bool hasTriggeredFullNoise;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnEnable()
        {
            TrySubscribeToRound();
        }

        private void Start()
        {
            TrySubscribeToRound();
            NotifyNoiseChanged();
        }

        private void OnDisable()
        {
            if (RoundManager.Instance != null)
            {
                RoundManager.Instance.RoundStarted -= HandleRoundStarted;
                RoundManager.Instance.RoundEnded -= HandleRoundEnded;
            }
        }

        private void Update()
        {
            if (!decayNoiseOverTime)
                return;

            if (activeOnlyDuringRound && RoundManager.Instance != null && !RoundManager.Instance.IsPlaying)
                return;

            if (currentNoise <= 0f)
                return;

            currentNoise -= noiseDecayPerSecond * Time.deltaTime;

            if (currentNoise < 0f)
                currentNoise = 0f;

            if (currentNoise < maxNoise)
                hasTriggeredFullNoise = false;

            NotifyNoiseChanged();
        }

        private void TrySubscribeToRound()
        {
            if (RoundManager.Instance == null)
                return;

            RoundManager.Instance.RoundStarted -= HandleRoundStarted;
            RoundManager.Instance.RoundEnded -= HandleRoundEnded;

            RoundManager.Instance.RoundStarted += HandleRoundStarted;
            RoundManager.Instance.RoundEnded += HandleRoundEnded;
        }

        private void HandleRoundStarted()
        {
            if (resetNoiseOnRoundStart)
                ResetNoise();
        }

        private void HandleRoundEnded()
        {
            if (activeOnlyDuringRound)
                ResetNoise();
        }

        public void AddNoise(float amount, PlayerStats sourcePlayer = null)
        {
            if (amount <= 0f)
                return;

            if (activeOnlyDuringRound && RoundManager.Instance != null && !RoundManager.Instance.IsPlaying)
                return;

            currentNoise += amount;

            if (currentNoise > maxNoise)
                currentNoise = maxNoise;

            if (sourcePlayer != null)
                sourcePlayer.RegisterNoise(Mathf.RoundToInt(amount));

            if (debugLogs)
            {
                string sourceName = sourcePlayer != null ? sourcePlayer.PlayerDisplayName : "World";
                Debug.Log($"[Noise] +{amount:0} by {sourceName} | {currentNoise:0}/{maxNoise:0}", this);
            }

            NotifyNoiseChanged();

            if (currentNoise >= maxNoise && !hasTriggeredFullNoise)
            {
                hasTriggeredFullNoise = true;

                if (debugLogs)
                    Debug.Log("[Noise] Noise is full!", this);

                OnNoiseFull?.Invoke();
                NoiseFull?.Invoke();
            }
        }

        public void SetNoise(float value)
        {
            currentNoise = Mathf.Clamp(value, 0f, maxNoise);

            if (currentNoise < maxNoise)
                hasTriggeredFullNoise = false;

            NotifyNoiseChanged();
        }

        public void ResetNoise()
        {
            currentNoise = 0f;
            hasTriggeredFullNoise = false;
            NotifyNoiseChanged();
        }

        private void NotifyNoiseChanged()
        {
            NoiseChanged?.Invoke(currentNoise, maxNoise);
        }
    }
}