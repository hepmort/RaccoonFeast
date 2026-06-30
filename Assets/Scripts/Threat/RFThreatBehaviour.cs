using System;
using UnityEngine;
using UnityEngine.Events;

namespace RaccoonFeast
{
    [Serializable]
    public abstract class RFThreatBehaviour
    {
        public bool ignoreBehaviour = false;

        [Header("Display")]
        public string Name = "";

        [Header("Flow")]
        public float minTimeInBehaviour = 0f;

        [Header("Vision")]
        public bool visionActiveWhileInBehaviour = true;
        public bool lookForPlayersWhileInBehaviour = true;

        [Header("Events")]
        public UnityEvent onBehaviourEntered;
        public UnityEvent onBehaviourExited;

        [NonSerialized] public bool CurrentlyPerforming;
        [NonSerialized] public float LastEntered = -1f;
        [NonSerialized] public float LastExited = -1f;

        public virtual void OnEnter(ThreatController threat)
        {
            CurrentlyPerforming = true;
            LastEntered = Time.time;

            if (threat.VisionCone != null)
                threat.VisionCone.SetVisionActive(visionActiveWhileInBehaviour);

            onBehaviourEntered?.Invoke();
        }

        public virtual void OnExit(ThreatController threat)
        {
            CurrentlyPerforming = false;
            LastExited = Time.time;

            onBehaviourExited?.Invoke();
        }

        public virtual bool CanEnter(ThreatController threat)
        {
            if (ignoreBehaviour)
                return false;

            return true;
        }

        public virtual bool CanExit(ThreatController threat)
        {
            if (ignoreBehaviour)
                return true;

            if (IsWithinMinTimeWindow())
                return false;

            return true;
        }

        public virtual void Interrupt(ThreatController threat)
        {
        }

        protected bool IsWithinMinTimeWindow()
        {
            if (minTimeInBehaviour <= 0f)
                return false;

            if (LastEntered < 0f)
                return false;

            return Time.time - LastEntered < minTimeInBehaviour;
        }

        public abstract void Tick(ThreatController threat);

        public virtual void OnDrawGizmos(ThreatController threat)
        {
        }
    }
}