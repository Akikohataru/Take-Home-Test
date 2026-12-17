using System;
using System.Collections.Generic;
using BlockOut.Board;
using BlockOut.Data;
using UnityEngine;

namespace BlockOut.Gameplay
{
    /// <summary>
    /// Connects the scene's AnimalPieces to a BoardState built from the level's LevelData,
    /// applies moves and plays their animations.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameplayController : MonoBehaviour
    {
        [SerializeField] private BoardManager boardManager;
        [Tooltip("Slide speed in cells per second.")]
        [SerializeField] private float moveSpeed = 7f;

        private readonly Dictionary<GridPosition, AnimalPiece> pieces = new Dictionary<GridPosition, AnimalPiece>();
        private BoardState state;
        private int activeMoves;

        public event Action<AnimalPiece, SlideResult> AnimalMoved;
        public event Action LevelCompleted;

        public BoardState State => state;
        public bool IsReady { get; private set; }
        public bool IsBusy => activeMoves > 0;
        public bool IsLevelComplete => state != null && state.IsCleared;
        public int MoveCount { get; private set; }

        private void Start()
        {
            Setup();
        }

        public bool Setup()
        {
            IsReady = false;
            pieces.Clear();
            MoveCount = 0;

            if (boardManager == null) boardManager = FindAnyObjectByType<BoardManager>();
            if (boardManager == null)
            {
                Debug.LogError("[Gameplay] No BoardManager in the scene.", this);
                return false;
            }
            if (!boardManager.IsInitialized && !boardManager.Initialize()) return false;

            state = new BoardState(boardManager.LevelData);

            foreach (var piece in FindObjectsByType<AnimalPiece>())
            {
                if (!piece.gameObject.activeInHierarchy) continue;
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
            Debug.Log($"[Gameplay] Ready: {pieces.Count} animal(s) on the board.", this);
            return true;
        }

        /// <summary>Slides the piece. Returns false when the move is not possible.</summary>
        public bool TryMove(AnimalPiece piece, MoveDirection direction)
        {
            if (!IsReady || IsBusy || IsLevelComplete || piece == null) return false;
            if (!pieces.TryGetValue(piece.GridPosition, out var registered) || registered != piece) return false;

            var result = state.Apply(piece.GridPosition, direction);
            if (!result.Moved)
            {
                piece.Bump(direction);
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
                if (result.Exited && state.IsCleared)
                {
                    Debug.Log($"[Gameplay] Level complete in {MoveCount} move(s)!", this);
                    LevelCompleted?.Invoke();
                }
            }));

            Debug.Log($"[Gameplay] Move {MoveCount}: {result}", piece);
            AnimalMoved?.Invoke(piece, result);
            return true;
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
