using System;
using System.Collections.Generic;
using UnityEngine;

namespace RaccoonFeast
{
    public class ThreatBehaviourStack : MonoBehaviour
    {
        [Header("Runtime Behaviours")]
        [SerializeField] private List<ThreatBehaviourBase> behaviours = new List<ThreatBehaviourBase>();

        public IReadOnlyList<ThreatBehaviourBase> Behaviours => behaviours;

        private void Reset()
        {
            Refresh();
        }

        private void OnValidate()
        {
            Refresh();
        }

        [ContextMenu("Refresh Behaviours")]
        public void Refresh()
        {
            behaviours.Clear();

            ThreatBehaviourBase[] foundBehaviours = GetComponents<ThreatBehaviourBase>();

            Array.Sort(foundBehaviours, (a, b) =>
            {
                if (a == null && b == null) return 0;
                if (a == null) return 1;
                if (b == null) return -1;

                int orderCompare = a.ExecutionOrder.CompareTo(b.ExecutionOrder);

                if (orderCompare != 0)
                    return orderCompare;

                return string.Compare(a.DisplayName, b.DisplayName, StringComparison.Ordinal);
            });

            for (int i = 0; i < foundBehaviours.Length; i++)
            {
                if (foundBehaviours[i] != null)
                    behaviours.Add(foundBehaviours[i]);
            }
        }

        public T GetBehaviour<T>() where T : ThreatBehaviourBase
        {
            for (int i = 0; i < behaviours.Count; i++)
            {
                if (behaviours[i] is T typedBehaviour)
                    return typedBehaviour;
            }

            return GetComponent<T>();
        }
    }
}