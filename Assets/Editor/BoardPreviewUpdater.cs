using System.Collections.Generic;
using BlockOut.Board;
using BlockOut.Data;
using BlockOut.Gameplay;
using UnityEditor;
using UnityEngine;

namespace BlockOut.EditorTools
{
    /// <summary>
    /// Keeps the board in open scenes in sync with the data. Click a LevelData asset in the Project
    /// window and the scene shows that level, redrawn as soon as its data changes; Play then starts
    /// on it. Until a level is clicked, the GameSession's start level is shown.
    /// The preview is never saved into the scene and is removed when Play Mode starts.
    /// </summary>
    [InitializeOnLoad]
    public static class BoardPreviewUpdater
    {
        private const double PollSeconds = 0.25;
        private static readonly Dictionary<BoardBuilder, string> drawn = new Dictionary<BoardBuilder, string>();
        private static double nextPoll;

        static BoardPreviewUpdater()
        {
            EditorApplication.update += Poll;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            Selection.selectionChanged += OnSelectionChanged;
        }

        /// <summary>The level being previewed, chosen by clicking it; null = the start level.</summary>
        public static LevelData SelectedLevel
        {
            get
            {
                var path = SessionState.GetString(GameSession.EditorPreviewLevelKey, "");
                return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<LevelData>(path);
            }
            set => SessionState.SetString(GameSession.EditorPreviewLevelKey, value == null ? "" : AssetDatabase.GetAssetPath(value));
        }

        [MenuItem("Block Out/Refresh Board Preview")]
        public static void RefreshAll()
        {
            drawn.Clear();
            nextPoll = 0;
            Poll();
        }

        [MenuItem("Block Out/Preview Start Level")]
        public static void PreviewStartLevel()
        {
            SelectedLevel = null;
            RefreshAll();
        }

        private static void OnSelectionChanged()
        {
            if (!(Selection.activeObject is LevelData level) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SelectedLevel == level) return;
            SelectedLevel = level;
            RefreshAll();
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode)
            {
                foreach (var b in Object.FindObjectsByType<BoardBuilder>()) b.ClearPreview();
                drawn.Clear();
            }
            else if (change == PlayModeStateChange.EnteredEditMode) drawn.Clear();
        }

        private static void Poll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + PollSeconds;

            foreach (var session in Object.FindObjectsByType<GameSession>())
            {
                var builder = session.Builder;
                if (builder == null) continue;
                var level = SelectedLevel != null ? SelectedLevel : session.StartLevel;
                string signature = level == null ? "none"
                    : level.name + "|" + EditorJsonUtility.ToJson(level) + "|" + (builder.Config != null ? EditorJsonUtility.ToJson(builder.Config) : "");
                if (drawn.TryGetValue(builder, out var last) && last == signature) continue;

                drawn[builder] = signature;
                if (level == null) { builder.ClearPreview(); continue; }

                var validation = LevelValidator.Validate(level);
                if (!validation.IsValid) Debug.LogWarning($"[Board Preview] {validation}", level);
                builder.BuildPreview(level);
                SceneView.RepaintAll();
            }
        }
    }
}
