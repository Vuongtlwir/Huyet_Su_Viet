using System;
using System.Collections.Generic;

namespace BossAI.Navigation
{
    public static class PathSmoother
    {
        private const float LOS_SAMPLE_STEP = 0.25f;

        public static void Smooth(
            NavGrid grid,
            List<GridPos> path,
            List<GridPos> outPath)
        {
            Smooth(grid, path, outPath, 0f);
        }

        public static void Smooth(
            NavGrid grid,
            List<GridPos> path,
            List<GridPos> outPath,
            float clearance)
        {
            if (outPath == null)
                throw new ArgumentNullException(nameof(outPath));

            outPath.Clear();

            if (grid == null || path == null || path.Count == 0)
                return;

            if (path.Count <= 2)
            {
                outPath.AddRange(path);
                return;
            }

            int i = 0;

            while (i < path.Count - 1)
            {
                int j = path.Count - 1;

                for (; j > i + 1; j--)
                {
                    if (HasLineOfSight(
                        grid,
                        path[i],
                        path[j],
                        clearance))
                    {
                        break;
                    }
                }

                outPath.Add(path[i]);
                i = j;
            }

            outPath.Add(path[path.Count - 1]);
        }

        public static bool HasLineOfSight(
            NavGrid grid,
            GridPos from,
            GridPos to)
        {
            return HasLineOfSight(grid, from, to, 0f);
        }

        public static bool HasLineOfSight(
            NavGrid grid,
            GridPos from,
            GridPos to,
            float clearance)
        {
            if (grid == null)
                return false;

            if (!grid.IsWalkable(from) || !grid.IsWalkable(to))
                return false;

            if (from.Equals(to))
                return true;

            float fromX;
            float fromZ;
            float toX;
            float toZ;

            grid.CellToWorld(from.x, from.y, out fromX, out fromZ);
            grid.CellToWorld(to.x, to.y, out toX, out toZ);

            float dx = toX - fromX;
            float dz = toZ - fromZ;
            float distance = (float)Math.Sqrt(dx * dx + dz * dz);

            int steps = (int)Math.Ceiling(
                distance / (grid.CellSize * LOS_SAMPLE_STEP));

            if (steps < 1)
                steps = 1;

            float offset = ClearanceOffset(grid, clearance);

            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float x = fromX + dx * t;
                float z = fromZ + dz * t;
                GridPos cell = grid.WorldToCell(x, z);

                if (!grid.IsWalkable(cell))
                    return false;

                if (offset <= 0f)
                    continue;

                if (!grid.IsWalkable(grid.WorldToCell(x + offset, z)) ||
                    !grid.IsWalkable(grid.WorldToCell(x - offset, z)) ||
                    !grid.IsWalkable(grid.WorldToCell(x, z + offset)) ||
                    !grid.IsWalkable(grid.WorldToCell(x, z - offset)))
                {
                    return false;
                }
            }

            return true;
        }

        private static float ClearanceOffset(
            NavGrid grid,
            float clearance)
        {
            if (clearance <= 0f)
                return 0f;

            float halfCell = grid.CellSize * 0.5f;

            if (clearance >= halfCell)
                clearance = halfCell - 0.001f;

            return clearance > 0f ? clearance : 0f;
        }
    }
}
