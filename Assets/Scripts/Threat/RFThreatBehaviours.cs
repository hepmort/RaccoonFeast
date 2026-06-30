using System;
using UnityEngine;
using UnityEngine.Events;

namespace RaccoonFeast
{
    [Serializable]
    public class RFChaseVisiblePlayerBehaviour : RFThreatBehaviour
    {
        [Header("Chase")]
        public float speed = 4.8f;
        public float loseSightGraceTime = 0.8f;
        public bool chaseLastKnownPosition = true;

        [NonSerialized] private float loseSightTimer;

        public RFChaseVisiblePlayerBehaviour()
        {
            Name = "Chase Visible Player";
            visionActiveWhileInBehaviour = true;
            lookForPlayersWhileInBehaviour = true;
        }

        public override bool CanEnter(ThreatController threat)
        {
            if (!base.CanEnter(threat))
                return false;

            return threat.CurrentTarget != null;
        }

        public override void OnEnter(ThreatController threat)
        {
            base.OnEnter(threat);

            threat.SetState(ThreatState.Chasing);
            loseSightTimer = loseSightGraceTime;
        }

        public override void Tick(ThreatController threat)
        {
            if (threat.CurrentTarget == null)
            {
                threat.ForceExitAndReevaluate();
                return;
            }

            PlayerHideController hideController = threat.CurrentTarget.GetComponent<PlayerHideController>();

            if (hideController != null && hideController.IsHidden)
            {
                threat.ClearCurrentTarget();
                threat.ForceExitAndReevaluate();
                return;
            }

            PlayerController visiblePlayer = threat.FindVisiblePlayer();

            if (visiblePlayer != null)
            {
                threat.SetCurrentTarget(visiblePlayer);
                loseSightTimer = loseSightGraceTime;
            }
            else
            {
                loseSightTimer -= threat.DeltaTime;
            }

            if (loseSightTimer <= 0f)
            {
                threat.ClearCurrentTarget();
                threat.MarkInvestigationCompleted();
                threat.ForceExitAndReevaluate();
                return;
            }

            Vector2 targetPosition = chaseLastKnownPosition
                ? threat.LastKnownPlayerPosition
                : threat.CurrentTarget.transform.position;

            threat.LookAt(targetPosition);
            threat.MoveTowards(targetPosition, speed);
        }
    }

    [Serializable]
    public class RFInvestigateNoiseBehaviour : RFThreatBehaviour
    {
        [Header("Investigate Noise")]
        public float speed = 4f;
        public float arriveDistance = 0.35f;
        public bool lookAtNoiseTarget = true;

        public RFInvestigateNoiseBehaviour()
        {
            Name = "Investigate Noise";
            visionActiveWhileInBehaviour = true;
            lookForPlayersWhileInBehaviour = true;
        }

        public override bool CanEnter(ThreatController threat)
        {
            if (!base.CanEnter(threat))
                return false;

            return threat.HasInvestigationTarget && !threat.InvestigationCompleted;
        }

        public override void OnEnter(ThreatController threat)
        {
            base.OnEnter(threat);

            threat.SetState(ThreatState.Investigating);

            if (lookAtNoiseTarget)
                threat.LookAt(threat.InvestigationTarget, true);
        }

        public override void Tick(ThreatController threat)
        {
            if (lookAtNoiseTarget)
                threat.LookAt(threat.InvestigationTarget);

            float distance = Vector2.Distance(threat.Position, threat.InvestigationTarget);

            if (distance <= arriveDistance)
            {
                threat.StopMovement();
                threat.MarkInvestigationCompleted();
                threat.ForceExitAndReevaluate();
                return;
            }

            threat.MoveTowards(threat.InvestigationTarget, speed);
        }
    }

    [Serializable]
    public class RFSearchAroundBehaviour : RFThreatBehaviour
    {
        [Header("Search Around")]
        public float searchDuration = 3f;
        public float lookStepDuration = 0.45f;
        public float[] searchAngles = { 0f, 45f, -45f, 90f, -90f, 180f };

        [NonSerialized] private float timer;
        [NonSerialized] private float stepTimer;
        [NonSerialized] private int angleIndex;
        [NonSerialized] private float baseAngle;

        public RFSearchAroundBehaviour()
        {
            Name = "Search Around";
            visionActiveWhileInBehaviour = true;
            lookForPlayersWhileInBehaviour = true;
        }

        public override bool CanEnter(ThreatController threat)
        {
            if (!base.CanEnter(threat))
                return false;

            return threat.HasInvestigationTarget &&
                   threat.InvestigationCompleted &&
                   !threat.SearchCompleted;
        }

        public override void OnEnter(ThreatController threat)
        {
            base.OnEnter(threat);

            threat.SetState(ThreatState.Searching);

            timer = searchDuration;
            stepTimer = 0f;
            angleIndex = 0;
            baseAngle = threat.LookAngle;

            threat.StopMovement();
        }

        public override void Tick(ThreatController threat)
        {
            timer -= threat.DeltaTime;
            stepTimer -= threat.DeltaTime;

            threat.StopMovement();

            if (timer <= 0f)
            {
                threat.MarkSearchCompleted();
                threat.ForceExitAndReevaluate();
                return;
            }

            if (searchAngles == null || searchAngles.Length == 0)
                return;

            if (stepTimer <= 0f)
            {
                stepTimer = Mathf.Max(0.05f, lookStepDuration);
                angleIndex++;

                if (angleIndex >= searchAngles.Length)
                    angleIndex = 0;
            }

            threat.LookInAngle(baseAngle + searchAngles[angleIndex]);
        }
    }

    [Serializable]
    public class RFReturnHomeBehaviour : RFThreatBehaviour
    {
        [Header("Return Home")]
        public float speed = 3.5f;
        public float arriveDistance = 0.15f;
        public bool sleepWhenArrived = true;

        public RFReturnHomeBehaviour()
        {
            Name = "Return Home";
            visionActiveWhileInBehaviour = false;
            lookForPlayersWhileInBehaviour = false;
        }

        public override bool CanEnter(ThreatController threat)
        {
            if (!base.CanEnter(threat))
                return false;

            return threat.IsAwake && threat.SearchCompleted;
        }

        public override void OnEnter(ThreatController threat)
        {
            base.OnEnter(threat);
            threat.SetState(ThreatState.Returning);
        }

        public override void Tick(ThreatController threat)
        {
            float distance = Vector2.Distance(threat.Position, threat.StartPosition);

            if (distance <= arriveDistance)
            {
                threat.StopMovement();

                if (sleepWhenArrived)
                    threat.Sleep();
                else
                    threat.ForceExitAndReevaluate();

                return;
            }

            threat.LookAt(threat.StartPosition);
            threat.MoveTowards(threat.StartPosition, speed);
        }
    }


    [Serializable]
    public class RFCaptureCaughtPlayerBehaviour : RFThreatBehaviour
    {
        public enum AfterDeliveryAction
        {
            Sleep,
            ReturnHome,
            ContinueBehaviourEvaluation
        }

        [Header("Capture Target")]
        [Tooltip("Lugar donde la amenaza lleva al player atrapado. Ej: afuera, canasta, jaula.")]
        public Transform deliveryPoint;

        [Tooltip("Punto exacto donde se suelta al player. Si está vacío, usa Delivery Point.")]
        public Transform releasePoint;

        [Header("Carry")]
        [Tooltip("Punto donde el player queda pegado mientras la amenaza lo carga. Si está vacío, usa ThreatController.CapturedPlayerCarryPoint.")]
        public Transform carryPointOverride;

        public Vector2 carriedPlayerLocalOffset = Vector2.zero;

        [Tooltip("Si true, el player rota igual que el carry point.")]
        public bool matchCarryPointRotation = false;

        [Header("Movement")]
        public float carrySpeed = 3.8f;
        public float arriveDistance = 0.2f;



        [Header("Player Control")]
        public bool disablePlayerMovementWhileCaptured = true;

        [Tooltip("Si true, al soltarlo vuelve a permitir movimiento, siempre que la ronda siga activa.")]
        public bool restorePlayerMovementOnRelease = true;

        [Tooltip("Si true, al soltarlo queda stuneado un rato antes de recuperar movimiento.")]
        public bool stunPlayerAfterRelease = true;

        [Min(0f)]
        public float stunAfterReleaseDuration = 1.25f;

        [Header("Release Protection")]
        [Tooltip("Tiempo durante el cual la amenaza ignora al player después de soltarlo para evitar bucles de chase/capture.")]
        public float ignoreReleasedPlayerDuration = 1.25f;

        [Header("Flow")]
        public AfterDeliveryAction afterDeliveryAction = AfterDeliveryAction.ReturnHome;

        [Header("Events")]
        public UnityEvent onCaptureStarted;
        public UnityEvent onDelivered;
        public UnityEvent onCaptureFinished;

        [NonSerialized] private PlayerController capturedPlayer;
        [NonSerialized] private PlayerInteractor capturedInteractor;

        public RFCaptureCaughtPlayerBehaviour()
        {
            Name = "Capture Caught Player";
            visionActiveWhileInBehaviour = false;
            lookForPlayersWhileInBehaviour = false;
            minTimeInBehaviour = 0f;
        }

        public override bool CanEnter(ThreatController threat)
        {
            if (!base.CanEnter(threat))
                return false;

            return threat.CapturedPlayer != null;
        }

        public override void OnEnter(ThreatController threat)
        {
            base.OnEnter(threat);

            threat.SetState(ThreatState.Capturing);

            capturedPlayer = threat.CapturedPlayer;

            if (capturedPlayer == null)
            {
                threat.ForceExitAndReevaluate();
                return;
            }

            capturedInteractor = capturedPlayer.GetComponent<PlayerInteractor>();

            if (capturedInteractor != null && capturedInteractor.IsCarrying)
                capturedInteractor.DropCarriedObject();

            if (disablePlayerMovementWhileCaptured)
                capturedPlayer.SetCanMove(false);

            Transform carryPoint = GetCarryPoint(threat);

            if (carryPoint != null)
                AttachPlayerToCarryPoint(capturedPlayer, carryPoint);

            threat.ClearCurrentTarget();
            threat.StopMovement();

            onCaptureStarted?.Invoke();

            if (deliveryPoint == null)
            {
                Debug.LogWarning("[RFCaptureCaughtPlayerBehaviour] Delivery Point is missing.", threat);
                FinishCapture(threat);
            }
        }

        public override bool CanExit(ThreatController threat)
        {
            if (!base.CanExit(threat))
                return false;

            return capturedPlayer == null || threat.CapturedPlayer == null;
        }

        public override void Tick(ThreatController threat)
        {
            if (capturedPlayer == null || threat.CapturedPlayer == null)
            {
                FinishCapture(threat);
                return;
            }

            Transform carryPoint = GetCarryPoint(threat);

            if (carryPoint != null)
                AttachPlayerToCarryPoint(capturedPlayer, carryPoint);

            if (deliveryPoint == null)
            {
                FinishCapture(threat);
                return;
            }

            Vector2 destination = deliveryPoint.position;

            threat.LookAt(destination);

            float distance = Vector2.Distance(threat.Position, destination);

            if (distance <= arriveDistance)
            {
                DeliverPlayer(threat);
                return;
            }

            threat.MoveTowards(destination, carrySpeed);
        }

        public override void Interrupt(ThreatController threat)
        {
            ReleasePlayer(threat);
        }

        public override void OnExit(ThreatController threat)
        {
            ReleasePlayer(threat);
            base.OnExit(threat);
        }

        private Transform GetCarryPoint(ThreatController threat)
        {
            if (carryPointOverride != null)
                return carryPointOverride;

            return threat.CapturedPlayerCarryPoint;
        }

        private void AttachPlayerToCarryPoint(PlayerController player, Transform carryPoint)
        {
            if (player == null || carryPoint == null)
                return;

            player.transform.position = carryPoint.TransformPoint(carriedPlayerLocalOffset);

            if (matchCarryPointRotation)
                player.transform.rotation = carryPoint.rotation;
        }

        private void DeliverPlayer(ThreatController threat)
        {
            if (capturedPlayer != null)
            {
                Vector3 finalPosition = releasePoint != null
                    ? releasePoint.position
                    : deliveryPoint.position;

                capturedPlayer.transform.position = finalPosition;
            }

            onDelivered?.Invoke();

            FinishCapture(threat);
        }

        private void FinishCapture(ThreatController threat)
        {
            ReleasePlayer(threat);

            onCaptureFinished?.Invoke();

            switch (afterDeliveryAction)
            {
                case AfterDeliveryAction.Sleep:
                    threat.Sleep();
                    break;

                case AfterDeliveryAction.ReturnHome:
                    threat.MarkSearchCompleted();
                    threat.ForceExitAndReevaluate();
                    break;

                case AfterDeliveryAction.ContinueBehaviourEvaluation:
                    threat.ForceExitAndReevaluate();
                    break;
            }
        }

        private void ReleasePlayer(ThreatController threat)
        {
            PlayerController releasedPlayer = capturedPlayer;

            if (releasedPlayer != null)
            {
                if (stunPlayerAfterRelease && stunAfterReleaseDuration > 0f)
                {
                    threat.StunPlayerAfterCapture(releasedPlayer, stunAfterReleaseDuration, restorePlayerMovementOnRelease);
                }
                else if (restorePlayerMovementOnRelease)
                {
                    bool roundAllowsMovement = RoundManager.Instance == null || RoundManager.Instance.IsPlaying;

                    if (roundAllowsMovement)
                        releasedPlayer.SetCanMove(true);
                }
            }

            if (releasedPlayer != null && ignoreReleasedPlayerDuration > 0f)
                threat.IgnorePlayerTemporarily(releasedPlayer, ignoreReleasedPlayerDuration);

            capturedPlayer = null;
            capturedInteractor = null;

            threat.ClearCapturedPlayer();
            threat.ClearCurrentTarget();
        }
    }



}