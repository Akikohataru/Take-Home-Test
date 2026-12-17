using BlockOut.Data;
using UnityEngine;

namespace BlockOut.Board
{
    /// <summary>
    /// Reads a LevelData, validates it, and exposes board size and grid-to-world conversion.
    /// It does not spawn, move or build anything: the board visuals are set up in the scene.
    /// </summary>
    [DisallowMultipleComponent]
    public class BoardManager : MonoBehaviour
    {
        [SerializeField] private LevelData levelData;

        [Tooltip("World Y of the top surface of the board cells.")]
        [SerializeField] private float boardSurfaceHeight = 0.04f;

        [Tooltip("World size of one cell.")]
        [SerializeField] private float cellSize = 1f;

        [SerializeField] private bool initializeOnAwake = true;

        public LevelData LevelData => levelData;
        public int Width => levelData != null ? levelData.width : 0;
        public int Height => levelData != null ? levelData.height : 0;
        public float BoardSurfaceHeight => boardSurfaceHeight;
        public float CellSize => cellSize;
        public bool IsInitialized { get; private set; }
        public LevelValidationResult LastValidation { get; private set; }

        private void Awake()
        {
            if (initializeOnAwake) Initialize();
        }

        /// <summary>Validates the assigned LevelData. Returns true when the board is ready.</summary>
        public bool Initialize()
        {
            IsInitialized = false;
            LastValidation = LevelValidator.Validate(levelData);

            if (!LastValidation.IsValid)
            {
                Debug.LogError($"[BoardManager] Initialization failed. {LastValidation}", this);
                return false;
            }

            IsInitialized = true;
            Debug.Log($"[BoardManager] Initialized level {levelData.levelId} '{levelData.levelName}': " +
                      $"{Width}x{Height} board, {levelData.animals.Count} animal(s), " +
                      $"{levelData.exits.Count} exit(s), {levelData.obstacles?.Count ?? 0} obstacle(s).", this);
            return true;
        }

        public void SetLevelData(LevelData data)
        {
            levelData = data;
            IsInitialized = false;
        }

        public bool IsInsideBoard(GridPosition position) => position.IsInsideBounds(Width, Height);

        public Vector3 GridToWorld(GridPosition position)
        {
            return position.ToWorldPosition(Width, Height, boardSurfaceHeight, cellSize);
        }

        /// <summary>Nearest grid cell to a world position (inverse of GridToWorld, ignores height).</summary>
        public GridPosition WorldToGrid(Vector3 worldPosition)
        {
            int x = Mathf.RoundToInt(worldPosition.x / cellSize + (Width - 1) / 2f);
            int y = Mathf.RoundToInt(worldPosition.z / cellSize + (Height - 1) / 2f);
            return new GridPosition(x, y);
        }

        [ContextMenu("Validate Level Data")]
        private void ValidateFromInspector()
        {
            var r = LevelValidator.Validate(levelData);
            if (r.IsValid) Debug.Log($"[BoardManager] {r}", this);
            else Debug.LogError($"[BoardManager] {r}", this);
        }
    }
}
