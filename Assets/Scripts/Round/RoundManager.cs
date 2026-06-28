using System;
using UnityEngine;
using UnityEngine.Events;

namespace RaccoonFeast
{
    public class RoundManager : MonoBehaviour
    {
        public static RoundManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private RecipeManager recipeManager;
        [SerializeField] private ScoreManager scoreManager;

        [Header("Round")]
        [SerializeField] private bool startRoundOnStart = true;
        [SerializeField] private float roundDuration = 180f;

        [Header("Recipe")]
        [SerializeField] private RecipeDefinition recipeToStart;
        [SerializeField] private bool startRecipeOnRoundStart = true;

        [Header("Score")]
        [SerializeField] private bool resetScoreOnRoundStart = true;
        [SerializeField] private bool addTimeBonusOnWin = true;
        [SerializeField] private int pointsPerSecondRemaining = 5;

        [Header("Players")]
        [SerializeField] private bool stopPlayersOnRoundEnd = true;
        [SerializeField] private bool allowPlayersOnRoundStart = true;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;

        [Header("Events")]
        public UnityEvent OnRoundStarted;
        public UnityEvent OnRoundWon;
        public UnityEvent OnRoundLost;
        public UnityEvent OnRoundEnded;

        private float timeRemaining;
        private RoundState state = RoundState.NotStarted;

        public float TimeRemaining => timeRemaining;
        public float RoundDuration => roundDuration;
        public RoundState State => state;
        public bool IsPlaying => state == RoundState.Playing;

        public event Action<RoundState> RoundStateChanged;
        public event Action<float, float> RoundTimerChanged;
        public event Action RoundStarted;
        public event Action RoundWon;
        public event Action RoundLost;
        public event Action RoundEnded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (recipeManager == null)
                recipeManager = RecipeManager.Instance;

            if (scoreManager == null)
                scoreManager = ScoreManager.Instance;
        }

        private void OnEnable()
        {
            SubscribeToRecipeManager();
        }

        private void Start()
        {
            if (recipeManager == null)
                recipeManager = RecipeManager.Instance;

            if (scoreManager == null)
                scoreManager = ScoreManager.Instance;

            SubscribeToRecipeManager();

            if (startRoundOnStart)
                StartRound();
        }

        private void OnDisable()
        {
            UnsubscribeFromRecipeManager();
        }

        private void Update()
        {
            if (state != RoundState.Playing)
                return;

            timeRemaining -= Time.deltaTime;

            if (timeRemaining < 0f)
                timeRemaining = 0f;

            RoundTimerChanged?.Invoke(timeRemaining, roundDuration);

            if (timeRemaining <= 0f)
                LoseRound();
        }

        private void SubscribeToRecipeManager()
        {
            if (recipeManager == null)
                return;

            recipeManager.RecipeCompletedEvent -= HandleRecipeCompleted;
            recipeManager.RecipeCompletedEvent += HandleRecipeCompleted;
        }

        private void UnsubscribeFromRecipeManager()
        {
            if (recipeManager == null)
                return;

            recipeManager.RecipeCompletedEvent -= HandleRecipeCompleted;
        }

        public void SetRecipeToStart(RecipeDefinition recipe)
        {
            recipeToStart = recipe;
        }

        public void StartRound()
        {
            timeRemaining = Mathf.Max(1f, roundDuration);

            if (scoreManager == null)
                scoreManager = ScoreManager.Instance;

            if (recipeManager == null)
                recipeManager = RecipeManager.Instance;

            if (resetScoreOnRoundStart && scoreManager != null)
                scoreManager.ResetScore();

            if (startRecipeOnRoundStart && recipeManager != null)
            {
                if (recipeToStart != null)
                {
                    recipeManager.StartRecipe(recipeToStart);
                }
                else if (recipeManager.ActiveRecipe != null)
                {
                    recipeManager.StartRecipe(recipeManager.ActiveRecipe);
                }
                else
                {
                    Debug.LogWarning("[RoundManager] No recipe assigned and RecipeManager has no active recipe.", this);
                }
            }

            if (allowPlayersOnRoundStart)
                SetPlayersCanMove(true);

            SetState(RoundState.Playing);

            if (debugLogs)
                Debug.Log("[RoundManager] Round started.", this);

            OnRoundStarted?.Invoke();
            RoundStarted?.Invoke();
            RoundTimerChanged?.Invoke(timeRemaining, roundDuration);
        }

        public void WinRound()
        {
            if (state != RoundState.Playing)
                return;

            if (addTimeBonusOnWin && scoreManager != null)
            {
                int secondsRemaining = Mathf.FloorToInt(timeRemaining);
                int bonus = Mathf.Max(0, secondsRemaining * pointsPerSecondRemaining);

                if (bonus > 0)
                    scoreManager.AddScore(bonus);

                if (debugLogs)
                    Debug.Log($"[RoundManager] Time bonus: +{bonus}", this);
            }

            EndRound(RoundState.Won);
        }

        public void LoseRound()
        {
            if (state != RoundState.Playing)
                return;

            EndRound(RoundState.Lost);
        }

        private void EndRound(RoundState finalState)
        {
            if (finalState != RoundState.Won && finalState != RoundState.Lost)
                return;

            SetState(finalState);

            if (stopPlayersOnRoundEnd)
                SetPlayersCanMove(false);

            if (finalState == RoundState.Won)
            {
                if (debugLogs)
                    Debug.Log("[RoundManager] Round won.", this);

                OnRoundWon?.Invoke();
                RoundWon?.Invoke();
            }
            else
            {
                if (debugLogs)
                    Debug.Log("[RoundManager] Round lost.", this);

                OnRoundLost?.Invoke();
                RoundLost?.Invoke();
            }

            OnRoundEnded?.Invoke();
            RoundEnded?.Invoke();
        }

        private void HandleRecipeCompleted(RecipeDefinition recipe)
        {
            WinRound();
        }

        private void SetState(RoundState newState)
        {
            if (state == newState)
                return;

            state = newState;
            RoundStateChanged?.Invoke(state);
        }

        private void SetPlayersCanMove(bool value)
        {
            PlayerController[] players = FindObjectsOfType<PlayerController>();

            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] != null)
                    players[i].SetCanMove(value);
            }
        }
    }
}