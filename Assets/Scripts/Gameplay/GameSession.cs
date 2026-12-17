using System;
using BlockOut.Board;
using BlockOut.Data;
using UnityEngine;

namespace BlockOut.Gameplay
{
    /// <summary>
    /// Plays the levels listed in the GameConfig in one scene: builds a level from its data,
    /// restarts it, and moves to the next one. Also frames the camera on the board.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameSession : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private BoardBuilder builder;
        [SerializeField] private GameplayController gameplay;
        [SerializeField] private Camera boardCamera;
        [Tooltip("Level shown first (0 = first level in the GameConfig).")]
        [Min(0)]
        [SerializeField] private int startLevelIndex;
        [Tooltip("Empty space around the board, in world units, when framing the camera.")]
        [SerializeField] private float cameraMargin = 0.6f;

        public event Action<int, LevelData> LevelLoaded;

        public GameConfig Config => config;
        public GameplayController Gameplay => gameplay;
        public int LevelIndex { get; private set; } = -1;
        public int LevelCount => config != null ? config.levels.Count : 0;
        public LevelData CurrentLevel => LevelIndex >= 0 && LevelIndex < LevelCount ? config.levels[LevelIndex] : null;
        public bool HasNextLevel => LevelIndex + 1 < LevelCount;
        public bool HasPreviousLevel => LevelIndex > 0;
        public BoardBuilder Builder => builder;

        /// <summary>The level shown first; the Editor previews it in the scene.</summary>
        public LevelData StartLevel => LevelCount == 0 ? null : config.levels[Mathf.Clamp(startLevelIndex, 0, LevelCount - 1)];

        private int lastScreenWidth, lastScreenHeight;

        private void Awake()
        {
            if (builder == null) builder = FindAnyObjectByType<BoardBuilder>();
            if (gameplay == null) gameplay = FindAnyObjectByType<GameplayController>();
            if (boardCamera == null) boardCamera = Camera.main;
        }

        /// <summary>Editor only: asset path of the level last clicked in the Project window.</summary>
        public const string EditorPreviewLevelKey = "BlockOut.PreviewLevelPath";

        private void Start()
        {
            LoadLevel(FirstLevelIndex());
        }

        /// <summary>Index of the level Play starts on.</summary>
        public int FirstLevelIndex()
        {
            // A level picked in the menu scene wins.
            if (GameLaunch.RequestedLevel >= 0)
            {
                int requested = GameLaunch.RequestedLevel;
                GameLaunch.RequestedLevel = -1;
                return requested;
            }
#if UNITY_EDITOR
            // Playing in the Editor starts on the level being previewed, when it is in the level list.
            var path = UnityEditor.SessionState.GetString(EditorPreviewLevelKey, "");
            if (!string.IsNullOrEmpty(path) && config != null)
            {
                var level = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelData>(path);
                int index = level != null ? config.levels.IndexOf(level) : -1;
                if (index >= 0) return index;
                if (level != null) Debug.LogWarning($"[GameSession] '{level.name}' is not in the GameConfig level list; starting on level {startLevelIndex + 1}.", this);
            }
#endif
            return startLevelIndex;
        }

        private void LateUpdate()
        {
            if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight) FrameCamera();
        }

        public bool LoadLevel(int index)
        {
            if (config == null || LevelCount == 0)
            {
                Debug.LogError("[GameSession] GameConfig has no levels.", this);
                return false;
            }
            index = Mathf.Clamp(index, 0, LevelCount - 1);
            var level = config.levels[index];
            if (level == null)
            {
                Debug.LogError($"[GameSession] Level slot {index} in the GameConfig is empty.", this);
                return false;
            }

            LevelIndex = index;
            var pieces = builder.Build(level);
            bool ok = gameplay.Setup(pieces);
            FrameCamera();
            LevelLoaded?.Invoke(LevelIndex, level);
            return ok;
        }

        private void OnEnable()
        {
            if (gameplay == null) gameplay = FindAnyObjectByType<GameplayController>();
            if (gameplay != null) gameplay.LevelCompleted += SaveProgress;
        }

        private void OnDisable()
        {
            if (gameplay != null) gameplay.LevelCompleted -= SaveProgress;
        }

        private void SaveProgress() => LevelProgress.MarkCleared(CurrentLevel, gameplay.MoveCount);

        public void Restart() => LoadLevel(LevelIndex);
        public void NextLevel() => LoadLevel(HasNextLevel ? LevelIndex + 1 : 0);
        public void PreviousLevel() => LoadLevel(LevelIndex - 1);

        /// <summary>Fits the whole board on screen for the current aspect ratio (landscape or portrait).</summary>
        public void FrameCamera()
        {
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            if (boardCamera == null || !boardCamera.orthographic || builder == null) return;

            var size = builder.BoardWorldSize;
            if (size == Vector2.zero) return;

            // Project the board corners into camera space and fit their extent.
            float halfW = 0f, halfH = 0f;
            var rot = Quaternion.Inverse(boardCamera.transform.rotation);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    for (int top = 0; top <= 1; top++)
                    {
                        var corner = new Vector3(sx * size.x / 2f, top == 1 ? 0.6f : -0.3f, sz * size.y / 2f);
                        var local = rot * corner;
                        halfW = Mathf.Max(halfW, Mathf.Abs(local.x));
                        halfH = Mathf.Max(halfH, Mathf.Abs(local.y));
                    }

            float aspect = Mathf.Max(0.1f, boardCamera.aspect);
            float needed = Mathf.Max(halfH + cameraMargin, (halfW + cameraMargin) / aspect);
            // Leave room for the top bar of the HUD.
            boardCamera.orthographicSize = needed * 1.12f;
        }
    }
}
