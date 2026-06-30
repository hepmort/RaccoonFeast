using System.Collections.Generic;
using UnityEngine;

namespace RaccoonFeast
{
    [RequireComponent(typeof(ThreatCollisionMotor))]
    public class ThreatPathAgent2D : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ThreatCollisionMotor collisionMotor;
        [SerializeField] private Rigidbody2D rb;

        [Header("Collision")]
        [Tooltip("Capas que bloquean la ruta. Normalmente paredes, muebles, obstáculos sólidos.")]
        [SerializeField] private LayerMask obstacleMask;

        [Tooltip("Radio aproximado del cuerpo de la amenaza para validar celdas libres.")]
        [SerializeField] private float bodyRadius = 0.25f;

        [Header("Grid")]
        [SerializeField] private float cellSize = 0.5f;
        [SerializeField] private int maxSearchCells = 30;
        [SerializeField] private bool allowDiagonalMovement = true;
        [SerializeField] private bool preventCornerCutting = true;

        [Header("Path Recalculation")]
        [SerializeField] private float repathInterval = 0.25f;
        [SerializeField] private float targetMoveRepathDistance = 0.35f;
        [SerializeField] private float stuckRepathTime = 0.35f;
        [SerializeField] private float stuckMoveThreshold = 0.01f;

        [Header("Waypoint")]
        [SerializeField] private float waypointArriveDistance = 0.12f;
        [SerializeField] private float skipWaypointDistance = 0.18f;
        [SerializeField] private bool preferDirectPath = true;

        [Header("Debug")]
        [SerializeField] private bool drawGizmos = true;
        [SerializeField] private bool debugLogs = false;

        private readonly List<Vector2> currentPath = new List<Vector2>();
        private readonly List<Node> openList = new List<Node>();
        private readonly HashSet<Vector2Int> closedSet = new HashSet<Vector2Int>();
        private readonly Dictionary<Vector2Int, Node> allNodes = new Dictionary<Vector2Int, Node>();

        private Vector2 currentTarget;
        private Vector2 lastPathTarget;
        private Vector2 lastPosition;

        private int currentWaypointIndex;
        private float lastRepathTime = -999f;
        private float stuckTimer;

        public bool HasPath => currentPath.Count > 0 && currentWaypointIndex < currentPath.Count;
        public IReadOnlyList<Vector2> CurrentPath => currentPath;
        public Vector2 CurrentTarget => currentTarget;

        private static readonly Vector2Int[] FourDirections =
        {
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, -1)
        };

        private static readonly Vector2Int[] EightDirections =
        {
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, -1),
            new Vector2Int(1, 1),
            new Vector2Int(1, -1),
            new Vector2Int(-1, 1),
            new Vector2Int(-1, -1)
        };

        private void Reset()
        {
            collisionMotor = GetComponent<ThreatCollisionMotor>();
            rb = GetComponent<Rigidbody2D>();
        }

        private void Awake()
        {
            if (collisionMotor == null)
                collisionMotor = GetComponent<ThreatCollisionMotor>();

            if (rb == null)
                rb = GetComponent<Rigidbody2D>();

            lastPosition = rb != null ? rb.position : (Vector2)transform.position;
        }

        private void OnValidate()
        {
            cellSize = Mathf.Max(0.05f, cellSize);
            bodyRadius = Mathf.Max(0.01f, bodyRadius);
            maxSearchCells = Mathf.Max(4, maxSearchCells);
            repathInterval = Mathf.Max(0.02f, repathInterval);
            targetMoveRepathDistance = Mathf.Max(0.01f, targetMoveRepathDistance);
            waypointArriveDistance = Mathf.Max(0.01f, waypointArriveDistance);
            skipWaypointDistance = Mathf.Max(0.01f, skipWaypointDistance);
            stuckRepathTime = Mathf.Max(0.05f, stuckRepathTime);
            stuckMoveThreshold = Mathf.Max(0.001f, stuckMoveThreshold);
        }

        public Vector2 MoveTowards(Vector2 targetPosition, float speed, float deltaTime)
        {
            if (rb == null)
                return Vector2.zero;

            if (collisionMotor == null)
                return MoveDirectWithoutMotor(targetPosition, speed, deltaTime);

            currentTarget = targetPosition;

            Vector2 position = rb.position;

            UpdateStuckTimer(position, deltaTime);

            bool canGoDirect = preferDirectPath && HasDirectPath(position, targetPosition);

            if (canGoDirect)
            {
                ClearPath();
                Vector2 directMoved = MoveDirect(targetPosition, speed, deltaTime);
                lastPosition = rb.position;
                return directMoved;
            }

            if (ShouldRepath(targetPosition))
                BuildPath(position, targetPosition);

            SkipReachedWaypoints();

            Vector2 moveTarget = GetCurrentMoveTarget(targetPosition);
            Vector2 moved = MoveDirect(moveTarget, speed, deltaTime);

            SkipReachedWaypoints();

            lastPosition = rb.position;

            if (debugLogs)
            {
                Debug.Log(
                    $"[ThreatPathAgent2D] Pos: {position} | Final Target: {targetPosition} | Move Target: {moveTarget} | Moved: {moved} | Path Count: {currentPath.Count} | Index: {currentWaypointIndex}",
                    this
                );
            }

            return moved;
        }

        public void ClearPath()
        {
            currentPath.Clear();
            currentWaypointIndex = 0;
        }

        public void ForceRepath()
        {
            lastRepathTime = -999f;
        }

        private Vector2 MoveDirect(Vector2 targetPosition, float speed, float deltaTime)
        {
            Vector2 position = rb.position;
            Vector2 toTarget = targetPosition - position;

            if (toTarget.sqrMagnitude <= waypointArriveDistance * waypointArriveDistance)
                return Vector2.zero;

            float moveDistance = speed * deltaTime;
            moveDistance = Mathf.Min(moveDistance, toTarget.magnitude);

            Vector2 delta = toTarget.normalized * moveDistance;

            return collisionMotor.Move(delta);
        }

        private Vector2 MoveDirectWithoutMotor(Vector2 targetPosition, float speed, float deltaTime)
        {
            Vector2 position = rb != null ? rb.position : (Vector2)transform.position;
            Vector2 toTarget = targetPosition - position;

            if (toTarget.sqrMagnitude <= waypointArriveDistance * waypointArriveDistance)
                return Vector2.zero;

            float moveDistance = speed * deltaTime;
            moveDistance = Mathf.Min(moveDistance, toTarget.magnitude);

            Vector2 delta = toTarget.normalized * moveDistance;

            if (rb != null)
                rb.MovePosition(position + delta);
            else
                transform.position = position + delta;

            return delta;
        }

        private bool ShouldRepath(Vector2 targetPosition)
        {
            if (Time.time >= lastRepathTime + repathInterval)
                return true;

            if ((targetPosition - lastPathTarget).sqrMagnitude >= targetMoveRepathDistance * targetMoveRepathDistance)
                return true;

            if (stuckTimer >= stuckRepathTime)
                return true;

            if (!HasPath)
                return true;

            return false;
        }

        private void UpdateStuckTimer(Vector2 currentPosition, float deltaTime)
        {
            float movedDistance = Vector2.Distance(currentPosition, lastPosition);

            if (movedDistance <= stuckMoveThreshold)
                stuckTimer += deltaTime;
            else
                stuckTimer = 0f;
        }

        private Vector2 GetCurrentMoveTarget(Vector2 finalTarget)
        {
            if (!HasPath)
                return finalTarget;

            if (currentWaypointIndex >= currentPath.Count)
                return finalTarget;

            currentWaypointIndex = Mathf.Clamp(currentWaypointIndex, 0, currentPath.Count - 1);
            return currentPath[currentWaypointIndex];
        }

        private void SkipReachedWaypoints()
        {
            if (!HasPath)
                return;

            Vector2 position = rb.position;
            float skipDistanceSqr = skipWaypointDistance * skipWaypointDistance;

            while (currentWaypointIndex < currentPath.Count)
            {
                Vector2 waypoint = currentPath[currentWaypointIndex];

                if ((position - waypoint).sqrMagnitude > skipDistanceSqr)
                    break;

                currentWaypointIndex++;
            }
        }

        private bool HasDirectPath(Vector2 from, Vector2 to)
        {
            Vector2 direction = to - from;
            float distance = direction.magnitude;

            if (distance <= 0.001f)
                return true;

            direction /= distance;

            RaycastHit2D hit = Physics2D.CircleCast(
                from,
                bodyRadius,
                direction,
                distance,
                obstacleMask
            );

            return hit.collider == null;
        }

        private void BuildPath(Vector2 startWorld, Vector2 targetWorld)
        {
            lastRepathTime = Time.time;
            lastPathTarget = targetWorld;
            stuckTimer = 0f;

            currentPath.Clear();
            currentWaypointIndex = 0;

            Vector2Int startCell = WorldToCell(startWorld);
            Vector2Int targetCell = WorldToCell(targetWorld);

            if (!IsCellWalkable(targetCell))
                targetCell = FindNearestWalkableCell(targetCell, startCell);

            bool success = FindPathAStar(startCell, targetCell);

            if (!success)
            {
                if (debugLogs)
                    Debug.LogWarning($"[ThreatPathAgent2D] No path found to {targetWorld}", this);

                return;
            }

            SimplifyPath();
            SkipReachedWaypoints();
        }

        private bool FindPathAStar(Vector2Int startCell, Vector2Int targetCell)
        {
            openList.Clear();
            closedSet.Clear();
            allNodes.Clear();

            Node startNode = GetOrCreateNode(startCell);
            startNode.GCost = 0f;
            startNode.HCost = Heuristic(startCell, targetCell);
            startNode.Parent = null;

            openList.Add(startNode);

            int safetyLimit = Mathf.Max(64, maxSearchCells * maxSearchCells * 4);
            int safety = 0;

            while (openList.Count > 0 && safety < safetyLimit)
            {
                safety++;

                Node current = GetBestOpenNode();

                if (current.Cell == targetCell)
                {
                    ReconstructPath(current);
                    return true;
                }

                openList.Remove(current);
                closedSet.Add(current.Cell);

                Vector2Int[] directions = allowDiagonalMovement ? EightDirections : FourDirections;

                for (int i = 0; i < directions.Length; i++)
                {
                    Vector2Int direction = directions[i];
                    Vector2Int neighborCell = current.Cell + direction;

                    if (closedSet.Contains(neighborCell))
                        continue;

                    if (Mathf.Abs(neighborCell.x - startCell.x) > maxSearchCells ||
                        Mathf.Abs(neighborCell.y - startCell.y) > maxSearchCells)
                        continue;

                    if (!IsCellWalkable(neighborCell))
                        continue;

                    if (allowDiagonalMovement && preventCornerCutting && IsDiagonal(direction))
                    {
                        Vector2Int sideA = current.Cell + new Vector2Int(direction.x, 0);
                        Vector2Int sideB = current.Cell + new Vector2Int(0, direction.y);

                        if (!IsCellWalkable(sideA) || !IsCellWalkable(sideB))
                            continue;
                    }

                    Node neighbor = GetOrCreateNode(neighborCell);

                    float moveCost = IsDiagonal(direction) ? 1.4142f : 1f;
                    float tentativeG = current.GCost + moveCost;

                    bool isInOpen = openList.Contains(neighbor);

                    if (!isInOpen || tentativeG < neighbor.GCost)
                    {
                        neighbor.GCost = tentativeG;
                        neighbor.HCost = Heuristic(neighborCell, targetCell);
                        neighbor.Parent = current;

                        if (!isInOpen)
                            openList.Add(neighbor);
                    }
                }
            }

            return false;
        }

        private Node GetBestOpenNode()
        {
            Node best = openList[0];

            for (int i = 1; i < openList.Count; i++)
            {
                Node candidate = openList[i];

                if (candidate.FCost < best.FCost)
                {
                    best = candidate;
                    continue;
                }

                if (Mathf.Approximately(candidate.FCost, best.FCost) &&
                    candidate.HCost < best.HCost)
                {
                    best = candidate;
                }
            }

            return best;
        }

        private Node GetOrCreateNode(Vector2Int cell)
        {
            if (allNodes.TryGetValue(cell, out Node node))
                return node;

            node = new Node(cell);
            allNodes.Add(cell, node);
            return node;
        }

        private void ReconstructPath(Node endNode)
        {
            currentPath.Clear();

            Node current = endNode;

            while (current != null)
            {
                currentPath.Add(CellToWorld(current.Cell));
                current = current.Parent;
            }

            currentPath.Reverse();

            if (currentPath.Count > 0)
                currentPath.RemoveAt(0);

            currentWaypointIndex = 0;
        }

        private void SimplifyPath()
        {
            if (currentPath.Count <= 2)
                return;

            List<Vector2> simplified = new List<Vector2>();
            Vector2 currentAnchor = rb.position;

            int index = 0;

            while (index < currentPath.Count)
            {
                int furthestVisible = index;

                for (int i = currentPath.Count - 1; i >= index; i--)
                {
                    if (HasDirectPath(currentAnchor, currentPath[i]))
                    {
                        furthestVisible = i;
                        break;
                    }
                }

                Vector2 chosen = currentPath[furthestVisible];
                simplified.Add(chosen);
                currentAnchor = chosen;
                index = furthestVisible + 1;
            }

            currentPath.Clear();
            currentPath.AddRange(simplified);
            currentWaypointIndex = 0;
        }

        private Vector2Int FindNearestWalkableCell(Vector2Int desiredCell, Vector2Int startCell)
        {
            if (IsCellWalkable(desiredCell))
                return desiredCell;

            Vector2Int bestCell = startCell;
            float bestDistance = float.MaxValue;

            int radius = Mathf.Max(1, maxSearchCells / 2);

            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    Vector2Int cell = desiredCell + new Vector2Int(x, y);

                    if (!IsCellWalkable(cell))
                        continue;

                    float distance = Vector2Int.Distance(cell, desiredCell);

                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        bestCell = cell;
                    }
                }
            }

            return bestCell;
        }

        private bool IsCellWalkable(Vector2Int cell)
        {
            Vector2 world = CellToWorld(cell);
            Collider2D hit = Physics2D.OverlapCircle(world, bodyRadius, obstacleMask);
            return hit == null;
        }

        private Vector2Int WorldToCell(Vector2 world)
        {
            return new Vector2Int(
                Mathf.RoundToInt(world.x / cellSize),
                Mathf.RoundToInt(world.y / cellSize)
            );
        }

        private Vector2 CellToWorld(Vector2Int cell)
        {
            return new Vector2(cell.x * cellSize, cell.y * cellSize);
        }

        private float Heuristic(Vector2Int a, Vector2Int b)
        {
            if (allowDiagonalMovement)
            {
                int dx = Mathf.Abs(a.x - b.x);
                int dy = Mathf.Abs(a.y - b.y);
                return Mathf.Max(dx, dy);
            }

            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }

        private bool IsDiagonal(Vector2Int direction)
        {
            return direction.x != 0 && direction.y != 0;
        }

        private class Node
        {
            public Vector2Int Cell;
            public float GCost;
            public float HCost;
            public Node Parent;

            public float FCost => GCost + HCost;

            public Node(Vector2Int cell)
            {
                Cell = cell;
                GCost = float.MaxValue;
                HCost = 0f;
                Parent = null;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawGizmos)
                return;

            Vector3 agentPosition = rb != null ? rb.position : transform.position;

            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(agentPosition, bodyRadius);

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(currentTarget, 0.12f);

            if (currentPath == null)
                return;

            for (int i = 0; i < currentPath.Count; i++)
            {
                Vector3 point = currentPath[i];

                Gizmos.color = i == currentWaypointIndex ? Color.yellow : Color.green;
                Gizmos.DrawWireSphere(point, 0.08f);

                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(point, bodyRadius);

                if (i < currentPath.Count - 1)
                {
                    Gizmos.color = Color.green;
                    Gizmos.DrawLine(currentPath[i], currentPath[i + 1]);
                }
            }
        }
    }
}