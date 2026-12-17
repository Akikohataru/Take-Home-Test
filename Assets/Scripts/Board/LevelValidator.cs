using System.Collections.Generic;
using System.Text;
using BlockOut.Data;

namespace BlockOut.Board
{
    /// <summary>Outcome of validating a LevelData asset.</summary>
    public class LevelValidationResult
    {
        public readonly List<string> Errors = new List<string>();
        public bool IsValid => Errors.Count == 0;

        public void AddError(string message) => Errors.Add(message);

        public override string ToString()
        {
            if (IsValid) return "Level is valid.";
            var sb = new StringBuilder();
            sb.Append(Errors.Count).Append(" validation error(s):");
            foreach (var e in Errors) sb.Append("\n - ").Append(e);
            return sb.ToString();
        }
    }

    /// <summary>
    /// Structural checks on a LevelData before it is used.
    /// Does not check solvability or deadlocks.
    /// </summary>
    public static class LevelValidator
    {
        public static LevelValidationResult Validate(LevelData level)
        {
            var result = new LevelValidationResult();

            // 1. Not null
            if (level == null)
            {
                result.AddError("LevelData is null.");
                return result;
            }

            string tag = $"Level '{level.name}'";

            // 2. Level ID
            if (level.levelId <= 0)
                result.AddError($"{tag}: levelId must be greater than 0 (is {level.levelId}).");

            // 3. Board size
            bool sizeValid = level.width > 0 && level.height > 0;
            if (!sizeValid)
                result.AddError($"{tag}: board size must be greater than zero (is {level.width}x{level.height}).");

            // 4-5. Lists
            if (level.animals == null) result.AddError($"{tag}: animals list is null.");
            if (level.exits == null) result.AddError($"{tag}: exits list is null.");

            // Occupancy map: cell -> description of what is there
            var animalCells = new Dictionary<GridPosition, string>();
            var exitCells = new Dictionary<GridPosition, string>();
            var exitSpecies = new HashSet<AnimalSpecies>();

            // Animals: 6 (bounds), 9 (animal/animal overlap)
            if (level.animals != null)
            {
                for (int i = 0; i < level.animals.Count; i++)
                {
                    var a = level.animals[i];
                    if (a == null) { result.AddError($"{tag}: animals[{i}] is null."); continue; }
                    string desc = $"animals[{i}] ({a.species}) at {a.gridPosition}";
                    if (sizeValid && !a.gridPosition.IsInsideBounds(level.width, level.height))
                        result.AddError($"{tag}: {desc} is outside the {level.width}x{level.height} board.");
                    if (animalCells.TryGetValue(a.gridPosition, out var other))
                        result.AddError($"{tag}: {desc} overlaps {other}.");
                    else
                        animalCells.Add(a.gridPosition, desc);
                }
            }

            // Exits: 7 (bounds), 10 (exit/exit overlap), 11 (animal/exit overlap)
            if (level.exits != null)
            {
                for (int i = 0; i < level.exits.Count; i++)
                {
                    var e = level.exits[i];
                    if (e == null) { result.AddError($"{tag}: exits[{i}] is null."); continue; }
                    string desc = $"exits[{i}] ({e.acceptedSpecies} exit) at {e.gridPosition}";
                    if (sizeValid && !e.gridPosition.IsInsideBounds(level.width, level.height))
                        result.AddError($"{tag}: {desc} is outside the {level.width}x{level.height} board.");
                    if (exitCells.TryGetValue(e.gridPosition, out var otherExit))
                        result.AddError($"{tag}: {desc} overlaps {otherExit}.");
                    else
                        exitCells.Add(e.gridPosition, desc);
                    if (animalCells.TryGetValue(e.gridPosition, out var animal))
                        result.AddError($"{tag}: {desc} overlaps {animal}.");
                    exitSpecies.Add(e.acceptedSpecies);
                }
            }

            // Obstacles: 8 (bounds), 12 (overlap with animal or exit)
            if (level.obstacles != null)
            {
                for (int i = 0; i < level.obstacles.Count; i++)
                {
                    var o = level.obstacles[i];
                    string desc = $"obstacles[{i}] at {o}";
                    if (sizeValid && !o.IsInsideBounds(level.width, level.height))
                        result.AddError($"{tag}: {desc} is outside the {level.width}x{level.height} board.");
                    if (animalCells.TryGetValue(o, out var animal))
                        result.AddError($"{tag}: {desc} overlaps {animal}.");
                    if (exitCells.TryGetValue(o, out var exit))
                        result.AddError($"{tag}: {desc} overlaps {exit}.");
                }
            }

            // 13. Every animal species has a matching exit
            if (level.animals != null && level.exits != null)
            {
                var reported = new HashSet<AnimalSpecies>();
                foreach (var a in level.animals)
                {
                    if (a == null || exitSpecies.Contains(a.species) || !reported.Add(a.species)) continue;
                    result.AddError($"{tag}: species {a.species} has no matching exit.");
                }
            }

            return result;
        }
    }
}
