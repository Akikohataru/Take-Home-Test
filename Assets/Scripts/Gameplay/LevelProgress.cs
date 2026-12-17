using BlockOut.Data;
using UnityEngine;

namespace BlockOut.Gameplay
{
    /// <summary>
    /// Which levels the player has cleared and their best move counts, saved with PlayerPrefs.
    /// Keyed by the level asset's name, so reordering the GameConfig list keeps progress.
    /// </summary>
    public static class LevelProgress
    {
        private const string ClearedKey = "BlockOut.Cleared.";
        private const string BestKey = "BlockOut.Best.";

        public static void MarkCleared(LevelData level, int moves)
        {
            if (level == null) return;
            PlayerPrefs.SetInt(ClearedKey + level.name, 1);
            int best = BestMoves(level);
            if (best == 0 || moves < best) PlayerPrefs.SetInt(BestKey + level.name, moves);
            PlayerPrefs.Save();
        }

        public static bool IsCleared(LevelData level) =>
            level != null && PlayerPrefs.GetInt(ClearedKey + level.name, 0) == 1;

        /// <summary>Fewest moves the level was cleared in, or 0 if never cleared.</summary>
        public static int BestMoves(LevelData level) =>
            level != null ? PlayerPrefs.GetInt(BestKey + level.name, 0) : 0;

        public static int ClearedCount(GameConfig config)
        {
            int n = 0;
            if (config != null) foreach (var l in config.levels) if (IsCleared(l)) n++;
            return n;
        }

        /// <summary>First level not cleared yet (the first level once all are cleared).</summary>
        public static int ContinueIndex(GameConfig config)
        {
            if (config == null) return 0;
            for (int i = 0; i < config.levels.Count; i++) if (!IsCleared(config.levels[i])) return i;
            return 0;
        }

        public static void Reset(GameConfig config)
        {
            if (config == null) return;
            foreach (var l in config.levels)
            {
                if (l == null) continue;
                PlayerPrefs.DeleteKey(ClearedKey + l.name);
                PlayerPrefs.DeleteKey(BestKey + l.name);
            }
            PlayerPrefs.Save();
        }
    }

    /// <summary>Hands the level picked in the menu scene to the game scene.</summary>
    public static class GameLaunch
    {
        /// <summary>Level index the game scene should start on, or -1 for its default.</summary>
        public static int RequestedLevel = -1;
        /// <summary>Set when returning to the menu should open the level select screen.</summary>
        public static bool OpenLevelSelect;
    }
}
