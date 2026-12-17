using System.Collections.Generic;
using BlockOut.Data;

namespace BlockOut.Gameplay
{
    /// <summary>One move of a solution: the animal on <see cref="From"/> moves in <see cref="Direction"/>.</summary>
    public struct SolverMove
    {
        public GridPosition From;
        public MoveDirection Direction;
        public override string ToString() => $"{From} {Direction}";
    }

    public class SolverResult
    {
        /// <summary>A solution was found.</summary>
        public bool Solvable;
        /// <summary>The search finished: when not Solvable, the level has no solution at all.</summary>
        public bool Complete;
        /// <summary>Fewest moves that clear the level (valid when Solvable).</summary>
        public int MinMoves;
        public List<SolverMove> Moves = new List<SolverMove>();
        public int StatesExplored;

        public override string ToString()
        {
            if (Solvable) return $"Solvable in {MinMoves} moves (minimum). {StatesExplored} states explored.";
            return Complete
                ? $"NOT solvable: every reachable position was checked ({StatesExplored} states)."
                : $"Unknown: stopped after {StatesExplored} states without finding a solution.";
        }
    }

    /// <summary>
    /// Finds the minimum number of moves that clears a level, using the same rules as the game
    /// (<see cref="BoardState"/>). A* search: each move takes an animal at most one exit closer when
    /// animals move one cell, so "sum of distances to the nearest matching exit" never overestimates
    /// and the first solution found is the shortest. With sliding moves the estimate is
    /// "animals left" (each needs at least one move).
    /// </summary>
    public static class LevelSolver
    {
        private class Node
        {
            public BoardState State;
            public string Parent;
            public SolverMove Move;
            public int Cost;
        }

        public static SolverResult Solve(LevelData level, int stepsPerMove = 1, int maxStates = 500000)
        {
            var result = new SolverResult();
            if (level == null) return result;

            var start = new BoardState(level, stepsPerMove);
            var exits = new List<ExitData>(start.Exits);
            var nodes = new Dictionary<string, Node>();
            var buckets = new List<List<string>>();
            int minBucket = 0;

            string startKey = start.StateKey();
            nodes[startKey] = new Node { State = start, Cost = 0 };
            Push(buckets, Estimate(start, exits), startKey);

            while (true)
            {
                while (minBucket < buckets.Count && (buckets[minBucket] == null || buckets[minBucket].Count == 0)) minBucket++;
                if (minBucket >= buckets.Count) { result.Complete = true; break; }
                if (result.StatesExplored >= maxStates) break;

                var bucket = buckets[minBucket];
                string key = bucket[bucket.Count - 1];
                bucket.RemoveAt(bucket.Count - 1);
                var node = nodes[key];
                if (node.Cost + Estimate(node.State, exits) != minBucket) continue; // stale entry
                result.StatesExplored++;

                if (node.State.IsCleared)
                {
                    result.Solvable = true;
                    result.Complete = true;
                    result.MinMoves = node.Cost;
                    for (var k = key; nodes[k].Parent != null; k = nodes[k].Parent) result.Moves.Add(nodes[k].Move);
                    result.Moves.Reverse();
                    break;
                }

                var cells = new List<GridPosition>();
                foreach (var kv in node.State.Animals) cells.Add(kv.Key);
                foreach (var cell in cells)
                    foreach (var direction in MoveDirectionExtensions.All)
                    {
                        if (!node.State.Preview(cell, direction).Moved) continue;
                        var next = node.State.Clone();
                        next.Apply(cell, direction);
                        string nextKey = next.StateKey();
                        int cost = node.Cost + 1;
                        if (nodes.TryGetValue(nextKey, out var known) && known.Cost <= cost) continue;
                        nodes[nextKey] = new Node { State = next, Parent = key, Move = new SolverMove { From = cell, Direction = direction }, Cost = cost };
                        int f = cost + Estimate(next, exits);
                        Push(buckets, f, nextKey);
                        if (f < minBucket) minBucket = f;
                    }
            }
            return result;
        }

        private static int Estimate(BoardState state, List<ExitData> exits)
        {
            if (state.MaxStepsPerMove != 1) return state.RemainingAnimals;
            int total = 0;
            foreach (var kv in state.Animals)
            {
                int best = int.MaxValue;
                foreach (var e in exits)
                {
                    if (!e.Accepts(kv.Value)) continue;
                    int d = System.Math.Abs(e.gridPosition.x - kv.Key.x) + System.Math.Abs(e.gridPosition.y - kv.Key.y);
                    if (d < best) best = d;
                }
                total += best == int.MaxValue ? 1000 : best;
            }
            return total;
        }

        private static void Push(List<List<string>> buckets, int f, string key)
        {
            while (buckets.Count <= f) buckets.Add(null);
            if (buckets[f] == null) buckets[f] = new List<string>();
            buckets[f].Add(key);
        }
    }
}
