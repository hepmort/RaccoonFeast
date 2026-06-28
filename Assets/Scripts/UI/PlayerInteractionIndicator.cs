using UnityEngine;

namespace RaccoonFeast
{
    public class PlayerInteractionIndicator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private PlayerHideController hideController;

        [Header("Indicator Root")]
        [SerializeField] private GameObject root;

        [Header("Icons")]
        [SerializeField] private GameObject pickupIcon;
        [SerializeField] private GameObject dropIcon;
        [SerializeField] private GameObject hideIcon;
        [SerializeField] private GameObject exitHideIcon;

        [Header("Behaviour")]
        [SerializeField] private bool hideWhenRoundIsNotPlaying = true;

        private void Reset()
        {
            interactor = GetComponentInParent<PlayerInteractor>();
            hideController = GetComponentInParent<PlayerHideController>();
        }

        private void Awake()
        {
            if (interactor == null)
                interactor = GetComponentInParent<PlayerInteractor>();

            if (hideController == null)
                hideController = GetComponentInParent<PlayerHideController>();
        }

        private void LateUpdate()
        {
            Refresh();
        }

        private void Refresh()
        {
            if (hideWhenRoundIsNotPlaying && RoundManager.Instance != null && !RoundManager.Instance.IsPlaying)
            {
                SetAll(false);
                return;
            }

            bool showExitHide = hideController != null && hideController.IsHidden;
            bool showDrop = !showExitHide && interactor != null && interactor.IsCarrying;
            bool showHide = !showExitHide && !showDrop && hideController != null && hideController.HasHideSpotNearby();
            bool showPickup = !showExitHide && !showDrop && !showHide && interactor != null && interactor.HasCarryableNearby();

            bool any = showExitHide || showDrop || showHide || showPickup;

            if (root != null)
                root.SetActive(any);

            SetIcon(pickupIcon, showPickup);
            SetIcon(dropIcon, showDrop);
            SetIcon(hideIcon, showHide);
            SetIcon(exitHideIcon, showExitHide);
        }

        private void SetAll(bool value)
        {
            if (root != null)
                root.SetActive(value);

            SetIcon(pickupIcon, value);
            SetIcon(dropIcon, false);
            SetIcon(hideIcon, false);
            SetIcon(exitHideIcon, false);
        }

        private void SetIcon(GameObject icon, bool value)
        {
            if (icon != null)
                icon.SetActive(value);
        }
    }
}