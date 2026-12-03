using System;

namespace BossAI.Navigation
{
    public struct GridPos : IEquatable<GridPos>
    {
        public int x;
        public int y;

        public GridPos(int x, int y)
        {
            this.x = x;
            this.y = y;
        }

        public bool Equals(GridPos other)
        {
            return x == other.x && y == other.y;
        }

        public override bool Equals(object obj)
        {
            return obj is GridPos other && Equals(other);
        }

        public override int GetHashCode()
        {
            return (x * 397) ^ y;
        }

        public override string ToString()
        {
            return "(" + x + ", " + y + ")";
        }
    }

    public class NavGrid
    {
        private readonly bool[] blocked;

        public int Width { get; private set; }
        public int Height { get; private set; }
        public float CellSize { get; private set; }
        public float OriginX { get; private set; }
        public float OriginZ { get; private set; }

        public int CellCount
        {
            get { return Width * Height; }
        }

        public NavGrid(
            int width,
            int height,
            float cellSize,
            float originX,
            float originZ)
        {
            if (width <= 0)
                throw new ArgumentOutOfRangeException(nameof(width));

            if (height <= 0)
                throw new ArgumentOutOfRangeException(nameof(height));

            if (cellSize <= 0f)
                throw new ArgumentOutOfRangeException(nameof(cellSize));

            Width = width;
            Height = height;
            CellSize = cellSize;
            OriginX = originX;
            OriginZ = originZ;
            blocked = new bool[width * height];
        }

        public int Index(int x, int y)
        {
            return y * Width + x;
        }

        public bool InBounds(int x, int y)
        {
            return x >= 0 && y >= 0 && x < Width && y < Height;
        }

        public bool IsWalkable(int x, int y)
        {
            return InBounds(x, y) && !blocked[Index(x, y)];
        }

        public bool IsWalkable(GridPos cell)
        {
            return IsWalkable(cell.x, cell.y);
        }

        public void SetBlocked(int x, int y, bool value)
        {
            if (!InBounds(x, y))
                return;

            blocked[Index(x, y)] = value;
        }

        public void ClearBlocked()
        {
            Array.Clear(blocked, 0, blocked.Length);
        }

        public GridPos WorldToCell(float worldX, float worldZ)
        {
            int x = (int)Math.Floor((worldX - OriginX) / CellSize);
            int y = (int)Math.Floor((worldZ - OriginZ) / CellSize);
            return new GridPos(x, y);
        }

        public void CellToWorld(int x, int y, out float worldX, out float worldZ)
        {
            worldX = OriginX + (x + 0.5f) * CellSize;
            worldZ = OriginZ + (y + 0.5f) * CellSize;
        }

        public int GetNeighbours(GridPos cell, GridPos[] buffer)
        {
            int count = 0;

            AddNeighbour(cell.x + 1, cell.y, buffer, ref count);
            AddNeighbour(cell.x - 1, cell.y, buffer, ref count);
            AddNeighbour(cell.x, cell.y + 1, buffer, ref count);
            AddNeighbour(cell.x, cell.y - 1, buffer, ref count);

            return count;
        }

        private void AddNeighbour(
            int x,
            int y,
            GridPos[] buffer,
            ref int count)
        {
            if (!IsWalkable(x, y))
                return;

            buffer[count] = new GridPos(x, y);
            count++;
        }

        public bool TryGetNearestWalkable(
            GridPos origin,
            int maxRadius,
            out GridPos result)
        {
            if (IsWalkable(origin))
            {
                result = origin;
                return true;
            }

            float bestDistance = float.PositiveInfinity;
            GridPos best = origin;
            bool found = false;

            for (int radius = 1; radius <= maxRadius; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (Math.Abs(dx) != radius &&
                            Math.Abs(dy) != radius)
                            continue;

                        int x = origin.x + dx;
                        int y = origin.y + dy;

                        if (!IsWalkable(x, y))
                            continue;

                        float distance = dx * dx + dy * dy;

                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            best = new GridPos(x, y);
                            found = true;
                        }
                    }
                }

                if (found)
                {
                    result = best;
                    return true;
                }
            }

            result = origin;
            return false;
        }
    }
}
