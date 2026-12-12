using EndlessRunner.Core;
using EndlessRunner.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace EndlessRunner.EditorTools
{
    /// <summary>Builds the runner UI: HUD, start screen with leaderboard, pause menu and game over summary.</summary>
    public static class RunnerUiBuilder
    {
        private static readonly Color OverlayColor = new Color(0.05f, 0.06f, 0.1f, 0.78f);
        private static readonly Color ButtonColor = new Color(1f, 0.78f, 0.2f);

        public static void Create(GameManager gameManager, ScoreManager score, DifficultyController difficulty)
        {
            var canvasObject = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform canvas = canvasObject.transform;

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            CreateHud(canvas, gameManager, score, difficulty);
            CreateStartScreen(canvas, gameManager);
            CreatePauseMenu(canvas, gameManager);
            CreateGameOver(canvas, gameManager);
        }

        private static void CreateHud(Transform canvas, GameManager gameManager, ScoreManager score, DifficultyController difficulty)
        {
            GameObject panel = CreatePanel(canvas, "HUD", null);
            var topLeft = new Vector2(0f, 1f);
            var topRight = new Vector2(1f, 1f);
            var topCenter = new Vector2(0.5f, 1f);

            var view = canvas.gameObject.AddComponent<HudView>();
            WireView(view, gameManager, panel);
            SerializedFields.Set(view, "score", score);
            SerializedFields.Set(view, "difficulty", difficulty);
            SerializedFields.Set(view, "scoreText", CreateText(panel.transform, "Score", "0", 72, topCenter, new Vector2(0f, -30f), new Vector2(700f, 100f), TextAlignmentOptions.Center, FontStyles.Bold));
            SerializedFields.Set(view, "coinsText", CreateText(panel.transform, "Coins", "Monety: 0", 38, topLeft, new Vector2(40f, -40f), new Vector2(450f, 55f), TextAlignmentOptions.Left));
            SerializedFields.Set(view, "distanceText", CreateText(panel.transform, "Distance", "0 m", 38, topLeft, new Vector2(40f, -100f), new Vector2(450f, 55f), TextAlignmentOptions.Left));
            SerializedFields.Set(view, "levelText", CreateText(panel.transform, "Level", "Poziom 1", 38, topRight, new Vector2(-160f, -40f), new Vector2(350f, 55f), TextAlignmentOptions.Right));
            SerializedFields.Set(view, "pauseButton", CreateButton(panel.transform, "PauseButton", "II", topRight, new Vector2(-40f, -30f), new Vector2(90f, 90f)));
        }

        private static void CreateStartScreen(Transform canvas, GameManager gameManager)
        {
            GameObject panel = CreatePanel(canvas, "StartScreen", OverlayColor);
            var top = new Vector2(0.5f, 1f);
            var center = new Vector2(0.5f, 0.5f);

            var view = canvas.gameObject.AddComponent<StartScreenView>();
            WireView(view, gameManager, panel);
            CreateText(panel.transform, "Title", "ENDLESS RUNNER", 110, top, new Vector2(0f, -90f), new Vector2(1400f, 140f), TextAlignmentOptions.Center, FontStyles.Bold);
            CreateText(panel.transform, "Prompt", "Naciśnij Spację lub Enter, aby zacząć", 42, top, new Vector2(0f, -240f), new Vector2(1400f, 60f), TextAlignmentOptions.Center);
            CreateText(panel.transform, "Controls", "A / D lub strzałki – zmiana toru     W / Spacja – skok     S / Ctrl – ślizg     Esc / P – pauza", 28, top, new Vector2(0f, -310f), new Vector2(1700f, 50f), TextAlignmentOptions.Center);
            SerializedFields.Set(view, "bestScoreText", CreateText(panel.transform, "BestScore", "Najlepszy wynik: 0", 38, top, new Vector2(0f, -380f), new Vector2(1000f, 55f), TextAlignmentOptions.Center, FontStyles.Bold));
            SerializedFields.Set(view, "leaderboardText", CreateText(panel.transform, "Leaderboard", string.Empty, 28, center, new Vector2(0f, -130f), new Vector2(1100f, 420f), TextAlignmentOptions.TopLeft));
            SerializedFields.Set(view, "startButton", CreateButton(panel.transform, "StartButton", "Graj", new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(360f, 90f)));
        }

        private static void CreatePauseMenu(Transform canvas, GameManager gameManager)
        {
            GameObject panel = CreatePanel(canvas, "PauseMenu", OverlayColor);
            var center = new Vector2(0.5f, 0.5f);

            var view = canvas.gameObject.AddComponent<PauseMenuView>();
            WireView(view, gameManager, panel);
            CreateText(panel.transform, "Title", "PAUZA", 110, center, new Vector2(0f, 180f), new Vector2(1000f, 140f), TextAlignmentOptions.Center, FontStyles.Bold);
            SerializedFields.Set(view, "resumeButton", CreateButton(panel.transform, "ResumeButton", "Wznów", center, new Vector2(0f, 30f), new Vector2(400f, 90f)));
            SerializedFields.Set(view, "restartButton", CreateButton(panel.transform, "RestartButton", "Od nowa", center, new Vector2(0f, -80f), new Vector2(400f, 90f)));
            CreateText(panel.transform, "Hint", "Esc / P – wznów     R – zagraj od nowa", 30, center, new Vector2(0f, -190f), new Vector2(1000f, 50f), TextAlignmentOptions.Center);
        }

        private static void CreateGameOver(Transform canvas, GameManager gameManager)
        {
            GameObject panel = CreatePanel(canvas, "GameOver", OverlayColor);
            var top = new Vector2(0.5f, 1f);
            var center = new Vector2(0.5f, 0.5f);

            var view = canvas.gameObject.AddComponent<GameOverView>();
            WireView(view, gameManager, panel);
            CreateText(panel.transform, "Title", "KONIEC GRY", 100, top, new Vector2(0f, -60f), new Vector2(1200f, 130f), TextAlignmentOptions.Center, FontStyles.Bold);
            SerializedFields.Set(view, "scoreText", CreateText(panel.transform, "FinalScore", "0 pkt", 80, top, new Vector2(0f, -190f), new Vector2(1000f, 100f), TextAlignmentOptions.Center, FontStyles.Bold));
            SerializedFields.Set(view, "summaryText", CreateText(panel.transform, "Summary", string.Empty, 32, top, new Vector2(0f, -295f), new Vector2(1400f, 100f), TextAlignmentOptions.Center));
            SerializedFields.Set(view, "leaderboardText", CreateText(panel.transform, "Leaderboard", string.Empty, 28, center, new Vector2(0f, -140f), new Vector2(1100f, 420f), TextAlignmentOptions.TopLeft));
            SerializedFields.Set(view, "restartButton", CreateButton(panel.transform, "RestartButton", "Zagraj ponownie", new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(460f, 90f)));
        }

        private static GameObject CreatePanel(Transform parent, string name, Color? background)
        {
            var panel = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)panel.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            if (background.HasValue)
                panel.AddComponent<Image>().color = background.Value;
            return panel;
        }

        private static TMP_Text CreateText(Transform parent, string name, string content, float fontSize, Vector2 anchor,
            Vector2 position, Vector2 size, TextAlignmentOptions alignment, FontStyles style = FontStyles.Normal)
        {
            var textObject = new GameObject(name, typeof(RectTransform));
            Place((RectTransform)textObject.transform, parent, anchor, position, size);

            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.fontStyle = style;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            Place((RectTransform)buttonObject.transform, parent, anchor, position, size);

            var image = buttonObject.GetComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.color = ButtonColor;

            TMP_Text text = CreateText(buttonObject.transform, "Label", label, 40, new Vector2(0.5f, 0.5f), Vector2.zero, size,
                TextAlignmentOptions.Center, FontStyles.Bold);
            text.color = new Color(0.1f, 0.1f, 0.12f);
            return buttonObject.GetComponent<Button>();
        }

        private static void Place(RectTransform rect, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void WireView(GameStateView view, GameManager gameManager, GameObject panel)
        {
            SerializedFields.Set(view, "gameManager", gameManager);
            SerializedFields.Set(view, "panel", panel);
        }
    }
}
