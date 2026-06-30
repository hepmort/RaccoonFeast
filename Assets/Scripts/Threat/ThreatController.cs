using SMDev.Unitilities;
using System.Collections;
using System.Collections.Generic;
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
        [SerializeField] private ThreatCollisionMotor collisionMotor;
        [SerializeField] private ThreatPathAgent2D pathAgent;

        [Header("Look")]
        [SerializeField] private Transform lookRoot;
        [SerializeField] private bool rotateLookRootOnZ = true;
        [SerializeField] private float lookRotateSpeed = 720f;

        [Header("Movement")]
        [SerializeField] private float stopDistance = 0.15f;

        [Header("Capture")]
        [SerializeField] private Transform capturedPlayerCarryPoint;

        [Header("Catch")]
        [SerializeField] private float stunDuration = 1.5f;
        [SerializeField] private float catchCooldown = 1f;

        [Header("Animator Parameters")]
        [SerializeField] private string isAwakeParameter = "isAwake";
        [SerializeField] private string isMovingParameter = "isMoving";

        [Header("Behaviours")]
        [SerializeField, ReadOnlyInspector] private int currentBehaviourIndex = -1;
        [SerializeField, ReadOnlyInspector] private string currentBehaviourName = "None";
        [SerializeField, ReadOnlyInspector] private string currentStateName = "Sleeping";

        [SerializeReference, ChooseableSubtype(false, true, true, typeof(RFThreatBehaviour))]
        public List<RFThreatBehaviour> behaviours = new List<RFThreatBehaviour>();

        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;

        private ThreatState state = ThreatState.Sleeping;

        private Vector2 startPosition;
        private Vector2 investigationTarget;
        private Vector2 lastKnownPlayerPosition;

        private bool isAwake;
        private bool hasInvestigationTarget;
        private bool investigationCompleted;
        private bool searchCompleted;

        private PlayerController currentTarget;
        private PlayerController capturedPlayer;

        private PlayerController temporarilyIgnoredPlayer;
        private float temporarilyIgnoredPlayerUntilTime = -999f;

        private float lastCatchTime = -999f;

        private int isAwakeHash;
        private int isMovingHash;

        private bool hasIsAwake;
        private bool hasIsMoving;

        public ThreatState State => state;
        public string CurrentStateName => currentStateName;
        public bool IsAwake => isAwake;
        public float DeltaTime => Time.fixedDeltaTime;

        public Vector2 Position => rb != null ? rb.position : (Vector2)transform.position;
        public Vector2 StartPosition => startPosition;

        public Vector2 InvestigationTarget => investigationTarget;
        public bool HasInvestigationTarget => hasInvestigationTarget;
        public bool InvestigationCompleted => investigationCompleted;
        public bool SearchCompleted => searchCompleted;

        public PlayerController CurrentTarget => currentTarget;
        public PlayerController CapturedPlayer => capturedPlayer;
        public Vector2 LastKnownPlayerPosition => lastKnownPlayerPosition;

        public Transform CapturedPlayerCarryPoint => capturedPlayerCarryPoint;
        public ThreatVisionCone VisionCone => visionCone;

        public int CurrentBehaviourIndex => currentBehaviourIndex;
        public string CurrentBehaviourName => currentBehaviourName;

        public RFThreatBehaviour CurrentBehaviour
        {
            get
            {
                if (behaviours == null)
                    return null;

                if (currentBehaviourIndex < 0 || currentBehaviourIndex >= behaviours.Count)
                    return null;

                return behaviours[currentBehaviourIndex];
            }
        }

        public float LookAngle
        {
            get
            {
                Transform root = GetLookRoot();
                return root != null ? root.eulerAngles.z : transform.eulerAngles.z;
            }
        }

        private void Reset()
        {
            rb = GetComponent<Rigidbody2D>();
            anim = GetComponentInChildren<Animator>();
            visionCone = GetComponentInChildren<ThreatVisionCone>();
            collisionMotor = GetComponent<ThreatCollisionMotor>();
            pathAgent = GetComponent<ThreatPathAgent2D>();

            lookRoot = visionCone != null ? visionCone.transform : transform;
        }

        private void Awake()
        {
            if (rb == null)
                rb = GetComponent<Rigidbody2D>();

            if (anim == null)
                anim = GetComponentInChildren<Animator>();

            if (visionCone == null)
                visionCone = GetComponentInChildren<ThreatVisionCone>();

            if (collisionMotor == null)
                collisionMotor = GetComponent<ThreatCollisionMotor>();

            if (pathAgent == null)
                pathAgent = GetComponent<ThreatPathAgent2D>();

            if (lookRoot == null)
                lookRoot = visionCone != null ? visionCone.transform : transform;

            startPosition = rb.position;

            ConfigureRigidbody();
            CacheAnimatorParameters();

            if (visionCone != null)
                visionCone.SetVisionActive(false);

            isAwake = false;
            currentBehaviourIndex = -1;
            RefreshCurrentBehaviourDebugName();

            SetState(ThreatState.Sleeping);
            currentStateName = state.ToString();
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
            {
                NoiseManager.Instance.NoiseFull -= WakeUp;
                NoiseManager.Instance.NoiseFullAtPosition -= WakeUpAt;
            }
        }

        private void FixedUpdate()
        {
            if (!isAwake)
            {
                StopMovement();
                return;
            }

            TryAcquireVisiblePlayerForCurrentBehaviour();
            EvaluateBehaviour();

            if (CurrentBehaviour != null)
                CurrentBehaviour.Tick(this);
            else
                StopMovement();
        }

        private void ConfigureRigidbody()
        {
            if (rb == null)
                return;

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
            NoiseManager.Instance.NoiseFullAtPosition -= WakeUpAt;

            NoiseManager.Instance.NoiseFull += WakeUp;
            NoiseManager.Instance.NoiseFullAtPosition += WakeUpAt;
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
                    hasIsAwake = true;

                if (parameters[i].nameHash == isMovingHash &&
                    parameters[i].type == AnimatorControllerParameterType.Bool)
                    hasIsMoving = true;
            }
        }

        public void WakeUp()
        {
            if (NoiseManager.Instance != null && NoiseManager.Instance.HasLastNoisePosition)
            {
                WakeUpAt(NoiseManager.Instance.LastNoisePosition);
                return;
            }

            WakeUpAt(transform.position);
        }

        public void WakeUpAt(Vector2 noisePosition)
        {
            isAwake = true;

            hasInvestigationTarget = true;
            investigationTarget = noisePosition;

            investigationCompleted = false;
            searchCompleted = false;

            currentTarget = null;
            capturedPlayer = null;
            lastKnownPlayerPosition = noisePosition;

            if (debugLogs)
                Debug.Log($"[Threat] Wake up at noise position: {noisePosition}", this);

            ForceExitAndReevaluate();
        }

        public void Sleep()
        {
            isAwake = false;

            hasInvestigationTarget = false;
            investigationCompleted = false;
            searchCompleted = false;

            currentTarget = null;
            capturedPlayer = null;
            temporarilyIgnoredPlayer = null;
            temporarilyIgnoredPlayerUntilTime = -999f;

            ForceExitCurrentBehaviour();

            if (visionCone != null)
                visionCone.SetVisionActive(false);

            StopMovement();
            SetState(ThreatState.Sleeping);

            if (debugLogs)
                Debug.Log("[Threat] Sleep", this);
        }

        public void SetState(ThreatState newState)
        {
            if (state == newState)
            {
                currentStateName = state.ToString();
                return;
            }

            state = newState;
            currentStateName = state.ToString();

            bool awakeAnimatorValue = state != ThreatState.Sleeping;

            if (anim != null && hasIsAwake)
                anim.SetBool(isAwakeHash, awakeAnimatorValue);

            if (state == ThreatState.Sleeping)
                SetMovingAnimation(false);

            if (debugLogs)
                Debug.Log($"[Threat] State: {state}", this);
        }

        private void TryAcquireVisiblePlayerForCurrentBehaviour()
        {
            RFThreatBehaviour behaviour = CurrentBehaviour;

            if (behaviour != null && !behaviour.lookForPlayersWhileInBehaviour)
                return;

            if (capturedPlayer != null)
                return;

            PlayerController visiblePlayer = FindVisiblePlayer();

            if (visiblePlayer != null)
                SetCurrentTarget(visiblePlayer);
        }

        private void EvaluateBehaviour()
        {
            RFThreatBehaviour current = CurrentBehaviour;

            if (current != null && !current.CanExit(this))
                return;

            int bestIndex = FindFirstEnterableBehaviourIndex();

            if (bestIndex == currentBehaviourIndex)
                return;

            ChangeBehaviour(bestIndex);
        }

        private int FindFirstEnterableBehaviourIndex()
        {
            if (behaviours == null)
                return -1;

            for (int i = 0; i < behaviours.Count; i++)
            {
                RFThreatBehaviour behaviour = behaviours[i];

                if (behaviour == null)
                    continue;

                if (behaviour.CanEnter(this))
                    return i;
            }

            return -1;
        }

        private void ChangeBehaviour(int newIndex)
        {
            if (currentBehaviourIndex == newIndex)
                return;

            ForceExitCurrentBehaviour();

            currentBehaviourIndex = newIndex;
            RefreshCurrentBehaviourDebugName();

            if (CurrentBehaviour != null)
            {
                CurrentBehaviour.OnEnter(this);
                RefreshCurrentBehaviourDebugName();

                if (debugLogs)
                    Debug.Log($"[Threat] Behaviour Enter: {currentBehaviourName}", this);
            }
        }

        private void ForceExitCurrentBehaviour()
        {
            if (CurrentBehaviour == null)
            {
                currentBehaviourIndex = -1;
                RefreshCurrentBehaviourDebugName();
                return;
            }

            string exitingName = GetBehaviourDisplayName(CurrentBehaviour);

            CurrentBehaviour.OnExit(this);

            if (debugLogs)
                Debug.Log($"[Threat] Behaviour Exit: {exitingName}", this);

            currentBehaviourIndex = -1;
            RefreshCurrentBehaviourDebugName();
        }

        public void ForceExitAndReevaluate()
        {
            ForceExitCurrentBehaviour();
            EvaluateBehaviour();
        }

        public bool ForceBehaviourByType<T>(bool interruptCurrent = true) where T : RFThreatBehaviour
        {
            if (behaviours == null)
                return false;

            for (int i = 0; i < behaviours.Count; i++)
            {
                if (behaviours[i] is T)
                {
                    if (interruptCurrent)
                        ForceExitCurrentBehaviour();

                    ChangeBehaviour(i);
                    return true;
                }
            }

            return false;
        }

        private void RefreshCurrentBehaviourDebugName()
        {
            currentBehaviourName = CurrentBehaviour == null
                ? "None"
                : GetBehaviourDisplayName(CurrentBehaviour);
        }

        private string GetBehaviourDisplayName(RFThreatBehaviour behaviour)
        {
            if (behaviour == null)
                return "None";

            if (!string.IsNullOrWhiteSpace(behaviour.Name))
                return behaviour.Name;

            return behaviour.GetType().Name;
        }

        public void MarkInvestigationCompleted()
        {
            investigationCompleted = true;
        }

        public void MarkSearchCompleted()
        {
            searchCompleted = true;
        }

        public PlayerController FindVisiblePlayer()
        {
            if (visionCone == null)
                return null;

            PlayerController[] players = FindObjectsOfType<PlayerController>();

            PlayerController closest = null;
            float closestDistanceSqr = float.MaxValue;

            for (int i = 0; i < players.Length; i++)
            {
                PlayerController player = players[i];

                if (player == null)
                    continue;

                if (IsPlayerTemporarilyIgnored(player))
                    continue;

                PlayerHideController hideController = player.GetComponent<PlayerHideController>();

                if (hideController != null && hideController.IsHidden)
                    continue;

                if (!visionCone.CanSeePlayer(player))
                    continue;

                float distanceSqr = ((Vector2)player.transform.position - Position).sqrMagnitude;

                if (distanceSqr < closestDistanceSqr)
                {
                    closestDistanceSqr = distanceSqr;
                    closest = player;
                }
            }

            return closest;
        }

        public void SetCurrentTarget(PlayerController target)
        {
            currentTarget = target;

            if (currentTarget != null)
                lastKnownPlayerPosition = currentTarget.transform.position;
        }

        public void ClearCurrentTarget()
        {
            currentTarget = null;
        }

        public void IgnorePlayerTemporarily(PlayerController player, float duration)
        {
            if (player == null)
                return;

            temporarilyIgnoredPlayer = player;
            temporarilyIgnoredPlayerUntilTime = Time.time + Mathf.Max(0f, duration);

            if (currentTarget == player)
                currentTarget = null;

            if (debugLogs)
                Debug.Log($"[Threat] Temporarily ignoring released player: {player.name} for {duration:0.00}s", player);
        }

        private bool IsPlayerTemporarilyIgnored(PlayerController player)
        {
            if (player == null)
                return false;

            if (temporarilyIgnoredPlayer == null)
                return false;

            if (Time.time >= temporarilyIgnoredPlayerUntilTime)
            {
                temporarilyIgnoredPlayer = null;
                temporarilyIgnoredPlayerUntilTime = -999f;
                return false;
            }

            return temporarilyIgnoredPlayer == player;
        }

        public void SetCapturedPlayer(PlayerController player)
        {
            capturedPlayer = player;
        }

        public void ClearCapturedPlayer()
        {
            capturedPlayer = null;
        }

        public void MoveTowards(Vector2 targetPosition, float speed)
        {
            if (rb == null)
                return;

            Vector2 currentPosition = rb.position;
            Vector2 toTarget = targetPosition - currentPosition;

            if (toTarget.sqrMagnitude <= stopDistance * stopDistance)
            {
                StopMovement();
                return;
            }

            Vector2 moved;

            if (pathAgent != null && pathAgent.enabled)
            {
                moved = pathAgent.MoveTowards(targetPosition, speed, Time.fixedDeltaTime);
            }
            else
            {
                Vector2 direction = toTarget.normalized;
                float desiredDistance = speed * Time.fixedDeltaTime;
                float remainingDistanceToTarget = toTarget.magnitude;
                float moveDistance = Mathf.Min(desiredDistance, remainingDistanceToTarget);

                Vector2 delta = direction * moveDistance;

                if (collisionMotor != null)
                    moved = collisionMotor.Move(delta);
                else
                {
                    rb.MovePosition(currentPosition + delta);
                    moved = delta;
                }
            }

            SetMovingAnimation(moved.sqrMagnitude > 0.000001f);
        }

        public void StopMovement()
        {
            SetMovingAnimation(false);

            if (pathAgent != null)
                pathAgent.ClearPath();

            if (rb == null)
                return;

#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector2.zero;
#else
            rb.velocity = Vector2.zero;
#endif

            rb.angularVelocity = 0f;
        }

        public void LookAt(Vector2 worldPosition, bool instant = false)
        {
            Transform root = GetLookRoot();

            if (root == null)
                return;

            Vector2 origin = root.position;
            Vector2 direction = worldPosition - origin;

            if (direction.sqrMagnitude <= 0.0001f)
                return;

            LookInDirection(direction.normalized, instant);
        }

        public void LookInAngle(float angle, bool instant = false)
        {
            Vector2 direction = AngleToDirection(angle);
            LookInDirection(direction, instant);
        }

        public void LookInDirection(Vector2 direction, bool instant = false)
        {
            Transform root = GetLookRoot();

            if (root == null)
                return;

            if (direction.sqrMagnitude <= 0.0001f)
                return;

            if (!rotateLookRootOnZ)
                return;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            Quaternion targetRotation = Quaternion.Euler(0f, 0f, angle);

            if (instant || lookRotateSpeed <= 0f)
            {
                root.rotation = targetRotation;
                return;
            }

            root.rotation = Quaternion.RotateTowards(
                root.rotation,
                targetRotation,
                lookRotateSpeed * Time.fixedDeltaTime
            );
        }

        private Transform GetLookRoot()
        {
            if (lookRoot != null)
                return lookRoot;

            if (visionCone != null)
                return visionCone.transform;

            return transform;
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

            if (capturedPlayer != null)
                return;

            if (Time.time < lastCatchTime + catchCooldown)
                return;

            PlayerController playerController = other.GetComponentInParent<PlayerController>();

            if (playerController == null)
                return;

            if (IsPlayerTemporarilyIgnored(playerController))
                return;

            PlayerHideController hideController = playerController.GetComponent<PlayerHideController>();

            if (hideController != null && hideController.IsHidden)
                return;

            PlayerInteractor interactor = playerController.GetComponent<PlayerInteractor>();

            if (interactor != null && interactor.IsCarrying)
                interactor.DropCarriedObject();

            lastCatchTime = Time.time;

            SetCapturedPlayer(playerController);

            bool captureStarted = ForceBehaviourByType<RFCaptureCaughtPlayerBehaviour>();

            if (!captureStarted)
                StartCoroutine(StunPlayerRoutine(playerController));

            if (debugLogs)
            {
                if (captureStarted)
                    Debug.Log($"[Threat] Captured {playerController.name}", playerController);
                else
                    Debug.Log($"[Threat] Caught {playerController.name} but no capture behaviour was found. Using stun fallback.", playerController);
            }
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

        public void StunPlayerAfterCapture(PlayerController player, float duration, bool restoreMovementAfterStun)
        {
            if (player == null)
                return;

            StartCoroutine(StunPlayerAfterCaptureRoutine(player, duration, restoreMovementAfterStun));
        }

        private IEnumerator StunPlayerAfterCaptureRoutine(PlayerController player, float duration, bool restoreMovementAfterStun)
        {
            if (player == null)
                yield break;

            player.SetCanMove(false);

            yield return new WaitForSeconds(duration);

            if (player == null)
                yield break;

            if (!restoreMovementAfterStun)
                yield break;

            bool roundAllowsMovement = RoundManager.Instance == null || RoundManager.Instance.IsPlaying;

            if (roundAllowsMovement)
                player.SetCanMove(true);
        }

        private void SetMovingAnimation(bool moving)
        {
            if (anim != null && hasIsMoving)
                anim.SetBool(isMovingHash, moving);
        }

        private static Vector2 AngleToDirection(float angle)
        {
            float radians = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        [ContextMenu("Wake Up Test")]
        private void WakeUpTest()
        {
            WakeUp();
        }

        [ContextMenu("Wake Up At Current Position Test")]
        private void WakeUpAtCurrentPositionTest()
        {
            WakeUpAt(transform.position);
        }

        [ContextMenu("Sleep Test")]
        private void SleepTest()
        {
            Sleep();
        }

        private void OnDrawGizmosSelected()
        {
            if (CurrentBehaviour != null)
                CurrentBehaviour.OnDrawGizmos(this);
        }
    }
}