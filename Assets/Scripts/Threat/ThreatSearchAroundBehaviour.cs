using UnityEngine;

namespace RaccoonFeast
{
    public class ThreatSearchAroundBehaviour : ThreatBehaviourBase
    {
        [Header("Search Around")]
        [SerializeField] private float searchDuration = 3f;
        [SerializeField] private float lookStepDuration = 0.5f;

        [Tooltip("Angles relative to the current forward direction.")]
        [SerializeField] private float[] searchAngles = { 0f, 45f, -45f, 90f, -90f, 180f };

        public float SearchDuration => searchDuration;
        public float LookStepDuration => lookStepDuration;
        public float[] SearchAngles => searchAngles;

        private void Reset()
        {
            SetBehaviourInfo(ThreatBehaviourType.SearchAround, 40);
        }

        public override void EditorSetup()
        {
            SetBehaviourInfo(ThreatBehaviourType.SearchAround, 40);

            if (searchAngles == null || searchAngles.Length == 0)
                searchAngles = new float[] { 0f, 45f, -45f, 90f, -90f, 180f };
        }
    }
}