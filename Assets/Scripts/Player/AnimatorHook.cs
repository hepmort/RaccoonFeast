using UnityEngine;

namespace RaccoonFeast
{
    public class AnimatorHook : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private Animator anim;

        [Header("Flip")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Transform flipRoot;

        [Tooltip("Si está activo, usa SpriteRenderer.flipX.")]
        [SerializeField] private bool useSpriteRendererFlip = true;

        [Tooltip("Si está activo, invierte la escala X del flipRoot.")]
        [SerializeField] private bool useScaleFlip = false;

        [Tooltip("Normalmente true si el sprite original mira hacia la derecha.")]
        [SerializeField] private bool spriteFacesRightByDefault = true;

        [SerializeField] private float horizontalDeadZone = 0.05f;

        [Header("Animator Parameters")]
        [SerializeField] private string isMovingParameter = "isMoving";

        [Header("Initial Facing")]
        [SerializeField] private bool overrideInitialFacing = false;
        [SerializeField] private bool startFacingLeft = false;

        private int isMovingHash;
        private bool hasIsMovingParameter;
        private bool facingLeft;

        public bool FacingLeft
        {
            get => facingLeft;
            set
            {
                facingLeft = value;
                ApplyFlip();
            }
        }

        private void Reset()
        {
            playerController = GetComponent<PlayerController>();
            anim = GetComponentInChildren<Animator>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            if (spriteRenderer != null)
                flipRoot = spriteRenderer.transform;
        }

        private void Awake()
        {
            if (playerController == null)
                playerController = GetComponent<PlayerController>();

            if (anim == null)
                anim = GetComponentInChildren<Animator>();

            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            if (flipRoot == null && spriteRenderer != null)
                flipRoot = spriteRenderer.transform;

            CacheAnimatorParameters();

            if (overrideInitialFacing)
                FacingLeft = startFacingLeft;
            else
                ApplyFlip();
        }

        private void Update()
        {
            if (playerController == null)
                return;

            UpdateFacing();
            UpdateAnimator();
        }

        private void CacheAnimatorParameters()
        {
            hasIsMovingParameter = false;
            isMovingHash = Animator.StringToHash(isMovingParameter);

            if (anim == null)
                return;

            AnimatorControllerParameter[] parameters = anim.parameters;

            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].nameHash == isMovingHash &&
                    parameters[i].type == AnimatorControllerParameterType.Bool)
                {
                    hasIsMovingParameter = true;
                    return;
                }
            }
        }

        private void UpdateAnimator()
        {
            if (anim == null)
                return;

            if (!hasIsMovingParameter)
                return;

            anim.SetBool(isMovingHash, playerController.IsMoving);
        }

        private void UpdateFacing()
        {
            Vector2 facingDirection = playerController.FacingDirection;

            if (facingDirection.x > horizontalDeadZone)
            {
                FacingLeft = false;
            }
            else if (facingDirection.x < -horizontalDeadZone)
            {
                FacingLeft = true;
            }
        }

        private void ApplyFlip()
        {
            if (useSpriteRendererFlip && spriteRenderer != null)
            {
                if (spriteFacesRightByDefault)
                    spriteRenderer.flipX = facingLeft;
                else
                    spriteRenderer.flipX = !facingLeft;
            }

            if (useScaleFlip && flipRoot != null)
            {
                Vector3 scale = flipRoot.localScale;
                float absX = Mathf.Abs(scale.x);

                bool shouldFlipX = spriteFacesRightByDefault ? facingLeft : !facingLeft;
                scale.x = shouldFlipX ? -absX : absX;

                flipRoot.localScale = scale;
            }
        }

        public void RefreshAnimatorCache()
        {
            CacheAnimatorParameters();
        }
    }
}