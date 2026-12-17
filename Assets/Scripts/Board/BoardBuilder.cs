using System.Collections.Generic;
using BlockOut.Data;
using BlockOut.Gameplay;
using UnityEngine;

namespace BlockOut.Board
{
    /// <summary>
    /// Builds everything a level shows from its LevelData: board base, cells, exits, obstacles and
    /// animals. Rebuilding replaces the previous level. Works for any board size.
    /// In the Editor (outside Play Mode) it also draws a preview of a level that is never saved
    /// into the scene, so the scene always shows exactly what the LevelData says.
    /// </summary>
    [DisallowMultipleComponent]
    public class BoardBuilder : MonoBehaviour
    {
        public const string PreviewRootPrefix = "[Preview] ";

        [SerializeField] private BoardManager boardManager;
        [SerializeField] private GameConfig config;
        [Tooltip("Yaw of animals at the start of a level (225 = facing the camera).")]
        [SerializeField] private float animalStartYaw = 225f;

        private const float BoardMargin = 0.3f;
        private const float BaseThickness = 0.3f;
        private const float CellScale = 0.92f;

        private Transform levelRoot;
        private LevelData builtLevel;

        public GameConfig Config => config;
        public BoardManager BoardManager => boardManager;

        /// <summary>Total board size in world units, base included.</summary>
        public Vector2 BoardWorldSize => builtLevel == null ? Vector2.zero : new Vector2(
            builtLevel.width * CellSize + BoardMargin * 2f,
            builtLevel.height * CellSize + BoardMargin * 2f);

        private float CellSize => boardManager != null ? boardManager.CellSize : 1f;
        private float Surface => boardManager != null ? boardManager.BoardSurfaceHeight : 0.04f;

        private void Awake()
        {
            if (boardManager == null) boardManager = GetComponent<BoardManager>();
        }

        /// <summary>Play Mode: removes the current level and builds this one. Returns the spawned animals.</summary>
        public List<AnimalPiece> Build(LevelData level)
        {
            Clear();
            if (boardManager == null || config == null)
            {
                Debug.LogError("[BoardBuilder] BoardManager or GameConfig is not assigned.", this);
                return new List<AnimalPiece>();
            }
            boardManager.SetLevelData(level);
            if (!boardManager.Initialize()) return new List<AnimalPiece>();
            return Construct(level, $"Level_{level.levelId:000}", false);
        }

        /// <summary>Editor only: draws the level without touching the BoardManager or saving anything.</summary>
        public void BuildPreview(LevelData level)
        {
            ClearPreview();
            if (level == null || config == null || Application.isPlaying) return;
            if (level.width <= 0 || level.height <= 0) return;
            Construct(level, $"{PreviewRootPrefix}{level.name}  ({level.levelName})", true);
        }

        public void Clear()
        {
            if (levelRoot == null) return;
            if (Application.isPlaying)
            {
                levelRoot.gameObject.SetActive(false); // hidden now, destroyed at end of frame
                Destroy(levelRoot.gameObject);
            }
            else DestroyImmediate(levelRoot.gameObject);
            levelRoot = null;
            builtLevel = null;
        }

        /// <summary>Removes preview objects, including ones left over from before a script reload.</summary>
        public void ClearPreview()
        {
            var stale = new List<GameObject>();
            foreach (Transform child in transform)
                if (child.name.StartsWith("[Preview")) stale.Add(child.gameObject);
            foreach (var go in stale) DestroyImmediate(go);
            if (levelRoot != null && levelRoot.name.StartsWith(PreviewRootPrefix)) { levelRoot = null; builtLevel = null; }
        }

        private List<AnimalPiece> Construct(LevelData level, string rootName, bool preview)
        {
            builtLevel = level;
            var pieces = new List<AnimalPiece>();

            levelRoot = new GameObject(rootName).transform;
            levelRoot.SetParent(transform, false);

            BuildBoardSurface(level);
            if (level.exits != null) foreach (var exit in level.exits) if (exit != null) BuildExit(level, exit);
            if (level.obstacles != null) foreach (var o in level.obstacles) BuildObstacle(level, o);
            if (level.animals != null)
                foreach (var a in level.animals)
                {
                    if (a == null) continue;
                    var piece = BuildAnimal(level, a);
                    if (piece != null) pieces.Add(piece);
                }

            if (preview)
                foreach (var t in levelRoot.GetComponentsInChildren<Transform>(true))
                    t.gameObject.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
            return pieces;
        }

        private Vector3 CellToWorld(LevelData level, GridPosition cell) =>
            cell.ToWorldPosition(level.width, level.height, Surface, CellSize);

        private void BuildBoardSurface(LevelData level)
        {
            var size = BoardWorldSize;
            var baseBlock = CreateBlock("BoardBase", config.boardBaseMaterial, levelRoot);
            baseBlock.localPosition = new Vector3(0f, -BaseThickness / 2f, 0f);
            baseBlock.localScale = new Vector3(size.x, BaseThickness, size.y);

            var cells = new GameObject("Cells").transform;
            cells.SetParent(levelRoot, false);
            for (int y = 0; y < level.height; y++)
                for (int x = 0; x < level.width; x++)
                {
                    var mat = (x + y) % 2 == 0 ? config.cellDarkMaterial : config.cellLightMaterial;
                    var c = CreateBlock($"Cell_{x}_{y}", mat, cells);
                    var p = CellToWorld(level, new GridPosition(x, y));
                    c.position = new Vector3(p.x, Surface / 2f, p.z);
                    c.localScale = new Vector3(CellScale * CellSize, Surface, CellScale * CellSize);
                }
        }

        private void BuildExit(LevelData level, ExitData exit)
        {
            if (config.exitPrefab == null) { Debug.LogError("[BoardBuilder] GameConfig has no exit prefab.", this); return; }
            var go = Instantiate(config.exitPrefab, levelRoot);
            go.name = $"Exit_{exit.acceptedSpecies}_{exit.gridPosition.x}_{exit.gridPosition.y}";
            go.transform.position = CellToWorld(level, exit.gridPosition);
            go.transform.rotation = Quaternion.Euler(0f, ExitYaw(level, exit.gridPosition), 0f);

            var visual = config.GetSpecies(exit.acceptedSpecies);
            if (visual != null && visual.exitMaterial != null)
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = visual.exitMaterial;
        }

        /// <summary>The exit prefab's gate faces +Z; turn it toward the board edge the exit is on.</summary>
        private static float ExitYaw(LevelData level, GridPosition cell)
        {
            if (cell.y == level.height - 1) return 0f;
            if (cell.y == 0) return 180f;
            if (cell.x == level.width - 1) return 90f;
            if (cell.x == 0) return -90f;
            return 0f;
        }

        private void BuildObstacle(LevelData level, GridPosition cell)
        {
            if (config.obstaclePrefab == null) { Debug.LogError("[BoardBuilder] GameConfig has no obstacle prefab.", this); return; }
            var go = Instantiate(config.obstaclePrefab, levelRoot);
            go.name = $"Obstacle_{cell.x}_{cell.y}";
            go.transform.position = CellToWorld(level, cell);
            // Turn each obstacle a different (but fixed) way so repeated rocks don't look copy-pasted.
            go.transform.rotation = Quaternion.Euler(0f, ((cell.x * 7 + cell.y * 13) % 4) * 90f, 0f);
        }

        private AnimalPiece BuildAnimal(LevelData level, AnimalSpawnData spawn)
        {
            var visual = config.GetSpecies(spawn.species);
            if (visual == null || visual.prefab == null)
            {
                Debug.LogError($"[BoardBuilder] GameConfig has no prefab for {spawn.species}.", this);
                return null;
            }
            var p = CellToWorld(level, spawn.gridPosition);
            var go = Instantiate(visual.prefab, new Vector3(p.x, p.y + visual.heightOffset, p.z),
                Quaternion.Euler(0f, animalStartYaw, 0f), levelRoot);
            go.name = $"{spawn.species}_{spawn.gridPosition.x}_{spawn.gridPosition.y}";
            var piece = go.GetComponent<AnimalPiece>();
            if (piece == null || piece.Species != spawn.species)
            {
                Debug.LogError($"[BoardBuilder] Prefab '{visual.prefab.name}' has no AnimalPiece of species {spawn.species}.", go);
                return null;
            }
            piece.GridPosition = spawn.gridPosition;
            return piece;
        }

        private Transform CreateBlock(string name, Material material, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            return go.transform;
        }
    }
}
