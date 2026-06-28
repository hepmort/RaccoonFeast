using System.Collections;
using UnityEngine;

namespace RaccoonFeast
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class ThreatController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Rigidbody2D rb;
        [SerializeField] private Animator anim;
        [SerializeField] private ThreatVisionCone visionCone;

        [Header("Movement")]
        [SerializeField] private float chaseSpeed = 4.8f;
        [SerializeField] private float returnSpeed = 3.5f;
        [SerializeField] private float stopDistance = 0.15f;

        [Header("Chase")]
        [SerializeField] private float chaseDuration = 8f;
        [SerializeField] private float targetRefreshRate = 0.25f;

        [Header("Catch")]
        [SerializeField] private float stunDuration = 1.5f;
        [SerializeField] private float catchCooldown = 1f;

        [Header("Animator Parameters")]
        [SerializeField] private string isAwakeParameter = "isAwake";
        [SerializeField] private string isMovingParameter = "isMoving";

        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;

        private ThreatState state = ThreatState.Sleeping;
        private Vector2 startPosition;
        private PlayerController currentTarget;

        private float chaseTimer;
        private float targetRefreshTimer;
        private float lastCatchTime = -999f;

        private int isAwakeHash;
        private int isMovingHash;

        private bool hasIsAwake;
        private bool hasIsMoving;

        public ThreatState State => state;
        public bool IsActive => state == ThreatState.Chasing || state == ThreatState.Returning;

        private void Reset()
        {
            rb = GetComponent<Rigidbody2D>();
            anim = GetComponentInChildren<Animator>();
            visionCone = GetComponentInChildren<ThreatVisionCone>();
        }

        private void Awake()
        {
            if (rb == null)
                rb = GetComponent<Rigidbody2D>();

            if (anim == null)
                anim = GetComponentInChildren<Animator>();

            if (visionCone == null)
                visionCone = GetComponentInChildren<ThreatVisionCone>();

            startPosition = rb.position;

            ConfigureRigidbody();
            CacheAnimatorParameters();

            if (visionCone != null)
                visionCone.SetVisionActive(false);

            SetState(ThreatState.Sleeping, true);
        }

        private void OnEnable()
        {
            TrySubscribeToNoise();
        }

        private void Start()
        {
            TrySubscribeToNoise();
        }

        private void OnDisable()
        {
            if (NoiseManager.Instance != null)
                NoiseManager.Instance.NoiseFull -= WakeUp;
        }

        private void FixedUpdate()
        {
            switch (state)
            {
                case ThreatState.Sleeping:
                    StopMovement();
                    break;

                case ThreatState.Chasing:
                    UpdateChase();
                    break;

                case ThreatState.Returning:
                    UpdateReturn();
                    break;
            }
        }

        private void ConfigureRigidbody()
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        private void TrySubscribeToNoise()
        {
            if (NoiseManager.Instance == null)
                return;

            NoiseManager.Instance.NoiseFull -= WakeUp;
            NoiseManager.Instance.NoiseFull += WakeUp;
        }

        private void CacheAnimatorParameters()
        {
            isAwakeHash = Animator.StringToHash(isAwakeParameter);
            isMovingHash = Animator.StringToHash(isMovingParameter);

            if (anim == null)
                return;

            AnimatorControllerParameter[] parameters = anim.parameters;

            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].nameHash == isAwakeHash &&
                    parameters[i].type == AnimatorControllerParameterType.Bool)
                {
                    hasIsAwake = true;
                }

                if (parameters[i].nameHash == isMovingHash &&
                    parameters[i].type == AnimatorControllerParameterType.Bool)
                {
                    hasIsMoving = true;
                }
            }
        }

        public void WakeUp()
        {
            if (state == ThreatState.Chasing)
                return;

            chaseTimer = chaseDuration;
            targetRefreshTimer = 0f;
            currentTarget = null;

            SetState(ThreatState.Chasing);

            if (debugLogs)
                Debug.Log("[Threat] Wake up! Vision cone active.", this);
        }

        private void UpdateChase()
        {
            chaseTimer -= Time.fixedDeltaTime;
            targetRefreshTimer -= Time.fixedDeltaTime;

            if (targetRefreshTimer <= 0f)
            {
                targetRefreshTimer = targetRefreshRate;
                currentTarget = FindVisiblePlayer();
            }

            if (chaseTimer <= 0f)
            {
                currentTarget = null;
                SetState(ThreatState.Returning);
                return;
            }

            if (currentTarget == null)
            {
                StopMovement();
                return;
            }

            PlayerHideController hideController = currentTarget.GetComponent<PlayerHideController>();

            if (hideController != null && hideController.IsHidden)
            {
                currentTarget = null;
                StopMovement();
                return;
            }

            MoveTowards(currentTarget.transform.position, chaseSpeed);
        }

        private void UpdateReturn()
        {
            float distance = Vector2.Distance(rb.position, startPosition);

            if (distance <= stopDistance)
            {
                rb.position = startPosition;
                SetState(ThreatState.Sleeping);
                return;
            }

            MoveTowards(startPosition, returnSpeed);
        }

        private PlayerController FindVisiblePlayer()
        {
            if (visionCone != null)
                return visionCone.FindClosestVisiblePlayer();

            return null;
        }

        private void MoveTowards(Vector2 targetPosition, float speed)
        {
            Vector2 currentPosition = rb.position;
            Vector2 direction = targetPosition - currentPosition;

            if (direction.sqrMagnitude <= stopDistance * stopDistance)
            {
                StopMovement();
                return;
            }

            direction.Normalize();

            Vector2 nextPosition = currentPosition + direction * speed * Time.fixedDeltaTime;
            rb.MovePosition(nextPosition);

            SetMovingAnimation(true);
        }

        private void StopMovement()
        {
            SetMovingAnimation(false);

#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector2.zero;
#else
            rb.velocity = Vector2.zero;
#endif
            rb.angularVelocity = 0f;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryCatchPlayer(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryCatchPlayer(other);
        }

        private void TryCatchPlayer(Collider2D other)
        {
            if (state != ThreatState.Chasing)
                return;

            if (Time.time < lastCatchTime + catchCooldown)
                return;

            PlayerController playerController = other.GetComponentInParent<PlayerController>();

            if (playerController == null)
                return;

            PlayerHideController hideController = playerController.GetComponent<PlayerHideController>();

            if (hideController != null && hideController.IsHidden)
                return;

            PlayerInteractor interactor = playerController.GetComponent<PlayerInteractor>();

            if (interactor != null && interactor.IsCarrying)
                interactor.DropCarriedObject();

            StartCoroutine(StunPlayerRoutine(playerController));

            lastCatchTime = Time.time;

            if (debugLogs)
                Debug.Log($"[Threat] Caught {playerController.name}", playerController);
        }

        private IEnumerator StunPlayerRoutine(PlayerController player)
        {
            if (player == null)
                yield break;

            player.SetCanMove(false);

            yield return new WaitForSeconds(stunDuration);

            if (player == null)
                yield break;

            bool roundAllowsMovement = RoundManager.Instance == null || RoundManager.Instance.IsPlaying;

            if (roundAllowsMovement)
                player.SetCanMove(true);
        }

        private void SetState(ThreatState newState, bool force = false)
        {
            if (!force && state == newState)
                return;

            state = newState;

            bool awake = state != ThreatState.Sleeping;

            if (anim != null && hasIsAwake)
                anim.SetBool(isAwakeHash, awake);

            if (state == ThreatState.Chasing)
            {
                if (visionCone != null)
                    visionCone.SetVisionActive(true);
            }
            else
            {
                if (visionCone != null)
                    visionCone.SetVisionActive(false);
            }

            if (state == ThreatState.Sleeping)
                SetMovingAnimation(false);

            if (debugLogs)
                Debug.Log($"[Threat] State: {state}", this);
        }

        private void SetMovingAnimation(bool moving)
        {
            if (anim != null && hasIsMoving)
                anim.SetBool(isMovingHash, moving);
        }

        [ContextMenu("Wake Up Test")]
        private void WakeUpTest()
        {
            WakeUp();
        }
    }
}