using System;
using System.Collections.Generic;

namespace BossAI.Navigation
{
    public class BfsPathfinder
    {
        private readonly NavGrid grid;
        private readonly Queue<int> open;
        private readonly int[] parent;
        private readonly bool[] visited;
        private readonly GridPos[] neighbourBuffer = new GridPos[4];

        public int LastVisitedCount { get; private set; }
        public int LastQueuePushCount { get; private set; }

        public BfsPathfinder(NavGrid grid)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            this.grid = grid;
            open = new Queue<int>(grid.CellCount);
            parent = new int[grid.CellCount];
            visited = new bool[grid.CellCount];
        }

        public bool FindPath(GridPos start, GridPos goal, List<GridPos> outPath)
        {
            if (outPath == null)
                throw new ArgumentNullException(nameof(outPath));

            outPath.Clear();
            LastVisitedCount = 0;
            LastQueuePushCount = 0;

            if (!grid.IsWalkable(start) || !grid.IsWalkable(goal))
                return false;

            if (start.Equals(goal))
            {
                outPath.Add(start);
                return true;
            }

            open.Clear();
            Array.Clear(visited, 0, visited.Length);
            Array.Clear(parent, 0, parent.Length);

            int startIndex = grid.Index(start.x, start.y);
            int goalIndex = grid.Index(goal.x, goal.y);

            open.Enqueue(startIndex);
            visited[startIndex] = true;
            parent[startIndex] = -1;
            LastQueuePushCount++;

            bool found = false;

            while (open.Count > 0)
            {
                int currentIndex = open.Dequeue();
                LastVisitedCount++;

                if (currentIndex == goalIndex)
                {
                    found = true;
                    break;
                }

                int currentX = currentIndex % grid.Width;
                int currentY = currentIndex / grid.Width;
                GridPos current = new GridPos(currentX, currentY);

                int neighbourCount = grid.GetNeighbours(
                    current,
                    neighbourBuffer);

                for (int i = 0; i < neighbourCount; i++)
                {
                    GridPos neighbour = neighbourBuffer[i];
                    int neighbourIndex = grid.Index(neighbour.x, neighbour.y);

                    if (visited[neighbourIndex])
                        continue;

                    visited[neighbourIndex] = true;
                    parent[neighbourIndex] = currentIndex;
                    open.Enqueue(neighbourIndex);
                    LastQueuePushCount++;
                }
            }

            if (!found)
                return false;

            BuildPath(goalIndex, outPath);
            return true;
        }

        private void BuildPath(int goalIndex, List<GridPos> outPath)
        {
            int current = goalIndex;

            while (current != -1)
            {
                int x = current % grid.Width;
                int y = current / grid.Width;
                outPath.Add(new GridPos(x, y));
                current = parent[current];
            }

            outPath.Reverse();
        }
    }
}
