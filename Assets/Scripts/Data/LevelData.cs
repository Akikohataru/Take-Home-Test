using System.Collections.Generic;
using UnityEngine;

namespace BlockOut.Data
{
    /// <summary>
    /// Static configuration of one level. One asset per level.
    /// Holds no player progress and no runtime state.
    /// </summary>
    [CreateAssetMenu(fileName = "Level_000", menuName = "Block Out/Level Data", order = 0)]
    public class LevelData : ScriptableObject
    {
        [Header("Identity")]
        [Min(1)] public int levelId = 1;
        public string levelName = "New Level";

        [Header("Board size (cells)")]
        [Min(1)] public int width = 5;
        [Min(1)] public int height = 5;

        [Header("Lose conditions (0 = off)")]
        [Tooltip("Seconds to clear the level. 0 = no time limit.")]
        [Min(0)] public float timeLimitSeconds = 0f;
        [Tooltip("Most moves allowed. 0 = no move limit.")]
        [Min(0)] public int moveLimit = 0;

        [Header("Content")]
        public List<AnimalSpawnData> animals = new List<AnimalSpawnData>();
        public List<ExitData> exits = new List<ExitData>();
        public List<GridPosition> obstacles = new List<GridPosition>();
    }
}
