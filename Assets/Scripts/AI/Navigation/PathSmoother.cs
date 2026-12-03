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
                    if (HasLineOfSight(grid, path[i], path[j]))
                        break;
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

            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float x = fromX + dx * t;
                float z = fromZ + dz * t;
                GridPos cell = grid.WorldToCell(x, z);

                if (!grid.IsWalkable(cell))
                    return false;
            }

            return true;
        }
    }
}
