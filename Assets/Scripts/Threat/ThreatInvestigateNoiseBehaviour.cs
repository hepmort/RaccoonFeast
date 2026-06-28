using UnityEngine;

namespace RaccoonFeast
{
    public class ThreatInvestigateNoiseBehaviour : ThreatBehaviourBase
    {
        [Header("Investigate Noise")]
        [SerializeField] private float arriveDistance = 0.35f;
        [SerializeField] private float investigateSpeed = 4f;
        [SerializeField] private bool lookAtNoiseTarget = true;

        public float ArriveDistance => arriveDistance;
        public float InvestigateSpeed => investigateSpeed;
        public bool LookAtNoiseTarget => lookAtNoiseTarget;

        private void Reset()
        {
            SetBehaviourInfo(ThreatBehaviourType.InvestigateNoise, 30);
        }

        public override void EditorSetup()
        {
            SetBehaviourInfo(ThreatBehaviourType.InvestigateNoise, 30);
        }
    }
}