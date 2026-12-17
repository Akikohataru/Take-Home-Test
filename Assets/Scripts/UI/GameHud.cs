using BlockOut.Data;
using BlockOut.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static BlockOut.UI.UiFactory;

namespace BlockOut.UI
{
    /// <summary>
    /// Builds the in-game UI from code: level title, move and time counters, Menu / Prev / Restart /
    /// Next buttons, and a win / lose panel. Menu goes back to the menu scene.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameHud : MonoBehaviour
    {
        [SerializeField] private GameSession session;
        [Tooltip("Scene with the main menu and level select (must be in Build Settings).")]
        [SerializeField] private string menuSceneName = "GameScene";

        private Text titleText, movesText, timeText, hintText;
        private Text resultTitle, resultBody;
        private GameObject resultPanel;
        private Button prevButton, nextButton, resultPrimary, resultSecondary;
        private Text resultPrimaryLabel;
        private bool lastWasWin;

        private GameplayController Gameplay => session != null ? session.Gameplay : null;

        private void Awake()
        {
            if (session == null) session = FindAnyObjectByType<GameSession>();
            EnsureEventSystem();
            BuildUi();
        }

        private void OnEnable()
        {
            if (session == null) return;
            session.LevelLoaded += OnLevelLoaded;
            if (session.Gameplay != null)
            {
                session.Gameplay.LevelCompleted += OnLevelCompleted;
                session.Gameplay.LevelFailed += OnLevelFailed;
            }
        }

        private void OnDisable()
        {
            if (session == null) return;
            session.LevelLoaded -= OnLevelLoaded;
            if (session.Gameplay != null)
            {
                session.Gameplay.LevelCompleted -= OnLevelCompleted;
                session.Gameplay.LevelFailed -= OnLevelFailed;
            }
        }

        private void Update()
        {
            var g = Gameplay;
            if (g == null || !g.IsReady) return;

            movesText.text = g.HasMoveLimit ? $"Moves  {g.MoveCount} / {g.MoveLimit}" : $"Moves  {g.MoveCount}";
            movesText.color = g.HasMoveLimit && g.MoveLimit - g.MoveCount <= 3 ? WarningColor : TextColor;

            timeText.gameObject.SetActive(g.HasTimeLimit);
            if (g.HasTimeLimit)
            {
                int seconds = Mathf.CeilToInt(g.TimeRemaining);
                timeText.text = $"Time  {seconds / 60}:{seconds % 60:00}";
                timeText.color = g.TimeRemaining <= 10f ? WarningColor : TextColor;
            }
        }

        public void OpenMainMenu() => LoadMenu(false);
        public void OpenLevelSelect() => LoadMenu(true);

        private void LoadMenu(bool levelSelect)
        {
            GameLaunch.OpenLevelSelect = levelSelect;
            SceneManager.LoadScene(menuSceneName);
        }

        // ---------- Events ----------

        private void OnLevelLoaded(int index, LevelData level)
        {
            titleText.text = $"Level {index + 1}/{session.LevelCount}  ·  {level.levelName}";
            prevButton.interactable = session.HasPreviousLevel;
            nextButton.interactable = session.HasNextLevel;
            resultPanel.SetActive(false);
            hintText.gameObject.SetActive(index == 0);
        }

        private void OnLevelCompleted()
        {
            lastWasWin = true;
            var g = Gameplay;
            resultTitle.text = session.HasNextLevel ? "Level Complete!" : "All Levels Cleared!";
            resultBody.text = $"Solved in {g.MoveCount} moves.";
            resultPrimaryLabel.text = session.HasNextLevel ? "Next Level" : "Play from Level 1";
            resultSecondary.gameObject.SetActive(true);
            ((RectTransform)resultPrimary.transform).anchoredPosition = new Vector2(110, 100);
            resultPanel.SetActive(true);
        }

        private void OnLevelFailed(string reason)
        {
            lastWasWin = false;
            resultTitle.text = "Level Failed";
            resultBody.text = reason;
            resultPrimaryLabel.text = "Try Again";
            resultSecondary.gameObject.SetActive(false);
            ((RectTransform)resultPrimary.transform).anchoredPosition = new Vector2(0, 100); // alone: centred
            resultPanel.SetActive(true);
        }

        private void OnResultPrimary()
        {
            if (lastWasWin) session.NextLevel();
            else session.Restart();
        }

        // ---------- UI construction ----------

        private void BuildUi()
        {
            var root = CreateCanvas(transform, "HUD Canvas").transform;

            // Top bar
            titleText = CreateText(root, "Title", 30, TextAnchor.UpperLeft, FontStyle.Bold);
            Anchor(titleText, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -18), new Vector2(660, 44));

            movesText = CreateText(root, "Moves", 26, TextAnchor.UpperLeft, FontStyle.Bold);
            Anchor(movesText, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -62), new Vector2(320, 36));

            timeText = CreateText(root, "Time", 26, TextAnchor.UpperLeft, FontStyle.Bold);
            Anchor(timeText, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -98), new Vector2(320, 36));

            nextButton = CreateButton(root, "Next >", session.NextLevel);
            Anchor(nextButton, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -18), new Vector2(120, 52));
            var restart = CreateButton(root, "Restart", session.Restart);
            Anchor(restart, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-156, -18), new Vector2(140, 52));
            prevButton = CreateButton(root, "< Prev", session.PreviousLevel);
            Anchor(prevButton, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-308, -18), new Vector2(120, 52));
            var menu = CreateButton(root, "Menu", OpenMainMenu);
            Anchor(menu, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -82), new Vector2(120, 46));
            var soundPanel = SoundSettingsPanel.Create(root);
            var sound = CreateButton(root, "Sound", soundPanel.Open);
            Anchor(sound, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-156, -82), new Vector2(140, 46));

            hintText = CreateText(root, "Hint", 24, TextAnchor.LowerCenter, FontStyle.Normal);
            Anchor(hintText, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(1100, 64));
            hintText.text = "Drag an animal to move it one cell. Lead every animal out through the gate of its colour.";

            // Result panel
            resultPanel = CreateFullScreen(root, "Result Panel", new Color(0, 0, 0, 0.35f));

            var box = CreatePanel(resultPanel.transform, "Box", PanelColor);
            Anchor(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 360));

            resultTitle = CreateText(box.transform, "Result Title", 44, TextAnchor.MiddleCenter, FontStyle.Bold);
            resultTitle.color = Color.white;
            Anchor(resultTitle, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(480, 60));

            resultBody = CreateText(box.transform, "Result Body", 26, TextAnchor.MiddleCenter, FontStyle.Normal);
            resultBody.color = new Color(1f, 0.92f, 0.8f);
            Anchor(resultBody, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(480, 50));

            resultPrimary = CreateButton(box.transform, "Next Level", OnResultPrimary, out resultPrimaryLabel);
            resultPrimary.name = "Primary Button"; // its label changes (Next Level / Try Again)
            Anchor(resultPrimary, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(110, 100), new Vector2(210, 60));
            resultSecondary = CreateButton(box.transform, "Replay", session.Restart);
            resultSecondary.name = "Secondary Button";
            Anchor(resultSecondary, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-110, 100), new Vector2(180, 60));
            var levels = CreateButton(box.transform, "Level Select", OpenLevelSelect);
            Anchor(levels, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(210, 52));

            resultPanel.SetActive(false);
        }
    }
}
