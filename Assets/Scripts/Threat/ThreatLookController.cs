using UnityEngine;

namespace RaccoonFeast
{
    public class ThreatLookController : ThreatBehaviourBase
    {
        [Header("Look References")]
        [SerializeField] private Transform lookRoot;

        [Header("Look Settings")]
        [SerializeField] private bool rotateOnZ = true;
        [SerializeField] private float rotateSpeed = 720f;

        public Transform LookRoot => lookRoot;

        private void Reset()
        {
            lookRoot = transform;
            SetBehaviourInfo(ThreatBehaviourType.Look, 20);
        }

        public override void EditorSetup()
        {
            SetBehaviourInfo(ThreatBehaviourType.Look, 20);

            if (lookRoot == null)
                lookRoot = transform;
        }

        public void LookAt(Vector2 worldPosition, bool instant = false)
        {
            if (lookRoot == null)
                return;

            Vector2 origin = lookRoot.position;
            Vector2 direction = worldPosition - origin;

            if (direction.sqrMagnitude <= 0.0001f)
                return;

            LookInDirection(direction.normalized, instant);
        }

        public void LookInDirection(Vector2 direction, bool instant = false)
        {
            if (lookRoot == null)
                return;

            if (direction.sqrMagnitude <= 0.0001f)
                return;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

            if (!rotateOnZ)
                return;

            Quaternion targetRotation = Quaternion.Euler(0f, 0f, angle);

            if (instant || rotateSpeed <= 0f)
            {
                lookRoot.rotation = targetRotation;
                return;
            }

            lookRoot.rotation = Quaternion.RotateTowards(
                lookRoot.rotation,
                targetRotation,
                rotateSpeed * Time.deltaTime
            );
        }
    }
}