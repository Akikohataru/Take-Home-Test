using System.Collections.Generic;
using BlockOut.Data;

namespace BlockOut.Gameplay
{
    /// <summary>Outcome of sliding one animal.</summary>
    public struct SlideResult
    {
        public GridPosition From;
        /// <summary>Final cell. When Exited, this is the exit cell.</summary>
        public GridPosition To;
        public MoveDirection Direction;
        public AnimalSpecies Species;
        public int Steps;
        public bool Exited;
        public bool Moved => Steps > 0;

        public override string ToString()
        {
            if (!Moved) return $"{Species} {From} {Direction}: blocked";
            return $"{Species} {From} {Direction} -> " + (Exited ? $"EXIT {To}" : To.ToString());
        }
    }

    /// <summary>
    /// Runtime board occupancy and slide rules, independent of GameObjects.
    /// An animal slides until the next cell is outside the board, an obstacle, another animal,
    /// or an exit. A matching exit takes the animal off the board; any other exit blocks it.
    /// </summary>
    public class BoardState
    {
        private readonly Dictionary<GridPosition, AnimalSpecies> animals = new Dictionary<GridPosition, AnimalSpecies>();
        private readonly Dictionary<GridPosition, ExitData> exits = new Dictionary<GridPosition, ExitData>();
        private readonly HashSet<GridPosition> obstacles = new HashSet<GridPosition>();

        public int Width { get; }
        public int Height { get; }
        public int RemainingAnimals => animals.Count;
        public bool IsCleared => animals.Count == 0;

        public BoardState(LevelData level)
        {
            Width = level.width;
            Height = level.height;
            foreach (var a in level.animals) animals[a.gridPosition] = a.species;
            foreach (var e in level.exits) exits[e.gridPosition] = e;
            if (level.obstacles != null) foreach (var o in level.obstacles) obstacles.Add(o);
        }

        public bool TryGetAnimal(GridPosition position, out AnimalSpecies species) => animals.TryGetValue(position, out species);

        public IEnumerable<KeyValuePair<GridPosition, AnimalSpecies>> Animals => animals;

        /// <summary>Computes a slide without changing the board.</summary>
        public SlideResult Preview(GridPosition from, MoveDirection direction)
        {
            var result = new SlideResult { From = from, To = from, Direction = direction };
            if (!animals.TryGetValue(from, out var species)) return result;
            result.Species = species;

            var step = direction.ToGridOffset();
            var current = from;
            while (true)
            {
                var next = new GridPosition(current.x + step.x, current.y + step.y);
                if (!next.IsInsideBounds(Width, Height)) break;
                if (obstacles.Contains(next) || animals.ContainsKey(next)) break;
                if (exits.TryGetValue(next, out var exit))
                {
                    if (exit.Accepts(species))
                    {
                        current = next;
                        result.Steps++;
                        result.Exited = true;
                    }
                    break; // wrong exit acts as an obstacle
                }
                current = next;
                result.Steps++;
            }

            result.To = current;
            return result;
        }

        /// <summary>Performs a slide and updates the board.</summary>
        public SlideResult Apply(GridPosition from, MoveDirection direction)
        {
            var result = Preview(from, direction);
            if (!result.Moved) return result;
            animals.Remove(from);
            if (!result.Exited) animals[result.To] = result.Species;
            return result;
        }
    }
}
