using UnityEngine;

namespace RaccoonFeast
{
    public abstract class ThreatBehaviourBase : MonoBehaviour
    {
        [Header("Threat Behaviour")]
        [SerializeField] private ThreatBehaviourType behaviourType = ThreatBehaviourType.Custom;
        [SerializeField] private int executionOrder = 0;

        public ThreatBehaviourType BehaviourType => behaviourType;
        public int ExecutionOrder => executionOrder;

        public virtual string DisplayName => GetType().Name;

        public virtual void EditorSetup()
        {
        }

        protected void SetBehaviourInfo(ThreatBehaviourType type, int order)
        {
            behaviourType = type;
            executionOrder = order;
        }
    }
}