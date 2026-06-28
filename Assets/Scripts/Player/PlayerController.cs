using UnityEngine;

namespace RaccoonFeast
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(PlayerInputReader))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Rigidbody2D rb;
        [SerializeField] private PlayerInputReader inputReader;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 4.25f;
        [SerializeField] private float acceleration = 45f;
        [SerializeField] private float deceleration = 65f;

        [Header("Control")]
        [SerializeField] private bool canMove = true;

        [Header("Debug")]
        [SerializeField] private bool drawFacingGizmo = true;

        private Vector2 currentVelocity;
        private Vector2 facingDirection = Vector2.down;
        private Vector2 lastMoveInput;

        public Vector2 CurrentVelocity => currentVelocity;
        public Vector2 FacingDirection => facingDirection;
        public Vector2 LastMoveInput => lastMoveInput;

        public float MoveSpeed => moveSpeed;
        public bool CanMove => canMove;
        public bool IsMoving => currentVelocity.sqrMagnitude > 0.01f;

        public float MoveSpeed01
        {
            get
            {
                if (moveSpeed <= 0f)
                    return 0f;

                return Mathf.Clamp01(currentVelocity.magnitude / moveSpeed);
            }
        }

        private void Reset()
        {
            rb = GetComponent<Rigidbody2D>();
            inputReader = GetComponent<PlayerInputReader>();
        }

        private void Awake()
        {
            if (rb == null)
                rb = GetComponent<Rigidbody2D>();

            if (inputReader == null)
                inputReader = GetComponent<PlayerInputReader>();

            ConfigureRigidbody();
        }

        private void OnDisable()
        {
            StopMovement();
        }

        private void ConfigureRigidbody()
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        private void FixedUpdate()
        {
            Vector2 moveInput = GetMoveInput();

            if (moveInput.sqrMagnitude > 0.01f)
            {
                lastMoveInput = moveInput;
                facingDirection = moveInput.normalized;
            }

            Vector2 targetVelocity = moveInput * moveSpeed;
            float rate = moveInput.sqrMagnitude > 0.01f ? acceleration : deceleration;

            currentVelocity = Vector2.MoveTowards(
                currentVelocity,
                targetVelocity,
                rate * Time.fixedDeltaTime
            );

            Vector2 nextPosition = rb.position + currentVelocity * Time.fixedDeltaTime;
            rb.MovePosition(nextPosition);
        }

        private Vector2 GetMoveInput()
        {
            if (!canMove)
                return Vector2.zero;

            if (inputReader == null)
                return Vector2.zero;

            Vector2 input = inputReader.MoveInput;

            if (input.sqrMagnitude > 1f)
                input.Normalize();

            return input;
        }

        public void SetCanMove(bool value)
        {
            canMove = value;

            if (!canMove)
                StopMovement();
        }

        public void StopMovement()
        {
            currentVelocity = Vector2.zero;

            if (rb != null)
                rb.linearVelocity = Vector2.zero;
        }

        public void Teleport(Vector2 position)
        {
            if (rb != null)
            {
                rb.position = position;
                rb.linearVelocity = Vector2.zero;
            }

            transform.position = new Vector3(position.x, position.y, transform.position.z);
            currentVelocity = Vector2.zero;
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawFacingGizmo)
                return;

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, transform.position + (Vector3)facingDirection);
        }
    }
}