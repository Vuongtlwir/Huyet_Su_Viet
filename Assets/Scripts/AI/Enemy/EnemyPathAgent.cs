using System.Collections.Generic;
using BossAI.Navigation;
using UnityEngine;

namespace BossAI.Enemy
{
    public class EnemyPathAgent : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 4f;
        [SerializeField] private float turnSpeed = 360f;
        [SerializeField] private float repathInterval = 0.25f;
        [SerializeField] private float waypointTolerance = 0.2f;
        [SerializeField] private float agentRadius = 0.5f;
        [SerializeField] private Vector2 arenaCenter = Vector2.zero;
        [SerializeField] private float arenaSize = 60f;
        [SerializeField] private float cellSize = 1f;
        [SerializeField] private LayerMask obstacleMask;
        [SerializeField] private bool bakeOnAwake = true;

        private NavGrid grid;
        private BfsPathfinder pathfinder;
        private readonly List<GridPos> rawPath = new List<GridPos>();
        private readonly List<GridPos> smoothPath = new List<GridPos>();
        private readonly List<Vector3> waypoints = new List<Vector3>();

        private Vector3 destination;
        private int waypointIndex;
        private bool pathActive;
        private float nextRepathTime;

        public IReadOnlyList<Vector3> Waypoints => waypoints;
        public int WaypointIndex => waypointIndex;

        public bool IsStopped { get; set; }
        public float StoppingDistance { get; set; }
        public Vector3 Velocity { get; private set; }
        public bool HasPath { get { return pathActive; } }
        public NavGrid Grid { get { return grid; } }
        public BfsPathfinder Pathfinder { get { return pathfinder; } }

        public float Speed
        {
            get { return moveSpeed; }
            set { moveSpeed = value; }
        }

        private void Awake()
        {
            if (obstacleMask.value == 0)
                obstacleMask = LayerConfig.WallMask;

            if (bakeOnAwake)
                BuildGrid();
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (dt <= 0f)
                return;

            Vector3 before = transform.position;

            if (!IsStopped)
                FollowPath(dt);

            Vector3 delta = transform.position - before;
            delta.y = 0f;

            Velocity = delta / dt;
        }

        public void SetDestination(Vector3 worldPosition)
        {
            destination = worldPosition;

            if (Time.time < nextRepathTime)
                return;

            nextRepathTime = Time.time + repathInterval;
            RecalculatePath();
        }

        public bool TrySetDestination(Vector3 worldPosition)
        {
            destination = worldPosition;
            nextRepathTime = Time.time + repathInterval;
            return RecalculatePath();
        }

        public void ResetPath()
        {
            ClearPath();
            nextRepathTime = 0f;
        }

        public void Warp(Vector3 worldPosition)
        {
            if (grid != null)
            {
                GridPos cell = grid.WorldToCell(
                    worldPosition.x,
                    worldPosition.z);

                if (grid.TryGetNearestWalkable(cell, 4, out cell))
                {
                    float worldX;
                    float worldZ;
                    grid.CellToWorld(cell.x, cell.y, out worldX, out worldZ);

                    transform.position = new Vector3(
                        worldX,
                        worldPosition.y,
                        worldZ);

                    ClearPath();
                    return;
                }
            }

            transform.position = worldPosition;
            ClearPath();
        }

        public bool TryGetNearestWalkable(
            Vector3 worldPosition,
            out Vector3 walkablePoint)
        {
            if (grid != null)
            {
                GridPos cell = grid.WorldToCell(
                    worldPosition.x,
                    worldPosition.z);

                if (grid.TryGetNearestWalkable(cell, 4, out cell))
                {
                    float worldX;
                    float worldZ;
                    grid.CellToWorld(cell.x, cell.y, out worldX, out worldZ);

                    walkablePoint = new Vector3(
                        worldX,
                        worldPosition.y,
                        worldZ);

                    return true;
                }
            }

            walkablePoint = worldPosition;
            return false;
        }

        public void Move(Vector3 delta)
        {
            transform.position += delta;

            if (Time.deltaTime <= 0f)
                return;

            Vector3 flat = new Vector3(delta.x, 0f, delta.z);
            Velocity = flat / Time.deltaTime;
        }

        private void FollowPath(float dt)
        {
            if (!pathActive || waypoints.Count == 0)
                return;

            while (waypointIndex < waypoints.Count)
            {
                Vector3 target = waypoints[waypointIndex];
                float dx = target.x - transform.position.x;
                float dz = target.z - transform.position.z;
                float sqrDistance = dx * dx + dz * dz;

                bool isLast = waypointIndex == waypoints.Count - 1;

                float tolerance = isLast
                    ? Mathf.Max(waypointTolerance, StoppingDistance)
                    : waypointTolerance;

                if (sqrDistance <= tolerance * tolerance)
                {
                    if (isLast)
                    {
                        pathActive = false;
                        return;
                    }

                    waypointIndex++;
                    continue;
                }

                float distance = Mathf.Sqrt(sqrDistance);
                float step = moveSpeed * dt;

                Vector3 direction = new Vector3(
                    dx / distance,
                    0f,
                    dz / distance);

                if (step >= distance)
                {
                    transform.position = new Vector3(
                        target.x,
                        transform.position.y,
                        target.z);
                }
                else
                {
                    transform.position += direction * step;
                }

                FaceDirection(direction, dt);
                return;
            }

            pathActive = false;
        }

        private void FaceDirection(Vector3 direction, float dt)
        {
            if (direction.sqrMagnitude < 0.0001f)
                return;

            Quaternion look = Quaternion.LookRotation(direction, Vector3.up);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                look,
                turnSpeed * dt);
        }

        private bool RecalculatePath()
        {
            if (grid == null || pathfinder == null)
            {
                ClearPath();
                return false;
            }

            GridPos start = grid.WorldToCell(
                transform.position.x,
                transform.position.z);

            GridPos goal = grid.WorldToCell(
                destination.x,
                destination.z);

            if (!grid.TryGetNearestWalkable(start, 3, out start) ||
                !grid.TryGetNearestWalkable(goal, 4, out goal))
            {
                ClearPath();
                return false;
            }

            if (!pathfinder.FindPath(start, goal, rawPath))
            {
                ClearPath();
                return false;
            }

            PathSmoother.Smooth(grid, rawPath, smoothPath, agentRadius);

            waypoints.Clear();

            for (int i = 0; i < smoothPath.Count; i++)
            {
                float worldX;
                float worldZ;
                grid.CellToWorld(
                    smoothPath[i].x,
                    smoothPath[i].y,
                    out worldX,
                    out worldZ);

                waypoints.Add(new Vector3(
                    worldX,
                    transform.position.y,
                    worldZ));
            }

            waypointIndex = 0;
            pathActive = waypoints.Count > 0;

            if (pathActive)
            {
                waypoints[0] = waypoints.Count > 1
                    ? transform.position
                    : new Vector3(
                        destination.x,
                        transform.position.y,
                        destination.z);
            }

            return pathActive;
        }

        private void ClearPath()
        {
            pathActive = false;
            waypointIndex = 0;
            waypoints.Clear();
            rawPath.Clear();
            smoothPath.Clear();
        }

        private void BuildGrid()
        {
            int size = Mathf.Max(
                1,
                Mathf.RoundToInt(arenaSize / cellSize));

            float originX = arenaCenter.x - arenaSize * 0.5f;
            float originZ = arenaCenter.y - arenaSize * 0.5f;

            grid = new NavGrid(size, size, cellSize, originX, originZ);
            pathfinder = new BfsPathfinder(grid);

            float halfCell = cellSize * 0.5f;
            Vector3 halfExtents = new Vector3(
                halfCell + agentRadius,
                1f,
                halfCell + agentRadius);

            float centerY = transform.position.y + 1f;
            int mask = obstacleMask.value;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float worldX;
                    float worldZ;
                    grid.CellToWorld(x, y, out worldX, out worldZ);

                    Vector3 center = new Vector3(worldX, centerY, worldZ);

                    bool blocked = Physics.CheckBox(
                        center,
                        halfExtents,
                        Quaternion.identity,
                        mask,
                        QueryTriggerInteraction.Ignore);

                    grid.SetBlocked(x, y, blocked);
                }
            }
        }

        [ContextMenu("Rebake Grid")]
        private void RebakeGrid()
        {
            BuildGrid();
        }
    }
}
