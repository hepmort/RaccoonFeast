using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RaccoonFeast
{
    [RequireComponent(typeof(PlayerInput))]
    public class PlayerInputReader : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerInput playerInput;

        [Header("Action Names")]
        [SerializeField] private string moveActionName = "Move";
        [SerializeField] private string interactActionName = "Interact";
        [SerializeField] private string dropActionName = "Drop";
        [SerializeField] private string throwActionName = "Throw";
        [SerializeField] private string dashActionName = "Dash";
        [SerializeField] private string emoteActionName = "Emote";
        [SerializeField] private string pauseActionName = "Pause";

        private InputAction moveAction;
        private InputAction interactAction;
        private InputAction dropAction;
        private InputAction throwAction;
        private InputAction dashAction;
        private InputAction emoteAction;
        private InputAction pauseAction;

        public Vector2 MoveInput { get; private set; }

        public bool InteractHeld => interactAction != null && interactAction.IsPressed();
        public bool DropHeld => dropAction != null && dropAction.IsPressed();
        public bool ThrowHeld => throwAction != null && throwAction.IsPressed();
        public bool DashHeld => dashAction != null && dashAction.IsPressed();

        public int PlayerIndex => playerInput != null ? playerInput.playerIndex : -1;
        public PlayerInput PlayerInput => playerInput;

        public event Action OnInteractPressed;
        public event Action OnInteractReleased;

        public event Action OnDropPressed;
        public event Action OnThrowPressed;

        public event Action OnDashPressed;
        public event Action OnDashReleased;

        public event Action OnEmotePressed;
        public event Action OnPausePressed;

        private void Reset()
        {
            playerInput = GetComponent<PlayerInput>();
        }

        private void Awake()
        {
            if (playerInput == null)
                playerInput = GetComponent<PlayerInput>();

            CacheActions();
        }

        private void OnEnable()
        {
            SubscribeActions();
        }

        private void OnDisable()
        {
            UnsubscribeActions();
            MoveInput = Vector2.zero;
        }

        private void CacheActions()
        {
            if (playerInput == null || playerInput.actions == null)
            {
                Debug.LogError($"[{nameof(PlayerInputReader)}] Missing PlayerInput or Input Actions.", this);
                return;
            }

            moveAction = FindAction(moveActionName);
            interactAction = FindAction(interactActionName);
            dropAction = FindAction(dropActionName);
            throwAction = FindAction(throwActionName);
            dashAction = FindAction(dashActionName);
            emoteAction = FindAction(emoteActionName);
            pauseAction = FindAction(pauseActionName);
        }

        private InputAction FindAction(string actionName)
        {
            InputAction action = playerInput.actions.FindAction(actionName, false);

            if (action == null)
                Debug.LogError($"[{nameof(PlayerInputReader)}] Action not found: {actionName}", this);

            return action;
        }

        private void SubscribeActions()
        {
            if (moveAction != null)
            {
                moveAction.performed += HandleMovePerformed;
                moveAction.canceled += HandleMoveCanceled;
            }

            if (interactAction != null)
            {
                interactAction.performed += HandleInteractPerformed;
                interactAction.canceled += HandleInteractCanceled;
            }

            if (dropAction != null)
                dropAction.performed += HandleDropPerformed;

            if (throwAction != null)
                throwAction.performed += HandleThrowPerformed;

            if (dashAction != null)
            {
                dashAction.performed += HandleDashPerformed;
                dashAction.canceled += HandleDashCanceled;
            }

            if (emoteAction != null)
                emoteAction.performed += HandleEmotePerformed;

            if (pauseAction != null)
                pauseAction.performed += HandlePausePerformed;
        }

        private void UnsubscribeActions()
        {
            if (moveAction != null)
            {
                moveAction.performed -= HandleMovePerformed;
                moveAction.canceled -= HandleMoveCanceled;
            }

            if (interactAction != null)
            {
                interactAction.performed -= HandleInteractPerformed;
                interactAction.canceled -= HandleInteractCanceled;
            }

            if (dropAction != null)
                dropAction.performed -= HandleDropPerformed;

            if (throwAction != null)
                throwAction.performed -= HandleThrowPerformed;

            if (dashAction != null)
            {
                dashAction.performed -= HandleDashPerformed;
                dashAction.canceled -= HandleDashCanceled;
            }

            if (emoteAction != null)
                emoteAction.performed -= HandleEmotePerformed;

            if (pauseAction != null)
                pauseAction.performed -= HandlePausePerformed;
        }

        private void HandleMovePerformed(InputAction.CallbackContext context)
        {
            MoveInput = context.ReadValue<Vector2>();

            if (MoveInput.sqrMagnitude > 1f)
                MoveInput = MoveInput.normalized;
        }

        private void HandleMoveCanceled(InputAction.CallbackContext context)
        {
            MoveInput = Vector2.zero;
        }

        private void HandleInteractPerformed(InputAction.CallbackContext context)
        {
            OnInteractPressed?.Invoke();
        }

        private void HandleInteractCanceled(InputAction.CallbackContext context)
        {
            OnInteractReleased?.Invoke();
        }

        private void HandleDropPerformed(InputAction.CallbackContext context)
        {
            OnDropPressed?.Invoke();
        }

        private void HandleThrowPerformed(InputAction.CallbackContext context)
        {
            OnThrowPressed?.Invoke();
        }

        private void HandleDashPerformed(InputAction.CallbackContext context)
        {
            OnDashPressed?.Invoke();
        }

        private void HandleDashCanceled(InputAction.CallbackContext context)
        {
            OnDashReleased?.Invoke();
        }

        private void HandleEmotePerformed(InputAction.CallbackContext context)
        {
            OnEmotePressed?.Invoke();
        }

        private void HandlePausePerformed(InputAction.CallbackContext context)
        {
            OnPausePressed?.Invoke();
        }
    }
}