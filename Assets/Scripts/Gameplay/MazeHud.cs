using System;
using System.Collections.Generic;
using MazeGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MazeGame.Gameplay
{
    /// <summary>
    /// The whole HUD, built in code with uGUI: title/seed, timer, star count,
    /// difficulty buttons, New/Restart/Camera buttons and the win panel.
    /// Building it in code keeps the project free of fragile scene YAML.
    /// </summary>
    public sealed class MazeHud : MonoBehaviour
    {
        public event Action<MazeDifficulty> DifficultyChosen;
        public event Action NewMazeRequested;
        public event Action RestartRequested;
        public event Action CameraToggleRequested;

        private static readonly Color PanelColor = new Color(0.05f, 0.07f, 0.13f, 0.82f);
        private static readonly Color ButtonColor = new Color(0.16f, 0.35f, 0.48f, 0.95f);
        private static readonly Color ButtonActiveColor = new Color(0.95f, 0.62f, 0.16f, 0.98f);
        private static readonly Color TextColor = new Color(0.96f, 0.97f, 1f);
        private static readonly Color AccentColor = new Color(1f, 0.80f, 0.30f);

        private readonly Dictionary<MazeDifficulty, Button> _difficultyButtons =
            new Dictionary<MazeDifficulty, Button>();

        private Font _font;
        private Text _seedText;
        private Text _timerText;
        private Text _starsText;
        private GameObject _winPanel;
        private Text _winTitle;
        private Text _winDetails;

        public static MazeHud Create(Transform parent)
        {
            var root = new GameObject("MazeHud");
            root.transform.SetParent(parent, false);
            MazeHud hud = root.AddComponent<MazeHud>();
            hud.Build();
            return hud;
        }

        public void SetSeed(int seed, MazeDifficulty difficulty)
        {
            _seedText.text = $"{difficulty}  ·  Seed {seed}";
            foreach (KeyValuePair<MazeDifficulty, Button> pair in _difficultyButtons)
            {
                Image image = pair.Value.GetComponent<Image>();
                image.color = pair.Key == difficulty ? ButtonActiveColor : ButtonColor;
            }
        }

        public void SetTimer(float seconds) => _timerText.text = FormatTime(seconds);

        public void SetStars(int collected, int total) => _starsText.text = $"Stars {collected}/{total}";

        public void ShowWin(float seconds, int stars, int totalStars, float bestSeconds, bool isNewBest)
        {
            _winTitle.text = stars == totalStars ? "Perfect run!" : "You escaped!";
            string bestLine = isNewBest
                ? $"New best time: {FormatTime(bestSeconds)}"
                : $"Best time: {FormatTime(bestSeconds)}";
            _winDetails.text =
                $"Time  {FormatTime(seconds)}\nStars  {stars}/{totalStars}\n{bestLine}";
            _winPanel.SetActive(true);
        }

        public void HideWin() => _winPanel.SetActive(false);

        public static string FormatTime(float seconds)
        {
            int total = Mathf.FloorToInt(seconds);
            int tenths = Mathf.FloorToInt((seconds - total) * 10f);
            return $"{total / 60:00}:{total % 60:00}.{tenths}";
        }

        private void Build()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (FindObjectOfType<EventSystem>() == null)
            {
                var eventSystem = new GameObject("EventSystem");
                eventSystem.transform.SetParent(transform, false);
                eventSystem.AddComponent<EventSystem>();
                eventSystem.AddComponent<StandaloneInputModule>();
            }

            var canvasObject = new GameObject("Canvas");
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            BuildTopBar(canvasObject.transform);
            BuildHint(canvasObject.transform);
            BuildWinPanel(canvasObject.transform);
        }

        private void BuildTopBar(Transform canvas)
        {
            RectTransform bar = CreatePanel(canvas, "TopBar", PanelColor);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(0f, 86f);

            Text title = CreateText(bar, "Title", "MAZE GAME", 34, TextAnchor.MiddleLeft, AccentColor);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -8f), new Vector2(320f, 42f));

            _seedText = CreateText(bar, "Seed", "", 19, TextAnchor.MiddleLeft, TextColor);
            Place(_seedText.rectTransform, new Vector2(0f, 1f), new Vector2(26f, -50f), new Vector2(320f, 28f));

            _timerText = CreateText(bar, "Timer", "00:00.0", 38, TextAnchor.MiddleCenter, TextColor);
            Place(_timerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(-110f, -10f), new Vector2(220f, 46f));

            _starsText = CreateText(bar, "Stars", "0/0", 26, TextAnchor.MiddleCenter, AccentColor);
            Place(_starsText.rectTransform, new Vector2(0.5f, 1f), new Vector2(-110f, -54f), new Vector2(220f, 30f));

            float x = -24f;
            x = AddTopButton(bar, "Camera", x, () => CameraToggleRequested?.Invoke());
            x = AddTopButton(bar, "Restart", x, () => RestartRequested?.Invoke());
            x = AddTopButton(bar, "New Maze", x, () => NewMazeRequested?.Invoke(), width: 118f);

            // Difficulty buttons sit under the action row on narrow screens
            // without overlapping the timer, anchored to the top-right.
            float difficultyX = -24f;
            foreach (MazeDifficulty difficulty in new[]
                     { MazeDifficulty.Hard, MazeDifficulty.Medium, MazeDifficulty.Easy })
            {
                MazeDifficulty captured = difficulty;
                Button button = CreateButton(bar, difficulty.ToString(), () => DifficultyChosen?.Invoke(captured));
                RectTransform rect = button.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(1f, 1f);
                rect.anchoredPosition = new Vector2(difficultyX, -52f);
                rect.sizeDelta = new Vector2(92f, 30f);
                _difficultyButtons[difficulty] = button;
                difficultyX -= 100f;
            }
        }

        private float AddTopButton(RectTransform bar, string label, float rightOffset, Action onClick, float width = 92f)
        {
            Button button = CreateButton(bar, label, onClick);
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(rightOffset, -10f);
            rect.sizeDelta = new Vector2(width, 36f);
            return rightOffset - width - 8f;
        }

        private void BuildHint(Transform canvas)
        {
            Text hint = CreateText(canvas, "Hint",
                "WASD / Arrows or drag to move  ·  R restart  ·  N new maze  ·  C camera  ·  Collect the stars, then reach the green portal",
                19, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.85f));
            RectTransform rect = hint.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 10f);
            rect.sizeDelta = new Vector2(-40f, 30f);
        }

        private void BuildWinPanel(Transform canvas)
        {
            RectTransform panel = CreatePanel(canvas, "WinPanel", new Color(0.05f, 0.09f, 0.16f, 0.94f));
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(430f, 330f);
            _winPanel = panel.gameObject;

            _winTitle = CreateText(panel, "WinTitle", "You escaped!", 42, TextAnchor.MiddleCenter, AccentColor);
            Place(_winTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(-200f, -26f), new Vector2(400f, 56f));

            _winDetails = CreateText(panel, "WinDetails", "", 26, TextAnchor.MiddleCenter, TextColor);
            Place(_winDetails.rectTransform, new Vector2(0.5f, 1f), new Vector2(-200f, -96f), new Vector2(400f, 120f));

            Button again = CreateButton(panel, "Play Again (same maze)", () => RestartRequested?.Invoke());
            Place(again.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(-170f, 92f), new Vector2(340f, 48f),
                pivot: new Vector2(0f, 0f));

            Button next = CreateButton(panel, "New Maze", () => NewMazeRequested?.Invoke());
            Place(next.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(-170f, 32f), new Vector2(340f, 48f),
                pivot: new Vector2(0f, 0f));

            _winPanel.SetActive(false);
        }

        private RectTransform CreatePanel(Transform parent, string name, Color color)
        {
            var panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            Image image = panel.AddComponent<Image>();
            image.color = color;
            return panel.GetComponent<RectTransform>();
        }

        private Text CreateText(
            Transform parent, string name, string content, int fontSize, TextAnchor alignment, Color color)
        {
            var textObject = new GameObject(name);
            textObject.transform.SetParent(parent, false);
            Text text = textObject.AddComponent<Text>();
            text.font = _font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private Button CreateButton(Transform parent, string label, Action onClick)
        {
            var buttonObject = new GameObject($"Button_{label}");
            buttonObject.transform.SetParent(parent, false);

            Image image = buttonObject.AddComponent<Image>();
            image.color = ButtonColor;

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.24f, 0.48f, 0.62f, 1f);
            colors.pressedColor = ButtonActiveColor;
            button.colors = colors;
            button.onClick.AddListener(() => onClick?.Invoke());

            Text text = CreateText(buttonObject.transform, "Label", label, 19,
                TextAnchor.MiddleCenter, TextColor);
            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            return button;
        }

        private static void Place(
            RectTransform rect, Vector2 anchor, Vector2 anchoredPosition, Vector2 size, Vector2? pivot = null)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot ?? new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
        }
    }
}
