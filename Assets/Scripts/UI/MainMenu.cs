using BlockOut.Data;
using BlockOut.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static BlockOut.UI.UiFactory;

namespace BlockOut.UI
{
    /// <summary>
    /// The menu scene: title screen (Play / Continue, Select Level, Quit) and a level select screen
    /// with one card per level in the GameConfig. Picking a level opens the game scene on it.
    /// New levels added to the GameConfig appear here without code changes.
    /// </summary>
    [DisallowMultipleComponent]
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [Tooltip("Scene that plays the levels (must be in Build Settings).")]
        [SerializeField] private string gameSceneName = "Game";

        private static readonly Color VeilColor = new Color(1f, 0.98f, 0.86f, 0.72f);
        private static readonly Color CardColor = new Color(1f, 0.95f, 0.82f, 1f);
        private static readonly Color CardClearedColor = new Color(0.72f, 0.9f, 0.55f, 1f);
        private static readonly Color CardNextOutline = new Color(1f, 0.55f, 0.1f, 1f);
        private static readonly Color ClearedTextColor = new Color(0.18f, 0.45f, 0.12f, 1f);
        private static readonly Color MutedTextColor = new Color(0.5f, 0.42f, 0.35f, 1f);

        private GameObject titlePanel, levelSelectPanel;
        private Text playLabel, progressText;
        private Transform levelGrid;
        private SoundSettingsPanel soundPanel;

        public bool IsLevelSelectOpen => levelSelectPanel != null && levelSelectPanel.activeSelf;

        private void Awake()
        {
            EnsureEventSystem();
            BuildUi();
        }

        private void Start()
        {
            if (config == null || config.levels.Count == 0) Debug.LogError("[MainMenu] No GameConfig levels assigned.", this);
            if (GameLaunch.OpenLevelSelect) ShowLevelSelect();
            else ShowTitle();
            GameLaunch.OpenLevelSelect = false;
        }

        public void ShowTitle()
        {
            int cleared = LevelProgress.ClearedCount(config);
            playLabel.text = cleared == 0 ? "Play" : $"Continue  ·  Level {LevelProgress.ContinueIndex(config) + 1}";
            progressText.text = $"Levels cleared: {cleared} / {LevelCount}";
            titlePanel.SetActive(true);
            levelSelectPanel.SetActive(false);
        }

        public void ShowLevelSelect()
        {
            RebuildLevelGrid();
            titlePanel.SetActive(false);
            levelSelectPanel.SetActive(true);
        }

        public void PlayLevel(int index)
        {
            GameLaunch.RequestedLevel = Mathf.Clamp(index, 0, Mathf.Max(0, LevelCount - 1));
            SceneManager.LoadScene(gameSceneName);
        }

        private int LevelCount => config != null ? config.levels.Count : 0;

        private void OnPlay() => PlayLevel(LevelProgress.ContinueIndex(config));

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- UI construction ----------

        private void BuildUi()
        {
            var canvas = CreateCanvas(transform, "Menu Canvas");
            // A light veil: the scene behind stays visible as a backdrop.
            var root = CreateFullScreen(canvas.transform, "Veil", VeilColor).transform;

            // Title screen
            titlePanel = CreateFullScreen(root, "Title Screen");
            var t = titlePanel.transform;

            var title = CreateText(t, "Game Title", 96, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.text = "BLOCK OUT!";
            title.color = AccentColor;
            var shadow = title.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.3f, 0.15f, 0.05f, 0.6f);
            shadow.effectDistance = new Vector2(4, -4);
            Anchor(title, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(900, 120));

            var subtitle = CreateText(t, "Subtitle", 34, TextAnchor.MiddleCenter, FontStyle.Bold);
            subtitle.text = "Animal Sort Puzzle";
            Anchor(subtitle, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -185), new Vector2(900, 50));

            var play = CreateButton(t, "Play", OnPlay, out playLabel, 30);
            Anchor(play, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(380, 76));

            var select = CreateButton(t, "Select Level", ShowLevelSelect, 28);
            Anchor(select, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -84), new Vector2(380, 64));

            // Quitting means nothing in a browser, so WebGL builds have no Quit button.
            if (Application.platform != RuntimePlatform.WebGLPlayer)
            {
                var quit = CreateButton(t, "Quit", Quit, 26);
                Anchor(quit, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -166), new Vector2(240, 56));
            }

            soundPanel = SoundSettingsPanel.Create(canvas.transform);
            var sound = CreateButton(t, "Sound", soundPanel.Open, 22);
            Anchor(sound, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 24), new Vector2(150, 48));

            progressText = CreateText(t, "Progress", 24, TextAnchor.LowerCenter, FontStyle.Normal);
            Anchor(progressText, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 28), new Vector2(800, 40));

            // Level select screen
            levelSelectPanel = CreateFullScreen(root, "Level Select");
            var s = levelSelectPanel.transform;

            var selectTitle = CreateText(s, "Title", 60, TextAnchor.MiddleCenter, FontStyle.Bold);
            selectTitle.text = "Select Level";
            selectTitle.color = AccentColor;
            Anchor(selectTitle, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(900, 80));

            var gridGo = new GameObject("Level Grid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridGo.transform.SetParent(s, false);
            Anchor((RectTransform)gridGo.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1160, 440));
            var grid = gridGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(200, 140);
            grid.spacing = new Vector2(24, 24);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.childAlignment = TextAnchor.UpperCenter;
            levelGrid = gridGo.transform;

            var back = CreateButton(s, "< Back", ShowTitle);
            Anchor(back, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(200, 58));
        }

        /// <summary>One card per level in the GameConfig, rebuilt each time so progress is current.</summary>
        private void RebuildLevelGrid()
        {
            for (int i = levelGrid.childCount - 1; i >= 0; i--) Destroy(levelGrid.GetChild(i).gameObject);
            if (config == null) return;

            int next = LevelProgress.ContinueIndex(config);
            for (int i = 0; i < config.levels.Count; i++)
            {
                var level = config.levels[i];
                if (level == null) continue;
                int index = i;
                bool cleared = LevelProgress.IsCleared(level);

                var card = new GameObject($"Level {i + 1} Card", typeof(RectTransform), typeof(Image), typeof(Button));
                card.transform.SetParent(levelGrid, false);
                card.GetComponent<Image>().color = cleared ? CardClearedColor : CardColor;
                card.GetComponent<Button>().onClick.AddListener(() =>
                {
                    BlockOut.Audio.AudioManager.Play(BlockOut.Audio.Sfx.ButtonClick);
                    PlayLevel(index);
                });
                if (i == next && !cleared)
                {
                    var outline = card.AddComponent<Outline>();
                    outline.effectColor = CardNextOutline;
                    outline.effectDistance = new Vector2(5, -5);
                }

                var number = CreateText(card.transform, "Number", 52, TextAnchor.MiddleCenter, FontStyle.Bold);
                number.text = (i + 1).ToString();
                Anchor(number, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(190, 64));

                var nameText = CreateText(card.transform, "Name", 20, TextAnchor.MiddleCenter, FontStyle.Bold);
                nameText.text = level.levelName;
                Anchor(nameText, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(190, 28));

                var status = CreateText(card.transform, "Status", 18, TextAnchor.MiddleCenter, FontStyle.Normal);
                int best = LevelProgress.BestMoves(level);
                status.text = cleared ? (best > 0 ? $"Best: {best} moves" : "Cleared") : "Not cleared";
                status.color = cleared ? ClearedTextColor : MutedTextColor;
                Anchor(status, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -102), new Vector2(190, 26));
            }
        }
    }
}
