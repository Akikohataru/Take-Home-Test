using System;
using System.Collections.Generic;
using BlockOut.Board;
using BlockOut.Data;
using UnityEngine;

namespace BlockOut.Gameplay
{
    /// <summary>
    /// Runs one level: connects AnimalPieces to a BoardState built from the level's LevelData,
    /// applies moves, plays their animations, and decides win and loss.
    /// Win: every animal left through its exit.
    /// Loss: time limit reached, move limit used up, or no animal can move.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameplayController : MonoBehaviour
    {
        [SerializeField] private BoardManager boardManager;
        [Tooltip("Slide speed in cells per second.")]
        [SerializeField] private float moveSpeed = 7f;
        [Tooltip("Cells an animal moves per move. 0 = slide until it hits something.")]
        [Min(0)]
        [SerializeField] private int stepsPerMove = 1;
        [Tooltip("Find animals already placed in the scene on Start. Off when a GameSession builds levels.")]
        [SerializeField] private bool setupOnStart = true;

        private readonly Dictionary<GridPosition, AnimalPiece> pieces = new Dictionary<GridPosition, AnimalPiece>();
        private BoardState state;
        private int activeMoves;

        public event Action<AnimalPiece, SlideResult> AnimalMoved;
        /// <summary>A move that could not happen (wall, rock, animal or wrong gate in the way).</summary>
        public event Action<AnimalPiece, MoveDirection> MoveBlocked;
        public event Action LevelCompleted;
        /// <summary>Raised once when the level is lost, with a short reason.</summary>
        public event Action<string> LevelFailed;

        public BoardState State => state;
        public int StepsPerMove => stepsPerMove;
        public bool IsReady { get; private set; }
        public bool IsBusy => activeMoves > 0;
        public bool IsLevelComplete => state != null && state.IsCleared;
        public bool IsLevelFailed { get; private set; }
        public string FailReason { get; private set; }
        /// <summary>True while the player may still move.</summary>
        public bool IsPlaying => IsReady && !IsLevelComplete && !IsLevelFailed;
        public int MoveCount { get; private set; }
        public int MoveLimit { get; private set; }
        public float TimeLimit { get; private set; }
        public float TimeRemaining { get; private set; }
        public bool HasTimeLimit => TimeLimit > 0f;
        public bool HasMoveLimit => MoveLimit > 0;

        private void Start()
        {
            if (setupOnStart) Setup();
        }

        private void Update()
        {
            if (!IsPlaying || !HasTimeLimit) return;
            TimeRemaining = Mathf.Max(0f, TimeRemaining - Time.deltaTime);
            if (TimeRemaining <= 0f) Fail("Time is up!");
        }

        /// <summary>Uses the AnimalPieces found in the scene (levels authored as scenes).</summary>
        public bool Setup()
        {
            var found = new List<AnimalPiece>();
            foreach (var piece in FindObjectsByType<AnimalPiece>())
                if (piece.gameObject.activeInHierarchy) found.Add(piece);
            return Setup(found);
        }

        /// <summary>Starts the level loaded in the BoardManager with these pieces.</summary>
        public bool Setup(IEnumerable<AnimalPiece> scenePieces)
        {
            StopAllCoroutines();
            activeMoves = 0;
            IsReady = false;
            IsLevelFailed = false;
            FailReason = null;
            pieces.Clear();
            MoveCount = 0;

            if (boardManager == null) boardManager = FindAnyObjectByType<BoardManager>();
            if (boardManager == null)
            {
                Debug.LogError("[Gameplay] No BoardManager in the scene.", this);
                return false;
            }
            if (!boardManager.IsInitialized && !boardManager.Initialize()) return false;

            var level = boardManager.LevelData;
            state = new BoardState(level, stepsPerMove);
            MoveLimit = level.moveLimit;
            TimeLimit = level.timeLimitSeconds;
            TimeRemaining = TimeLimit;

            foreach (var piece in scenePieces)
            {
                if (piece == null) continue;
                var cell = boardManager.WorldToGrid(piece.transform.position);
                if (!state.TryGetAnimal(cell, out var species))
                {
                    Debug.LogError($"[Gameplay] '{piece.name}' stands on {cell}, but LevelData has no animal there.", piece);
                    continue;
                }
                if (species != piece.Species)
                {
                    Debug.LogError($"[Gameplay] '{piece.name}' is a {piece.Species}, but LevelData expects a {species} at {cell}.", piece);
                    continue;
                }
                if (pieces.ContainsKey(cell))
                {
                    Debug.LogError($"[Gameplay] '{piece.name}' and '{pieces[cell].name}' both stand on {cell}.", piece);
                    continue;
                }
                piece.GridPosition = cell;
                pieces.Add(cell, piece);
            }

            if (pieces.Count != state.RemainingAnimals)
            {
                Debug.LogError($"[Gameplay] Scene has {pieces.Count} matching animal object(s), LevelData has {state.RemainingAnimals}.", this);
                return false;
            }

            IsReady = true;
            Debug.Log($"[Gameplay] Ready: level {level.levelId} '{level.levelName}', {pieces.Count} animal(s)" +
                      (HasMoveLimit ? $", move limit {MoveLimit}" : "") +
                      (HasTimeLimit ? $", time limit {TimeLimit:0}s" : "") + ".", this);
            return true;
        }

        /// <summary>Moves the piece. Returns false when the move is not possible.</summary>
        public bool TryMove(AnimalPiece piece, MoveDirection direction)
        {
            if (!IsPlaying || IsBusy || piece == null) return false;
            if (!pieces.TryGetValue(piece.GridPosition, out var registered) || registered != piece) return false;

            var result = state.Apply(piece.GridPosition, direction);
            if (!result.Moved)
            {
                piece.Bump(direction);
                MoveBlocked?.Invoke(piece, direction);
                Debug.Log($"[Gameplay] {result}", piece);
                return false;
            }

            MoveCount++;
            pieces.Remove(result.From);

            var waypoints = new List<Vector3> { boardManager.GridToWorld(result.To) };
            if (result.Exited)
            {
                // Leave through the gate, off the board edge. Never continue along the slide
                // direction: that cell may hold another animal.
                var outward = ExitOutwardDirection(result.To, direction);
                if (outward != Vector3.zero)
                    waypoints.Add(waypoints[0] + outward * boardManager.CellSize);
            }
            else
            {
                pieces.Add(result.To, piece);
                piece.GridPosition = result.To;
            }

            activeMoves++;
            StartCoroutine(piece.SlideRoutine(waypoints, moveSpeed * boardManager.CellSize, result.Exited, () =>
            {
                activeMoves--;
                if (IsLevelFailed || activeMoves > 0) return;
                CheckEndOfLevel();
            }));

            Debug.Log($"[Gameplay] Move {MoveCount}: {result}", piece);
            AnimalMoved?.Invoke(piece, result);
            return true;
        }

        private void CheckEndOfLevel()
        {
            if (state.IsCleared)
            {
                Debug.Log($"[Gameplay] Level complete in {MoveCount} move(s)!", this);
                LevelCompleted?.Invoke();
            }
            else if (HasMoveLimit && MoveCount >= MoveLimit) Fail("Out of moves!");
            else if (!state.HasAnyMove()) Fail("No animal can move!");
        }

        private void Fail(string reason)
        {
            if (IsLevelFailed || IsLevelComplete) return;
            IsLevelFailed = true;
            FailReason = reason;
            Debug.Log($"[Gameplay] Level failed: {reason}", this);
            LevelFailed?.Invoke(reason);
        }

        /// <summary>
        /// Direction from an exit cell to the outside of the board. Prefers the slide direction
        /// when it already points off the board (corner exits). Zero for an exit not on an edge.
        /// </summary>
        public Vector3 ExitOutwardDirection(GridPosition exitCell, MoveDirection slideDirection)
        {
            var step = slideDirection.ToGridOffset();
            var beyond = new GridPosition(exitCell.x + step.x, exitCell.y + step.y);
            if (!boardManager.IsInsideBoard(beyond)) return slideDirection.ToWorldVector();

            if (exitCell.y == boardManager.Height - 1) return Vector3.forward;
            if (exitCell.y == 0) return Vector3.back;
            if (exitCell.x == 0) return Vector3.left;
            if (exitCell.x == boardManager.Width - 1) return Vector3.right;
            return Vector3.zero;
        }
    }
}
