using UnityEngine;

namespace RaccoonFeast
{
    public class ThreatChaseVisiblePlayerBehaviour : ThreatBehaviourBase
    {
        [Header("Chase Visible Player")]
        [SerializeField] private float chaseSpeed = 4.8f;
        [SerializeField] private float loseSightGraceTime = 0.8f;
        [SerializeField] private bool chaseLastKnownPosition = true;

        public float ChaseSpeed => chaseSpeed;
        public float LoseSightGraceTime => loseSightGraceTime;
        public bool ChaseLastKnownPosition => chaseLastKnownPosition;

        private void Reset()
        {
            SetBehaviourInfo(ThreatBehaviourType.ChaseVisiblePlayer, 50);
        }

        public override void EditorSetup()
        {
            SetBehaviourInfo(ThreatBehaviourType.ChaseVisiblePlayer, 50);
        }
    }
}