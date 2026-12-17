using System;
using UnityEngine;

namespace BlockOut.Data
{
    /// <summary>
    /// Logical cell coordinate on the board, starting at (0, 0).
    /// x = column (maps to world X), y = row (maps to world Z).
    /// </summary>
    [Serializable]
    public struct GridPosition : IEquatable<GridPosition>
    {
        public int x;
        public int y;

        public GridPosition(int x, int y)
        {
            this.x = x;
            this.y = y;
        }

        /// <summary>True when 0 &lt;= x &lt; width and 0 &lt;= y &lt; height.</summary>
        public bool IsInsideBounds(int width, int height)
        {
            return x >= 0 && x < width && y >= 0 && y < height;
        }

        /// <summary>
        /// Converts to a world position on the XZ plane, centering the board on the world origin.
        /// worldX = x - (width - 1) / 2, worldZ = y - (height - 1) / 2, worldY = boardHeight.
        /// </summary>
        public Vector3 ToWorldPosition(int boardWidth, int boardHeight, float worldY, float cellSize = 1f)
        {
            float worldX = (x - (boardWidth - 1) / 2f) * cellSize;
            float worldZ = (y - (boardHeight - 1) / 2f) * cellSize;
            return new Vector3(worldX, worldY, worldZ);
        }

        public bool Equals(GridPosition other) => x == other.x && y == other.y;
        public override bool Equals(object obj) => obj is GridPosition other && Equals(other);
        public override int GetHashCode() => (x * 397) ^ y;
        public static bool operator ==(GridPosition a, GridPosition b) => a.Equals(b);
        public static bool operator !=(GridPosition a, GridPosition b) => !a.Equals(b);
        public override string ToString() => $"({x}, {y})";
    }
}
