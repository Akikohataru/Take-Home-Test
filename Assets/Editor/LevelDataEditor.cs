using System.Text;
using BlockOut.Board;
using BlockOut.Data;
using BlockOut.Gameplay;
using UnityEditor;
using UnityEngine;

namespace BlockOut.EditorTools
{
    /// <summary>
    /// LevelData inspector: a board preview, and buttons to validate the level and find the
    /// minimum number of moves with the solver.
    /// </summary>
    [CustomEditor(typeof(LevelData))]
    public class LevelDataEditor : Editor
    {
        private string report;
        private MessageType reportType = MessageType.None;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var level = (LevelData)target;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Board preview (top row = top of the board)", EditorStyles.boldLabel);
            DrawGrid(level);
            EditorGUILayout.HelpBox("UPPER = animal, lower = its exit, # = obstacle. Click this asset in the Project window to see it in Game.unity.", MessageType.None);

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Validate"))
                {
                    var v = LevelValidator.Validate(level);
                    report = v.ToString();
                    reportType = v.IsValid ? MessageType.Info : MessageType.Error;
                }
                if (GUILayout.Button("Solve (minimum moves)"))
                {
                    report = LevelTools.SolveReport(level, out bool ok);
                    reportType = ok ? MessageType.Info : MessageType.Error;
                }
            }
            if (!string.IsNullOrEmpty(report)) EditorGUILayout.HelpBox(report, reportType);
        }

        /// <summary>One fixed-size box per cell, so the grid lines up with any font.</summary>
        private static void DrawGrid(LevelData level)
        {
            var lines = LevelTools.Preview(level).Split('\n');
            var style = new GUIStyle(EditorStyles.helpBox) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            for (int r = 0; r < lines.Length - 1; r++) // last line is the legend
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var row = lines[r];
                    for (int i = 1; i < row.Length; i += 2)
                        GUILayout.Label(row[i].ToString(), style, GUILayout.Width(24), GUILayout.Height(20));
                    GUILayout.FlexibleSpace();
                }
            }
        }
    }

    public static class LevelTools
    {
        private const int StepsPerMove = 1;

        /// <summary>Validates and solves every level in every GameConfig, and logs a table.</summary>
        [MenuItem("Block Out/Check All Levels")]
        public static void CheckAllLevels()
        {
            var sb = new StringBuilder("[Block Out] Level check\n");
            bool allOk = true;
            foreach (var guid in AssetDatabase.FindAssets("t:GameConfig"))
            {
                var config = AssetDatabase.LoadAssetAtPath<GameConfig>(AssetDatabase.GUIDToAssetPath(guid));
                sb.AppendLine($"{config.name}: {config.levels.Count} level(s)");
                for (int i = 0; i < config.levels.Count; i++)
                {
                    var level = config.levels[i];
                    if (level == null) { sb.AppendLine($"  #{i + 1}: EMPTY SLOT"); allOk = false; continue; }
                    string line = SolveReport(level, out bool ok);
                    allOk &= ok;
                    sb.AppendLine($"  #{i + 1} {level.name} '{level.levelName}' ({level.width}x{level.height}, {level.animals.Count} animals): {line.Replace("\n", " ")}");
                }
            }
            if (allOk) Debug.Log(sb.ToString());
            else Debug.LogError(sb.ToString());
        }

        public static string SolveReport(LevelData level, out bool ok)
        {
            var v = LevelValidator.Validate(level);
            if (!v.IsValid) { ok = false; return v.ToString(); }

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var r = LevelSolver.Solve(level, StepsPerMove);
            sw.Stop();
            ok = r.Solvable;
            var text = $"{r} ({sw.ElapsedMilliseconds} ms)";
            if (r.Solvable && level.moveLimit > 0)
            {
                if (r.MinMoves > level.moveLimit) { ok = false; text += $"\nMove limit {level.moveLimit} is BELOW the minimum: the level cannot be won."; }
                else text += $"\nMove limit {level.moveLimit} leaves {level.moveLimit - r.MinMoves} spare move(s).";
            }
            if (r.Solvable)
            {
                var moves = new StringBuilder("\nSolution: ");
                foreach (var m in r.Moves) moves.Append(m).Append(", ");
                text += moves.ToString().TrimEnd(',', ' ');
            }
            return text;
        }

        public static string Preview(LevelData level)
        {
            if (level == null || level.width <= 0 || level.height <= 0) return "";
            var grid = new string[level.width, level.height];
            for (int x = 0; x < level.width; x++)
                for (int y = 0; y < level.height; y++) grid[x, y] = " .";
            void Put(GridPosition p, string s) { if (p.IsInsideBounds(level.width, level.height)) grid[p.x, p.y] = s; }
            if (level.obstacles != null) foreach (var o in level.obstacles) Put(o, " #");
            if (level.exits != null) foreach (var e in level.exits) Put(e.gridPosition, " " + char.ToLower(e.acceptedSpecies.ToString()[0]));
            if (level.animals != null) foreach (var a in level.animals) Put(a.gridPosition, " " + a.species.ToString()[0]);

            var sb = new StringBuilder();
            for (int y = level.height - 1; y >= 0; y--)
            {
                for (int x = 0; x < level.width; x++) sb.Append(grid[x, y]);
                if (y > 0) sb.Append('\n');
            }
            sb.Append("\nUPPER = animal, lower = its exit, # = obstacle");
            return sb.ToString();
        }
    }
}
