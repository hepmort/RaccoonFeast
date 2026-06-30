using UnityEngine;

namespace RaccoonFeast
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class ThreatCollisionMotor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Rigidbody2D rb;

        [Tooltip("Collider sólido principal de la amenaza. NO uses el trigger de captura ni el vision cone.")]
        [SerializeField] private Collider2D mainCollider;

        [Header("Collision")]
        [SerializeField] private LayerMask collisionMask;

        [Tooltip("Margen pequeño para no quedar pegado a paredes. Mantener entre 0.01 y 0.05 normalmente.")]
        [SerializeField] private float skinWidth = 0.025f;

        [Tooltip("Si true, intenta deslizarse por la pared en vez de quedarse completamente quieto.")]
        [SerializeField] private bool slideAlongWalls = true;

        [Range(0, 5)]
        [SerializeField] private int maxSlideIterations = 2;

        [Tooltip("Si true, ignora cualquier collider trigger encontrado por el cast.")]
        [SerializeField] private bool ignoreTriggers = true;

        [Tooltip("Si true, ignora colliders hijos de esta amenaza.")]
        [SerializeField] private bool ignoreOwnChildColliders = true;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;
        [SerializeField] private bool drawDebug = true;

        private readonly RaycastHit2D[] castHits = new RaycastHit2D[16];
        private ContactFilter2D contactFilter;

        public Rigidbody2D Rigidbody => rb;
        public Collider2D MainCollider => mainCollider;

        private void Reset()
        {
            rb = GetComponent<Rigidbody2D>();
            AutoFindMainCollider();
        }

        private void Awake()
        {
            if (rb == null)
                rb = GetComponent<Rigidbody2D>();

            if (mainCollider == null)
                AutoFindMainCollider();

            ConfigureRigidbody();
            RefreshContactFilter();
        }

        private void OnValidate()
        {
            skinWidth = Mathf.Clamp(skinWidth, 0.001f, 0.25f);
            maxSlideIterations = Mathf.Max(0, maxSlideIterations);

            RefreshContactFilter();
        }

        private void AutoFindMainCollider()
        {
            Collider2D[] colliders = GetComponentsInChildren<Collider2D>();

            for (int i = 0; i < colliders.Length; i++)
            {
                Collider2D candidate = colliders[i];

                if (candidate == null)
                    continue;

                if (candidate.isTrigger)
                    continue;

                mainCollider = candidate;
                return;
            }
        }

        private void ConfigureRigidbody()
        {
            if (rb == null)
                return;

            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        private void RefreshContactFilter()
        {
            contactFilter = new ContactFilter2D();
            contactFilter.useLayerMask = true;
            contactFilter.layerMask = collisionMask;
            contactFilter.useTriggers = !ignoreTriggers;
        }

        public Vector2 Move(Vector2 delta)
        {
            if (rb == null)
                return Vector2.zero;

            if (mainCollider == null)
            {
                if (debugLogs)
                    Debug.LogWarning("[ThreatCollisionMotor] Missing Main Collider. Assign BodyCollider here.", this);

                return Vector2.zero;
            }

            if (delta.sqrMagnitude <= 0.0000001f)
                return Vector2.zero;

            RefreshContactFilter();

            Vector2 remainingDelta = delta;
            Vector2 totalMoved = Vector2.zero;

            int iterations = slideAlongWalls ? Mathf.Max(1, maxSlideIterations + 1) : 1;

            for (int i = 0; i < iterations; i++)
            {
                if (remainingDelta.sqrMagnitude <= 0.0000001f)
                    break;

                Vector2 move = ResolveSingleMove(remainingDelta, out RaycastHit2D hit);

                if (move.sqrMagnitude > 0.0000001f)
                {
                    rb.MovePosition(rb.position + move);
                    totalMoved += move;
                }

                if (!slideAlongWalls)
                    break;

                if (hit.collider == null)
                    break;

                Vector2 leftover = remainingDelta - move;

                if (leftover.sqrMagnitude <= 0.0000001f)
                    break;

                Vector2 slideDirection = Vector2.Perpendicular(hit.normal);

                if (Vector2.Dot(slideDirection, leftover) < 0f)
                    slideDirection = -slideDirection;

                float slideAmount = Vector2.Dot(leftover, slideDirection.normalized);

                if (slideAmount <= 0.0001f)
                    break;

                remainingDelta = slideDirection.normalized * slideAmount;
            }

            return totalMoved;
        }

        private Vector2 ResolveSingleMove(Vector2 delta, out RaycastHit2D closestHit)
        {
            closestHit = default;

            float distance = delta.magnitude;

            if (distance <= 0.0001f)
                return Vector2.zero;

            Vector2 direction = delta / distance;

            int hitCount = mainCollider.Cast(
                direction,
                contactFilter,
                castHits,
                distance + skinWidth
            );

            float allowedDistance = distance;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = castHits[i];

                if (hit.collider == null)
                    continue;

                if (hit.collider == mainCollider)
                    continue;

                if (ignoreOwnChildColliders && hit.collider.transform.IsChildOf(transform))
                    continue;

                if (ignoreTriggers && hit.collider.isTrigger)
                    continue;

                if (!IsInCollisionMask(hit.collider.gameObject.layer))
                    continue;

                if (hit.distance <= 0f)
                    continue;

                float candidateDistance = Mathf.Max(0f, hit.distance - skinWidth);

                if (candidateDistance < allowedDistance)
                {
                    allowedDistance = candidateDistance;
                    closestHit = hit;
                }
            }

#if UNITY_EDITOR
            if (drawDebug && rb != null)
            {
                Color color = closestHit.collider != null ? Color.red : Color.green;
                Debug.DrawRay(rb.position, direction * distance, color);
            }
#endif

            if (debugLogs && closestHit.collider != null)
            {
                Debug.Log(
                    $"[ThreatCollisionMotor] Blocked by {closestHit.collider.name}. " +
                    $"Requested: {distance:0.000}, Allowed: {allowedDistance:0.000}, Hit distance: {closestHit.distance:0.000}",
                    closestHit.collider
                );
            }

            return direction * allowedDistance;
        }

        private bool IsInCollisionMask(int layer)
        {
            return (collisionMask.value & (1 << layer)) != 0;
        }

        private void OnDrawGizmosSelected()
        {
            if (mainCollider == null)
                return;

            Gizmos.color = Color.magenta;
            Gizmos.DrawWireCube(mainCollider.bounds.center, mainCollider.bounds.size);
        }
    }
}