using UnityEngine;
using UnityEngine.Events;

namespace RaccoonFeast
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class Carryable : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Rigidbody2D rb;
        [SerializeField] private Collider2D[] colliders;

        [Header("Carry Settings")]
        [SerializeField] private bool disableCollidersWhileCarried = true;
        [SerializeField] private bool disableRigidbodyWhileCarried = true;

        [Header("Events")]
        public UnityEvent OnPickedUp;
        public UnityEvent OnDropped;

        private Transform originalParent;
        private PlayerInteractor carriedBy;

        private RigidbodyType2D originalBodyType;
        private float originalGravityScale;
        private bool originalSimulated;

        public bool IsCarried => carriedBy != null;
        public PlayerInteractor CarriedBy => carriedBy;

        private void Reset()
        {
            rb = GetComponent<Rigidbody2D>();
            colliders = GetComponentsInChildren<Collider2D>();
        }

        private void Awake()
        {
            if (rb == null)
                rb = GetComponent<Rigidbody2D>();

            if (colliders == null || colliders.Length == 0)
                colliders = GetComponentsInChildren<Collider2D>();

            originalBodyType = rb.bodyType;
            originalGravityScale = rb.gravityScale;
            originalSimulated = rb.simulated;
        }

        public bool CanBePickedUp()
        {
            return !IsCarried && gameObject.activeInHierarchy;
        }

        public bool TryPickUp(PlayerInteractor carrier, Transform carryPoint)
        {
            if (carrier == null)
                return false;

            if (carryPoint == null)
                return false;

            if (!CanBePickedUp())
                return false;

            PickUp(carrier, carryPoint);
            return true;
        }

        private void PickUp(PlayerInteractor carrier, Transform carryPoint)
        {
            carriedBy = carrier;
            originalParent = transform.parent;

            StopRigidbody();

            if (disableRigidbodyWhileCarried)
                rb.simulated = false;

            SetCollidersEnabled(!disableCollidersWhileCarried);

            transform.SetParent(carryPoint);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            OnPickedUp?.Invoke();
        }

        public void Drop(Vector2 worldPosition, Vector2 impulse)
        {
            if (!IsCarried)
                return;

            carriedBy = null;

            transform.SetParent(originalParent);
            transform.position = worldPosition;
            transform.rotation = Quaternion.identity;

            rb.bodyType = originalBodyType;
            rb.gravityScale = originalGravityScale;
            rb.simulated = originalSimulated;

            SetCollidersEnabled(true);
            StopRigidbody();

            if (impulse.sqrMagnitude > 0.001f)
                rb.AddForce(impulse, ForceMode2D.Impulse);

            OnDropped?.Invoke();
        }

        private void SetCollidersEnabled(bool value)
        {
            if (colliders == null)
                return;

            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                    colliders[i].enabled = value;
            }
        }

        private void StopRigidbody()
        {
            if (rb == null)
                return;

#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector2.zero;
#else
            rb.velocity = Vector2.zero;
#endif
            rb.angularVelocity = 0f;
        }
    }
}