using BlockOut.Data;
using BlockOut.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BlockOut.UI
{
    /// <summary>
    /// Builds the in-game UI from code: level title, move and time counters, Restart / Prev / Next
    /// buttons, and a win / lose panel. Needs no UI prefabs or imported fonts.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameHud : MonoBehaviour
    {
        [SerializeField] private GameSession session;

        private static readonly Color PanelColor = new Color(0.16f, 0.12f, 0.09f, 0.88f);
        private static readonly Color ButtonColor = new Color(1f, 0.62f, 0.22f, 1f);
        private static readonly Color ButtonTextColor = new Color(0.2f, 0.12f, 0.05f, 1f);
        private static readonly Color TextColor = new Color(0.25f, 0.17f, 0.1f, 1f);
        private static readonly Color WarningColor = new Color(0.85f, 0.2f, 0.15f, 1f);

        private Font font;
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
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
            ((RectTransform)resultPrimary.transform).anchoredPosition = new Vector2(110, 30);
            resultPanel.SetActive(true);
        }

        private void OnLevelFailed(string reason)
        {
            lastWasWin = false;
            resultTitle.text = "Level Failed";
            resultBody.text = reason;
            resultPrimaryLabel.text = "Try Again";
            resultSecondary.gameObject.SetActive(false);
            ((RectTransform)resultPrimary.transform).anchoredPosition = new Vector2(0, 30); // alone: centred
            resultPanel.SetActive(true);
        }

        private void OnResultPrimary()
        {
            if (lastWasWin) session.NextLevel();
            else session.Restart();
        }

        // ---------- UI construction ----------

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(es);
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            var root = canvasGo.transform;

            // Top bar
            titleText = CreateText(root, "Title", 30, TextAnchor.UpperLeft, FontStyle.Bold);
            Anchor(titleText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -18), new Vector2(700, 44));

            movesText = CreateText(root, "Moves", 26, TextAnchor.UpperLeft, FontStyle.Bold);
            Anchor(movesText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -62), new Vector2(320, 36));

            timeText = CreateText(root, "Time", 26, TextAnchor.UpperLeft, FontStyle.Bold);
            Anchor(timeText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -98), new Vector2(320, 36));

            nextButton = CreateButton(root, "Next >", session.NextLevel, out _);
            Anchor((RectTransform)nextButton.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -18), new Vector2(120, 52));
            var restart = CreateButton(root, "Restart", session.Restart, out _);
            Anchor((RectTransform)restart.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-156, -18), new Vector2(140, 52));
            prevButton = CreateButton(root, "< Prev", session.PreviousLevel, out _);
            Anchor((RectTransform)prevButton.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-308, -18), new Vector2(120, 52));

            hintText = CreateText(root, "Hint", 24, TextAnchor.LowerCenter, FontStyle.Normal);
            Anchor(hintText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(1100, 64));
            hintText.text = "Drag an animal to move it one cell. Lead every animal out through the gate of its colour.";

            // Result panel
            resultPanel = new GameObject("Result Panel", typeof(RectTransform), typeof(Image));
            resultPanel.transform.SetParent(root, false);
            var dim = (RectTransform)resultPanel.transform;
            dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one; dim.offsetMin = dim.offsetMax = Vector2.zero;
            resultPanel.GetComponent<Image>().color = new Color(0, 0, 0, 0.35f);

            var box = new GameObject("Box", typeof(RectTransform), typeof(Image));
            box.transform.SetParent(resultPanel.transform, false);
            box.GetComponent<Image>().color = PanelColor;
            Anchor((RectTransform)box.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 300));

            resultTitle = CreateText(box.transform, "Result Title", 44, TextAnchor.MiddleCenter, FontStyle.Bold);
            resultTitle.color = Color.white;
            Anchor(resultTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(480, 60));

            resultBody = CreateText(box.transform, "Result Body", 26, TextAnchor.MiddleCenter, FontStyle.Normal);
            resultBody.color = new Color(1f, 0.92f, 0.8f);
            Anchor(resultBody.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(480, 50));

            resultPrimary = CreateButton(box.transform, "Next Level", OnResultPrimary, out resultPrimaryLabel);
            resultPrimary.name = "Primary Button"; // its label changes (Next Level / Try Again)
            Anchor((RectTransform)resultPrimary.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(110, 30), new Vector2(210, 60));
            resultSecondary = CreateButton(box.transform, "Replay", session.Restart, out _);
            resultSecondary.name = "Secondary Button";
            Anchor((RectTransform)resultSecondary.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-110, 30), new Vector2(180, 60));

            resultPanel.SetActive(false);
        }

        private Text CreateText(Transform parent, string name, int size, TextAnchor align, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = align;
            t.color = TextColor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private Button CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick, out Text labelText)
        {
            var go = new GameObject(label + " Button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = ButtonColor;
            var button = go.GetComponent<Button>();
            button.onClick.AddListener(onClick);
            labelText = CreateText(go.transform, "Label", 24, TextAnchor.MiddleCenter, FontStyle.Bold);
            labelText.text = label;
            labelText.color = ButtonTextColor;
            var rt = labelText.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return button;
        }

        private static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }
    }
}
