using UnityEngine;

namespace RaccoonFeast
{
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    public class ThreatVisionCone : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform eyePoint;

        [Header("Vision Shape")]
        [Range(1f, 360f)]
        [SerializeField] private float viewAngle = 70f;

        [SerializeField] private float viewDistance = 6f;

        [Tooltip("More rays = smoother cone.")]
        [Min(3)]
        [SerializeField] private int rayCount = 60;

        [Header("Detection")]
        [Tooltip("Layers that block vision. Put walls/obstacles here.")]
        [SerializeField] private LayerMask visionBlockLayer;

        [Tooltip("If true, checks several points from the player's collider bounds instead of only the pivot.")]
        [SerializeField] private bool usePlayerBoundsSamples = true;

        [Tooltip("Small distance removed from detection only. Visual cone keeps full size.")]
        [Min(0f)]
        [SerializeField] private float detectionDistanceMargin = 0.05f;

        [Tooltip("Small angle removed from both side edges for detection only. Visual cone keeps full size.")]
        [Min(0f)]
        [SerializeField] private float detectionAngleMargin = 1.5f;

        [Header("Direction")]
        [Tooltip("If true, the cone points backwards.")]
        [SerializeField] private bool flipX;

        [Header("Runtime")]
        [SerializeField] private bool updateMeshWhileActive = true;

        [Header("Debug")]
        [SerializeField] private bool drawDebugLineToVisiblePlayer = true;

        private Mesh mesh;
        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;

        private Vector3[] vertices;
        private Vector2[] uvs;
        private Color[] colors;
        private int[] triangles;
        private int cachedRayCount = -1;

        private bool isActive;

        public bool IsActive => isActive;

        private void Reset()
        {
            eyePoint = transform;
            meshFilter = GetComponent<MeshFilter>();
            meshRenderer = GetComponent<MeshRenderer>();
        }

        private void Awake()
        {
            Setup();
            SetVisionActive(false);
        }

        private void OnEnable()
        {
            Setup();

            if (isActive)
                UpdateVisionMesh();
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying)
                return;

            if (!isActive)
                return;

            if (updateMeshWhileActive)
                UpdateVisionMesh();
        }

        private void OnValidate()
        {
            viewDistance = Mathf.Max(0.01f, viewDistance);
            rayCount = Mathf.Max(3, rayCount);
            detectionDistanceMargin = Mathf.Max(0f, detectionDistanceMargin);
            detectionAngleMargin = Mathf.Max(0f, detectionAngleMargin);

            Setup();
            InvalidateArrays();

            if (!Application.isPlaying)
                UpdateVisionMesh();
        }

        private void Setup()
        {
            if (eyePoint == null)
                eyePoint = transform;

            if (meshFilter == null)
                meshFilter = GetComponent<MeshFilter>();

            if (meshRenderer == null)
                meshRenderer = GetComponent<MeshRenderer>();

            if (meshFilter == null)
                return;

            if (meshFilter.sharedMesh == null)
            {
                mesh = new Mesh();
                mesh.name = "Threat Vision Cone Mesh";
                mesh.hideFlags = HideFlags.DontSave;
                meshFilter.sharedMesh = mesh;
            }
            else
            {
                mesh = meshFilter.sharedMesh;
            }
        }

        public void SetVisionActive(bool active)
        {
            isActive = active;

            if (meshRenderer == null)
                meshRenderer = GetComponent<MeshRenderer>();

            if (meshRenderer != null)
                meshRenderer.enabled = active;

            if (active)
                UpdateVisionMesh();
            else if (mesh != null)
                mesh.Clear();
        }

        public PlayerController FindClosestVisiblePlayer()
        {
            PlayerController[] players = FindObjectsOfType<PlayerController>();

            PlayerController closest = null;
            float closestDistanceSqr = float.MaxValue;

            for (int i = 0; i < players.Length; i++)
            {
                PlayerController player = players[i];

                if (player == null)
                    continue;

                PlayerHideController hideController = player.GetComponent<PlayerHideController>();

                if (hideController != null && hideController.IsHidden)
                    continue;

                if (!CanSeePlayer(player))
                    continue;

                float distanceSqr = ((Vector2)player.transform.position - (Vector2)eyePoint.position).sqrMagnitude;

                if (distanceSqr < closestDistanceSqr)
                {
                    closestDistanceSqr = distanceSqr;
                    closest = player;
                }
            }

            return closest;
        }

        public bool CanSeePlayer(PlayerController player)
        {
            if (!isActive)
                return false;

            if (player == null || eyePoint == null)
                return false;

            if (!usePlayerBoundsSamples)
                return IsPointInsideConeAndVisible(player.transform.position);

            Collider2D[] colliders = player.GetComponentsInChildren<Collider2D>();

            if (colliders == null || colliders.Length == 0)
                return IsPointInsideConeAndVisible(player.transform.position);

            for (int i = 0; i < colliders.Length; i++)
            {
                Collider2D col = colliders[i];

                if (col == null || !col.enabled)
                    continue;

                Bounds b = col.bounds;

                Vector2 center = b.center;
                Vector2 top = new Vector2(b.center.x, b.max.y);
                Vector2 bottom = new Vector2(b.center.x, b.min.y);
                Vector2 left = new Vector2(b.min.x, b.center.y);
                Vector2 right = new Vector2(b.max.x, b.center.y);

                if (IsPointInsideConeAndVisible(center)) return true;
                if (IsPointInsideConeAndVisible(top)) return true;
                if (IsPointInsideConeAndVisible(bottom)) return true;
                if (IsPointInsideConeAndVisible(left)) return true;
                if (IsPointInsideConeAndVisible(right)) return true;
            }

            return false;
        }

        private bool IsPointInsideConeAndVisible(Vector2 targetPoint)
        {
            if (!IsPointInsideCone(targetPoint))
                return false;

            return HasLineOfSight(targetPoint);
        }

        private bool IsPointInsideCone(Vector2 targetPoint)
        {
            if (eyePoint == null)
                return false;

            Vector2 origin = eyePoint.position;
            Vector2 toTarget = targetPoint - origin;

            float distance = toTarget.magnitude;
            float effectiveDistance = Mathf.Max(0.01f, viewDistance - detectionDistanceMargin);

            if (distance > effectiveDistance)
                return false;

            if (distance <= 0.001f)
                return true;

            float halfAngle = viewAngle * 0.5f;
            float effectiveHalfAngle = Mathf.Max(0f, halfAngle - detectionAngleMargin);

            Vector2 forward = GetDirectionFromAngle(0f);
            float angleToTarget = Vector2.Angle(forward, toTarget.normalized);

            return angleToTarget <= effectiveHalfAngle;
        }

        private bool HasLineOfSight(Vector2 targetPoint)
        {
            if (eyePoint == null)
                return false;

            Vector2 origin = eyePoint.position;
            RaycastHit2D hit = Physics2D.Linecast(origin, targetPoint, visionBlockLayer);

            return hit.collider == null;
        }

        public void UpdateVisionMesh()
        {
            if (mesh == null || meshFilter == null || eyePoint == null)
                Setup();

            if (mesh == null || meshFilter == null || eyePoint == null)
                return;

            EnsureArrays();

            vertices[0] = meshFilter.transform.InverseTransformPoint(eyePoint.position);
            uvs[0] = new Vector2(0f, 0.5f);
            colors[0] = Color.white;

            float startAngle = -viewAngle * 0.5f;
            float angleStep = viewAngle / rayCount;

            for (int i = 0; i <= rayCount; i++)
            {
                float angle = startAngle + angleStep * i;
                Vector2 direction = GetDirectionFromAngle(angle);

                RaycastHit2D hit = Physics2D.Raycast(
                    eyePoint.position,
                    direction,
                    viewDistance,
                    visionBlockLayer
                );

                Vector3 worldPoint = hit.collider != null
                    ? hit.point
                    : (Vector2)eyePoint.position + direction * viewDistance;

                int vertexIndex = i + 1;

                vertices[vertexIndex] = meshFilter.transform.InverseTransformPoint(worldPoint);
                uvs[vertexIndex] = new Vector2(1f, (float)i / rayCount);
                colors[vertexIndex] = Color.white;
            }

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }

        private void EnsureArrays()
        {
            if (cachedRayCount == rayCount &&
                vertices != null &&
                uvs != null &&
                colors != null &&
                triangles != null)
            {
                return;
            }

            cachedRayCount = rayCount;

            int vertexCount = rayCount + 2;

            vertices = new Vector3[vertexCount];
            uvs = new Vector2[vertexCount];
            colors = new Color[vertexCount];
            triangles = new int[rayCount * 6];

            for (int i = 0; i < rayCount; i++)
            {
                int triangleIndex = i * 6;

                triangles[triangleIndex] = 0;
                triangles[triangleIndex + 1] = i + 1;
                triangles[triangleIndex + 2] = i + 2;

                triangles[triangleIndex + 3] = 0;
                triangles[triangleIndex + 4] = i + 2;
                triangles[triangleIndex + 5] = i + 1;
            }
        }

        private void InvalidateArrays()
        {
            cachedRayCount = -1;
            vertices = null;
            uvs = null;
            colors = null;
            triangles = null;
        }

        private Vector2 GetDirectionFromAngle(float localAngle)
        {
            float directionOffset = flipX ? 180f : 0f;
            float finalAngle = eyePoint.eulerAngles.z + directionOffset + localAngle;
            float radians = finalAngle * Mathf.Deg2Rad;

            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        private void OnDrawGizmosSelected()
        {
            if (eyePoint == null)
                return;

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(eyePoint.position, 0.12f);

            Vector2 leftDirection = GetDirectionFromAngle(-viewAngle * 0.5f);
            Vector2 rightDirection = GetDirectionFromAngle(viewAngle * 0.5f);

            Gizmos.DrawLine(
                eyePoint.position,
                (Vector2)eyePoint.position + leftDirection * viewDistance
            );

            Gizmos.DrawLine(
                eyePoint.position,
                (Vector2)eyePoint.position + rightDirection * viewDistance
            );

            if (!Application.isPlaying || !isActive || !drawDebugLineToVisiblePlayer)
                return;

            PlayerController visiblePlayer = FindClosestVisiblePlayer();

            if (visiblePlayer == null)
                return;

            Gizmos.color = Color.red;
            Gizmos.DrawLine(eyePoint.position, visiblePlayer.transform.position);
        }
    }
}