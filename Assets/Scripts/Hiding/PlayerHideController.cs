using UnityEngine;

namespace RaccoonFeast
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerHideController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerInteractor playerInteractor;

        [Header("Detection")]
        [SerializeField] private LayerMask hideSpotMask;
        [SerializeField] private float hideSearchRadius = 0.85f;
        [SerializeField] private Transform hideSearchOrigin;

        [Header("Visual")]
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private bool hideVisualWhileHidden = true;

        [Header("Collider")]
        [SerializeField] private Collider2D[] playerColliders;
        [SerializeField] private bool disableCollidersWhileHidden = false;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = true;
        [SerializeField] private bool drawSearchRadius = true;

        private HideSpot currentHideSpot;
        private bool isHidden;

        public bool IsHidden => isHidden;
        public HideSpot CurrentHideSpot => currentHideSpot;

        private void Reset()
        {
            playerController = GetComponent<PlayerController>();
            playerInteractor = GetComponent<PlayerInteractor>();
            playerColliders = GetComponentsInChildren<Collider2D>();

            if (hideSearchOrigin == null)
                hideSearchOrigin = transform;
        }

        private void Awake()
        {
            if (playerController == null)
                playerController = GetComponent<PlayerController>();

            if (playerInteractor == null)
                playerInteractor = GetComponent<PlayerInteractor>();

            if (hideSearchOrigin == null)
                hideSearchOrigin = transform;

            if (playerColliders == null || playerColliders.Length == 0)
                playerColliders = GetComponentsInChildren<Collider2D>();
        }

        public bool TryEnterNearestHideSpot()
        {
            if (isHidden)
                return false;

            HideSpot hideSpot = FindNearestHideSpot();

            if (hideSpot == null)
            {
                if (debugLogs)
                    Debug.Log("[PlayerHideController] No HideSpot nearby.", this);

                return false;
            }

            return TryEnterHideSpot(hideSpot);
        }

        public bool TryEnterHideSpot(HideSpot hideSpot)
        {
            if (hideSpot == null)
                return false;

            if (isHidden)
                return false;

            if (playerInteractor != null && playerInteractor.IsCarrying)
            {
                if (debugLogs)
                    Debug.Log("[PlayerHideController] Cannot hide while carrying loot.", this);

                return false;
            }

            if (!hideSpot.TryEnter(this))
                return false;

            currentHideSpot = hideSpot;
            isHidden = true;

            if (playerController != null)
            {
                playerController.StopMovement();
                playerController.SetCanMove(false);
                playerController.Teleport(hideSpot.GetHidePosition());
            }
            else
            {
                transform.position = hideSpot.GetHidePosition();
            }

            SetVisualHidden(true);
            SetCollidersHidden(true);

            if (debugLogs)
                Debug.Log($"[PlayerHideController] Hidden in {hideSpot.name}", this);

            return true;
        }

        public void ExitHideSpot()
        {
            if (!isHidden)
                return;

            HideSpot oldHideSpot = currentHideSpot;

            Vector2 exitPosition = oldHideSpot != null
                ? oldHideSpot.GetExitPosition(this)
                : (Vector2)transform.position + Vector2.down * 0.75f;

            if (oldHideSpot != null)
                oldHideSpot.Exit(this);

            currentHideSpot = null;
            isHidden = false;

            SetCollidersHidden(false);
            SetVisualHidden(false);

            if (playerController != null)
            {
                playerController.Teleport(exitPosition);

                bool roundAllowsMovement = RoundManager.Instance == null || RoundManager.Instance.IsPlaying;
                playerController.SetCanMove(roundAllowsMovement);
            }
            else
            {
                transform.position = exitPosition;
            }

            if (debugLogs)
                Debug.Log("[PlayerHideController] Exited hide spot.", this);
        }

        public bool HasHideSpotNearby()
        {
            return FindNearestHideSpot() != null;
        }

        public HideSpot GetNearestHideSpot()
        {
            return FindNearestHideSpot();
        }

        private HideSpot FindNearestHideSpot()
        {
            Vector2 origin = hideSearchOrigin != null ? hideSearchOrigin.position : transform.position;
            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, hideSearchRadius, hideSpotMask);

            HideSpot nearest = null;
            float nearestDistanceSqr = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];

                if (hit == null)
                    continue;

                HideSpot hideSpot = hit.GetComponentInParent<HideSpot>();

                if (hideSpot == null)
                    continue;

                if (!hideSpot.CanHide(this))
                    continue;

                float distanceSqr = ((Vector2)hideSpot.transform.position - origin).sqrMagnitude;

                if (distanceSqr < nearestDistanceSqr)
                {
                    nearestDistanceSqr = distanceSqr;
                    nearest = hideSpot;
                }
            }

            return nearest;
        }

        private void SetVisualHidden(bool hidden)
        {
            if (!hideVisualWhileHidden)
                return;

            if (visualRoot != null)
                visualRoot.SetActive(!hidden);
        }

        private void SetCollidersHidden(bool hidden)
        {
            if (!disableCollidersWhileHidden)
                return;

            if (playerColliders == null)
                return;

            for (int i = 0; i < playerColliders.Length; i++)
            {
                if (playerColliders[i] != null)
                    playerColliders[i].enabled = !hidden;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawSearchRadius)
                return;

            Vector3 origin = hideSearchOrigin != null ? hideSearchOrigin.position : transform.position;

            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(origin, hideSearchRadius);
        }
    }
}