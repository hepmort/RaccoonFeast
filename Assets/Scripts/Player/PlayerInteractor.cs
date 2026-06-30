using UnityEngine;

namespace RaccoonFeast
{
    [RequireComponent(typeof(PlayerInputReader))]
    [RequireComponent(typeof(PlayerController))]
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerStats playerStats;
        [SerializeField] private PlayerHideController hideController;
        [SerializeField] private Transform carryPoint;

        [Header("Interaction")]
        [SerializeField] private LayerMask carryableMask;
        [SerializeField] private float interactionRadius = 0.8f;
        [SerializeField] private Transform interactionOrigin;

        [Header("Drop")]
        [SerializeField] private float dropForwardDistance = 0.45f;
        [SerializeField] private float dropImpulse = 0.75f;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;
        [SerializeField] private bool drawInteractionRadius = true;

        private Carryable carriedObject;

        public Carryable CarriedObject => carriedObject;
        public bool IsCarrying => carriedObject != null;
        public Transform CarryPoint => carryPoint;
        public PlayerStats PlayerStats => playerStats;

        private void Reset()
        {
            inputReader = GetComponent<PlayerInputReader>();
            playerController = GetComponent<PlayerController>();
            playerStats = GetComponent<PlayerStats>();
            hideController = GetComponent<PlayerHideController>();

            if (interactionOrigin == null)
                interactionOrigin = transform;
        }

        private void Awake()
        {
            if (inputReader == null)
                inputReader = GetComponent<PlayerInputReader>();

            if (playerController == null)
                playerController = GetComponent<PlayerController>();

            if (playerStats == null)
                playerStats = GetComponent<PlayerStats>();

            if (hideController == null)
                hideController = GetComponent<PlayerHideController>();

            if (interactionOrigin == null)
                interactionOrigin = transform;

            if (carryPoint == null)
                Debug.LogWarning("[PlayerInteractor] CarryPoint is missing.", this);

            if (carryableMask.value == 0)
                Debug.LogWarning("[PlayerInteractor] Carryable Mask is empty. Select the Loot layer.", this);
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.OnInteractPressed += HandleInteractPressed;
                inputReader.OnDropPressed += HandleDropPressed;
            }
            else
            {
                Debug.LogError("[PlayerInteractor] Missing PlayerInputReader.", this);
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.OnInteractPressed -= HandleInteractPressed;
                inputReader.OnDropPressed -= HandleDropPressed;
            }
        }

        private void HandleInteractPressed()
        {
            if (debugLogs)
                Debug.Log("[PlayerInteractor] Interact pressed.", this);

            if (hideController != null && hideController.IsHidden)
            {
                hideController.ExitHideSpot();
                return;
            }

            if (IsCarrying)
            {
                DropCarriedObject();
                return;
            }

            if (hideController != null && hideController.TryEnterNearestHideSpot())
                return;

            bool pickedUp = TryPickUpNearestCarryable();

            if (!pickedUp && playerStats != null)
                playerStats.RegisterEmptyInteract();
        }

        private void HandleDropPressed()
        {
            if (debugLogs)
                Debug.Log("[PlayerInteractor] Drop pressed.", this);

            if (hideController != null && hideController.IsHidden)
                return;

            if (IsCarrying)
                DropCarriedObject();
        }

        private bool TryPickUpNearestCarryable()
        {
            if (carryPoint == null)
            {
                Debug.LogWarning("[PlayerInteractor] Cannot pick up. CarryPoint is missing.", this);
                return false;
            }

            Carryable nearest = FindNearestCarryable();

            if (nearest == null)
            {
                if (debugLogs)
                    Debug.Log("[PlayerInteractor] No Carryable found nearby.", this);

                return false;
            }

            if (debugLogs)
                Debug.Log($"[PlayerInteractor] Trying to pick up: {nearest.name}", nearest);

            if (nearest.TryPickUp(this, carryPoint))
            {
                carriedObject = nearest;

                if (playerStats != null)
                    playerStats.RegisterPickup(nearest);

                if (debugLogs)
                    Debug.Log($"[PlayerInteractor] Picked up: {nearest.name}", nearest);

                return true;
            }

            if (debugLogs)
                Debug.Log($"[PlayerInteractor] Failed to pick up: {nearest.name}", nearest);

            return false;
        }

        public bool HasCarryableNearby()
        {
            return FindNearestCarryable() != null;
        }

        public Carryable GetNearestCarryable()
        {
            return FindNearestCarryable();
        }

        private Carryable FindNearestCarryable()
        {
            Vector2 origin = GetInteractionOrigin();
            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, interactionRadius, carryableMask);

            Carryable nearest = null;
            float nearestDistanceSqr = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];

                if (hit == null)
                    continue;

                Carryable carryable = hit.GetComponentInParent<Carryable>();

                if (carryable == null)
                    continue;

                if (!carryable.CanBePickedUp())
                    continue;

                float distanceSqr = ((Vector2)carryable.transform.position - origin).sqrMagnitude;

                if (distanceSqr < nearestDistanceSqr)
                {
                    nearestDistanceSqr = distanceSqr;
                    nearest = carryable;
                }
            }

            return nearest;
        }

        public void DropCarriedObject()
        {
            if (carriedObject == null)
                return;

            Vector2 facing = playerController != null ? playerController.FacingDirection : Vector2.down;

            if (facing.sqrMagnitude < 0.01f)
                facing = Vector2.down;

            Vector2 dropPosition = (Vector2)transform.position + facing.normalized * dropForwardDistance;
            Vector2 impulse = facing.normalized * dropImpulse;

            Carryable objectToDrop = carriedObject;
            carriedObject = null;

            objectToDrop.Drop(dropPosition, impulse);

            LootItem lootItem = objectToDrop.GetComponent<LootItem>();

            if (lootItem != null && NoiseManager.Instance != null)
                NoiseManager.Instance.AddNoise(lootItem.NoiseOnDrop, dropPosition, playerStats);

            if (playerStats != null)
                playerStats.RegisterDrop(objectToDrop);

            if (debugLogs)
                Debug.Log($"[PlayerInteractor] Dropped: {objectToDrop.name}", objectToDrop);
        }

        public bool TryDepositCarriedObject(out Carryable carryable, out LootItem lootItem)
        {
            carryable = null;
            lootItem = null;

            if (hideController != null && hideController.IsHidden)
                return false;

            if (carriedObject == null)
                return false;

            carryable = carriedObject;
            lootItem = carriedObject.GetComponent<LootItem>();

            carriedObject = null;

            return true;
        }



        private Vector2 GetInteractionOrigin()
        {
            if (interactionOrigin != null)
                return interactionOrigin.position;

            return transform.position;
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawInteractionRadius)
                return;

            Vector3 origin = interactionOrigin != null ? interactionOrigin.position : transform.position;

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(origin, interactionRadius);

            if (carryPoint != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(carryPoint.position, 0.12f);
            }
        }
    }
}