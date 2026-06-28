using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace RaccoonFeast
{
    public abstract class UniqueIdAsset : ScriptableObject
    {
        [SerializeField, HideInInspector] private string uniqueId;

        public string Id
        {
            get
            {
                EnsureId();
                return uniqueId;
            }
        }

        protected virtual string IdPrefix => GetType().Name;

        protected virtual void OnValidate()
        {
            EnsureId();

#if UNITY_EDITOR
            EditorUtility.SetDirty(this);
#endif
        }

        protected void EnsureId()
        {
            if (!string.IsNullOrWhiteSpace(uniqueId))
                return;

            uniqueId = UniqueIdUtility.CreateId(IdPrefix);
        }

#if UNITY_EDITOR
        [ContextMenu("Regenerate Internal Id")]
        private void RegenerateInternalId()
        {
            uniqueId = UniqueIdUtility.CreateId(IdPrefix);
            EditorUtility.SetDirty(this);
        }
#endif
    }
}