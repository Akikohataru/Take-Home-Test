using BlockOut.Data;
using UnityEngine;

namespace BlockOut.Gameplay
{
    /// <summary>The four slide directions. Up = +row (world +Z), Right = +column (world +X).</summary>
    public enum MoveDirection
    {
        Up,
        Down,
        Left,
        Right,
    }

    public static class MoveDirectionExtensions
    {
        public static readonly MoveDirection[] All = { MoveDirection.Up, MoveDirection.Down, MoveDirection.Left, MoveDirection.Right };

        /// <summary>One-cell step in grid coordinates.</summary>
        public static GridPosition ToGridOffset(this MoveDirection direction)
        {
            switch (direction)
            {
                case MoveDirection.Up: return new GridPosition(0, 1);
                case MoveDirection.Down: return new GridPosition(0, -1);
                case MoveDirection.Left: return new GridPosition(-1, 0);
                default: return new GridPosition(1, 0);
            }
        }

        /// <summary>Unit vector on the world XZ plane.</summary>
        public static Vector3 ToWorldVector(this MoveDirection direction)
        {
            var o = direction.ToGridOffset();
            return new Vector3(o.x, 0f, o.y);
        }
    }
}
