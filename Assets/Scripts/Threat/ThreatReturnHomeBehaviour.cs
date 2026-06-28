using UnityEngine;

namespace RaccoonFeast
{
    public class ThreatReturnHomeBehaviour : ThreatBehaviourBase
    {
        [Header("Return Home")]
        [SerializeField] private float returnSpeed = 3.5f;
        [SerializeField] private float arriveDistance = 0.15f;
        [SerializeField] private bool disableVisionWhileReturning = true;

        public float ReturnSpeed => returnSpeed;
        public float ArriveDistance => arriveDistance;
        public bool DisableVisionWhileReturning => disableVisionWhileReturning;

        private void Reset()
        {
            SetBehaviourInfo(ThreatBehaviourType.ReturnHome, 60);
        }

        public override void EditorSetup()
        {
            SetBehaviourInfo(ThreatBehaviourType.ReturnHome, 60);
        }
    }
}