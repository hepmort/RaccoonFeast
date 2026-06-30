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

        public Vector2 LastNoisePosition { get; private set; }
        public bool HasLastNoisePosition { get; private set; }

        public event Action<float, float> NoiseChanged;

        // Viejo evento, lo dejamos para compatibilidad.
        public event Action NoiseFull;

        // Nuevo evento con posición.
        public event Action<Vector2> NoiseFullAtPosition;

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

        // Compatibilidad: si algún script viejo llama AddNoise sin posición,
        // usamos Vector2.zero como fallback.
        public void AddNoise(float amount)
        {
            AddNoise(amount, Vector2.zero, null, false);
        }

        // Compatibilidad con tu PlayerInteractor anterior.
        public void AddNoise(float amount, PlayerStats sourcePlayer)
        {
            AddNoise(amount, Vector2.zero, sourcePlayer, false);
        }

        // Nueva versión correcta: ruido con posición.
        public void AddNoise(float amount, Vector2 noisePosition, PlayerStats sourcePlayer = null)
        {
            AddNoise(amount, noisePosition, sourcePlayer, true);
        }

        private void AddNoise(float amount, Vector2 noisePosition, PlayerStats sourcePlayer, bool hasPosition)
        {
            if (amount <= 0f)
                return;

            if (activeOnlyDuringRound && RoundManager.Instance != null && !RoundManager.Instance.IsPlaying)
                return;

            currentNoise += amount;

            if (currentNoise > maxNoise)
                currentNoise = maxNoise;

            if (hasPosition)
            {
                LastNoisePosition = noisePosition;
                HasLastNoisePosition = true;
            }

            if (sourcePlayer != null)
                sourcePlayer.RegisterNoise(Mathf.RoundToInt(amount));

            if (debugLogs)
            {
                string sourceName = sourcePlayer != null ? sourcePlayer.PlayerDisplayName : "World";

                if (hasPosition)
                {
                    Debug.Log(
                        $"[Noise] +{amount:0} by {sourceName} at {noisePosition} | {currentNoise:0}/{maxNoise:0}",
                        this
                    );
                }
                else
                {
                    Debug.Log(
                        $"[Noise] +{amount:0} by {sourceName} | {currentNoise:0}/{maxNoise:0}",
                        this
                    );
                }
            }

            NotifyNoiseChanged();

            if (currentNoise >= maxNoise && !hasTriggeredFullNoise)
            {
                hasTriggeredFullNoise = true;

                Vector2 fullNoisePosition = hasPosition ? noisePosition : LastNoisePosition;

                if (debugLogs)
                    Debug.Log($"[Noise] Noise is full! Target position: {fullNoisePosition}", this);

                OnNoiseFull?.Invoke();

                // Evento viejo.
                NoiseFull?.Invoke();

                // Evento nuevo.
                if (hasPosition || HasLastNoisePosition)
                    NoiseFullAtPosition?.Invoke(fullNoisePosition);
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

            HasLastNoisePosition = false;
            LastNoisePosition = Vector2.zero;

            NotifyNoiseChanged();
        }

        private void NotifyNoiseChanged()
        {
            NoiseChanged?.Invoke(currentNoise, maxNoise);
        }
    }
}