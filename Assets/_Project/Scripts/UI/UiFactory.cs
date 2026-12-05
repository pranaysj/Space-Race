using System.Collections.Generic;
using SpaceRace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace SpaceRace.UI
{
    public sealed class UiHierarchyRefs
    {
        public Canvas Canvas;
        public HudView Hud;
        public TitleOverlayView Title;
        public PauseOverlayView Pause;
        public SettingsOverlayView Settings;
        public EndOverlayView End;
        public UnityEngine.UI.Image FlashOverlay;
    }

    public static class UiFactory
    {
        public static UiHierarchyRefs Build(
            Camera uiCamera,
            NeonPaletteData palette,
            Sprite panelSprite,
            Sprite solidSprite,
            IReadOnlyList<LevelDefinition> levels)
        {
            EnsureEventSystem();

            var canvasGo = new GameObject("GameUI_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = uiCamera;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            var hud = BuildHud(canvasGo.transform, palette, panelSprite, solidSprite);
            var title = BuildTitle(canvasGo.transform, palette, panelSprite, solidSprite, levels);
            var pause = BuildPause(canvasGo.transform, palette, panelSprite, solidSprite);
            var settings = BuildSettings(canvasGo.transform, palette, panelSprite, solidSprite);
            var end = BuildEnd(canvasGo.transform, palette, panelSprite, solidSprite);

            var flashGo = CreateUiObject("FlashOverlay", canvasGo.transform);
            StretchFull(flashGo.GetComponent<RectTransform>());
            var flashImg = flashGo.AddComponent<UnityEngine.UI.Image>();
            flashImg.sprite = solidSprite;
            flashImg.color = new Color(palette.GoalAccent.r, palette.GoalAccent.g, palette.GoalAccent.b, 0f);
            flashImg.raycastTarget = false;

            return new UiHierarchyRefs
            {
                Canvas = canvas,
                Hud = hud,
                Title = title,
                Pause = pause,
                Settings = settings,
                End = end,
                FlashOverlay = flashImg
            };
        }

        private static void EnsureEventSystem()
        {
            var existing = Object.FindFirstObjectByType<EventSystem>();
            if (existing != null)
            {
                if (existing.GetComponent<InputSystemUIInputModule>() == null)
                {
                    existing.gameObject.AddComponent<InputSystemUIInputModule>();
                }
                return;
            }

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private static HudView BuildHud(Transform root, NeonPaletteData palette, Sprite panelSprite, Sprite solidSprite)
        {
            var hudGo = CreateUiObject("HUD_Overlay", root);
            StretchFull(hudGo.GetComponent<RectTransform>());
            var hud = hudGo.AddComponent<HudView>();

            // Top-left score card
            var scorePanel = CreatePanel("ScorePanel", hudGo.transform, panelSprite, palette.UiPanel, new Vector2(300f, 112f));
            var scoreRect = scorePanel.GetComponent<RectTransform>();
            scoreRect.anchorMin = new Vector2(0f, 1f);
            scoreRect.anchorMax = new Vector2(0f, 1f);
            scoreRect.pivot = new Vector2(0f, 1f);
            scoreRect.anchoredPosition = new Vector2(36f, -32f);

            var modeBadge = CreateText("ModeBadge", scorePanel.transform, "ENDLESS", 16f, FontStyles.Bold, palette.ShipPrimary, TextAlignmentOptions.Left);
            PlaceTopLeft(modeBadge.rectTransform, 20f, -14f, 260f, 24f);

            var scoreVal = CreateText("ScoreValue", scorePanel.transform, "0", 42f, FontStyles.Bold, palette.UiTextPrimary, TextAlignmentOptions.Left);
            PlaceTopLeft(scoreVal.rectTransform, 20f, -38f, 260f, 44f);

            var bestOrTarget = CreateText("BestOrTarget", scorePanel.transform, "BEST 0", 16f, FontStyles.Normal, palette.UiTextSecondary, TextAlignmentOptions.Left);
            PlaceTopLeft(bestOrTarget.rectTransform, 20f, -82f, 260f, 22f);

            // Top-center level progress bar
            var progRoot = CreatePanel("ProgressBarRoot", hudGo.transform, panelSprite, palette.UiPanel, new Vector2(460f, 42f));
            var progRect = progRoot.GetComponent<RectTransform>();
            progRect.anchorMin = new Vector2(0.5f, 1f);
            progRect.anchorMax = new Vector2(0.5f, 1f);
            progRect.pivot = new Vector2(0.5f, 1f);
            progRect.anchoredPosition = new Vector2(0f, -32f);

            var fillBg = CreateUiObject("ProgressFill", progRoot.transform);
            var fillRect = fillBg.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.offsetMin = new Vector2(6f, 6f);
            fillRect.offsetMax = new Vector2(-6f, -6f);
            var fillImg = fillBg.AddComponent<UnityEngine.UI.Image>();
            fillImg.sprite = solidSprite;
            fillImg.type = UnityEngine.UI.Image.Type.Filled;
            fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0f;
            fillImg.color = palette.ShipPrimary;
            fillImg.raycastTarget = false;

            var progPct = CreateText("ProgressPercent", progRoot.transform, "0%", 18f, FontStyles.Bold, palette.UiTextPrimary, TextAlignmentOptions.Center);
            StretchFull(progPct.rectTransform);

            // Top-right Pause button
            var pauseBtn = CreateButton("PauseButton", hudGo.transform, panelSprite, palette, "PAUSE", new Vector2(140f, 54f), false);
            var pauseRect = pauseBtn.GetComponent<RectTransform>();
            pauseRect.anchorMin = new Vector2(1f, 1f);
            pauseRect.anchorMax = new Vector2(1f, 1f);
            pauseRect.pivot = new Vector2(1f, 1f);
            pauseRect.anchoredPosition = new Vector2(-36f, -32f);

            hud.Bind(scoreVal, bestOrTarget, modeBadge, progRoot, fillImg, progPct, pauseBtn);
            hud.SetVisible(false);
            return hud;
        }

        private static TitleOverlayView BuildTitle(
            Transform root,
            NeonPaletteData palette,
            Sprite panelSprite,
            Sprite solidSprite,
            IReadOnlyList<LevelDefinition> levels)
        {
            var titleGo = CreateUiObject("Title_Overlay", root);
            StretchFull(titleGo.GetComponent<RectTransform>());
            var titleView = titleGo.AddComponent<TitleOverlayView>();

            // Subtle top-to-bottom scrim behind title text so backdrop ship/corridor stays alive
            var scrim = CreateUiObject("TitleScrim", titleGo.transform);
            var scrimRect = scrim.GetComponent<RectTransform>();
            scrimRect.anchorMin = new Vector2(0.5f, 0.5f);
            scrimRect.anchorMax = new Vector2(0.5f, 0.5f);
            scrimRect.sizeDelta = new Vector2(920f, 620f);
            var scrimImg = scrim.AddComponent<UnityEngine.UI.Image>();
            scrimImg.sprite = panelSprite;
            scrimImg.type = UnityEngine.UI.Image.Type.Sliced;
            scrimImg.color = new Color(palette.SpaceBackground.r, palette.SpaceBackground.g, palette.SpaceBackground.b, 0.72f);
            scrimImg.raycastTarget = false;

            var gameTitle = CreateText("TitleText", scrim.transform, "SPACE ROAD", 76f, FontStyles.Bold, palette.ShipPrimary, TextAlignmentOptions.Center);
            PlaceCentered(gameTitle.rectTransform, 0f, 200f, 820f, 92f);

            var subTitle = CreateText("SubtitleText", scrim.transform, "NEON WAVE ARCADE", 22f, FontStyles.Bold, palette.GoalAccent, TextAlignmentOptions.Center);
            subTitle.characterSpacing = 10f;
            PlaceCentered(subTitle.rectTransform, 0f, 134f, 620f, 34f);

            var recordText = CreateText("RecordSummary", scrim.transform, "ENDLESS BEST SCORE: 0", 20f, FontStyles.Normal, palette.UiTextPrimary, TextAlignmentOptions.Center);
            PlaceCentered(recordText.rectTransform, 0f, 76f, 760f, 34f);

            // Mode selector row: Endless + 3 Sectors
            var modeButtons = new List<UnityEngine.UI.Button>();
            var modeBackgrounds = new List<UnityEngine.UI.Image>();
            int totalModes = 1 + (levels != null ? levels.Count : 0);
            float btnWidth = 190f;
            float spacing = 16f;
            float totalWidth = totalModes * btnWidth + (totalModes - 1) * spacing;
            float startX = -totalWidth * 0.5f + btnWidth * 0.5f;

            for (int i = 0; i < totalModes; i++)
            {
                string label = i == 0 ? "ENDLESS" : $"SECTOR {i:00}";
                var btn = CreateButton($"ModeBtn_{i}", scrim.transform, panelSprite, palette, label, new Vector2(btnWidth, 58f), false);
                PlaceCentered(btn.GetComponent<RectTransform>(), startX + i * (btnWidth + spacing), -2f, btnWidth, 58f);
                modeButtons.Add(btn);
                modeBackgrounds.Add(btn.GetComponent<UnityEngine.UI.Image>());
            }

            var playBtn = CreateButton("PlayButton", scrim.transform, panelSprite, palette, "START RUN", new Vector2(320f, 72f), true);
            PlaceCentered(playBtn.GetComponent<RectTransform>(), -110f, -104f, 320f, 72f);

            var settingsBtn = CreateButton("SettingsButton", scrim.transform, panelSprite, palette, "SETTINGS", new Vector2(200f, 72f), false);
            PlaceCentered(settingsBtn.GetComponent<RectTransform>(), 170f, -104f, 200f, 72f);

            var prompt = CreateText("ControlPrompt", scrim.transform, "HOLD CLICK OR SPACE TO ASCEND  ·  RELEASE TO DIVE", 18f, FontStyles.Bold, palette.UiTextSecondary, TextAlignmentOptions.Center);
            prompt.characterSpacing = 3f;
            PlaceCentered(prompt.rectTransform, 0f, -210f, 820f, 36f);

            titleView.Bind(palette, prompt, recordText, playBtn, settingsBtn, modeButtons, modeBackgrounds);
            titleView.SetVisible(true);
            return titleView;
        }

        private static PauseOverlayView BuildPause(Transform root, NeonPaletteData palette, Sprite panelSprite, Sprite solidSprite)
        {
            var pauseGo = CreateModalBackdrop("Pause_Overlay", root, solidSprite, palette, out Transform card, new Vector2(480f, 470f), panelSprite);
            var view = pauseGo.AddComponent<PauseOverlayView>();

            var header = CreateText("PauseHeader", card, "PAUSED", 46f, FontStyles.Bold, palette.ShipPrimary, TextAlignmentOptions.Center);
            PlaceCentered(header.rectTransform, 0f, 165f, 400f, 56f);

            var resumeBtn = CreateButton("ResumeButton", card, panelSprite, palette, "RESUME", new Vector2(320f, 60f), true);
            PlaceCentered(resumeBtn.GetComponent<RectTransform>(), 0f, 72f, 320f, 60f);

            var restartBtn = CreateButton("RestartButton", card, panelSprite, palette, "RESTART RUN", new Vector2(320f, 58f), false);
            PlaceCentered(restartBtn.GetComponent<RectTransform>(), 0f, -2f, 320f, 58f);

            var settingsBtn = CreateButton("PauseSettingsButton", card, panelSprite, palette, "SETTINGS", new Vector2(320f, 58f), false);
            PlaceCentered(settingsBtn.GetComponent<RectTransform>(), 0f, -76f, 320f, 58f);

            var titleBtn = CreateButton("PauseTitleButton", card, panelSprite, palette, "RETURN TO TITLE", new Vector2(320f, 58f), false);
            PlaceCentered(titleBtn.GetComponent<RectTransform>(), 0f, -150f, 320f, 58f);

            view.Bind(resumeBtn, restartBtn, settingsBtn, titleBtn);
            view.SetVisible(false);
            return view;
        }

        private static SettingsOverlayView BuildSettings(Transform root, NeonPaletteData palette, Sprite panelSprite, Sprite solidSprite)
        {
            var go = CreateModalBackdrop("Settings_Overlay", root, solidSprite, palette, out Transform card, new Vector2(540f, 420f), panelSprite);
            var view = go.AddComponent<SettingsOverlayView>();

            var header = CreateText("SettingsHeader", card, "AUDIO SETTINGS", 38f, FontStyles.Bold, palette.ShipPrimary, TextAlignmentOptions.Center);
            PlaceCentered(header.rectTransform, 0f, 145f, 460f, 48f);

            var musicLabel = CreateText("MusicLabel", card, "MUSIC VOLUME", 20f, FontStyles.Bold, palette.UiTextPrimary, TextAlignmentOptions.Left);
            PlaceCentered(musicLabel.rectTransform, -90f, 66f, 260f, 30f);
            var musicVal = CreateText("MusicValue", card, "65%", 20f, FontStyles.Bold, palette.ShipPrimary, TextAlignmentOptions.Right);
            PlaceCentered(musicVal.rectTransform, 130f, 66f, 120f, 30f);
            var musicSlider = CreateSlider("MusicSlider", card, solidSprite, palette, 28f);

            var sfxLabel = CreateText("SfxLabel", card, "SFX VOLUME", 20f, FontStyles.Bold, palette.UiTextPrimary, TextAlignmentOptions.Left);
            PlaceCentered(sfxLabel.rectTransform, -90f, -34f, 260f, 30f);
            var sfxVal = CreateText("SfxValue", card, "80%", 20f, FontStyles.Bold, palette.ShipPrimary, TextAlignmentOptions.Right);
            PlaceCentered(sfxVal.rectTransform, 130f, -34f, 120f, 30f);
            var sfxSlider = CreateSlider("SfxSlider", card, solidSprite, palette, -72f);

            var backBtn = CreateButton("BackButton", card, panelSprite, palette, "BACK", new Vector2(240f, 58f), true);
            PlaceCentered(backBtn.GetComponent<RectTransform>(), 0f, -148f, 240f, 58f);

            view.Bind(musicSlider, sfxSlider, musicVal, sfxVal, backBtn);
            view.SetVisible(false);
            return view;
        }

        private static EndOverlayView BuildEnd(Transform root, NeonPaletteData palette, Sprite panelSprite, Sprite solidSprite)
        {
            var go = CreateModalBackdrop("End_Overlay", root, solidSprite, palette, out Transform card, new Vector2(580f, 430f), panelSprite);
            var view = go.AddComponent<EndOverlayView>();

            var headline = CreateText("HeadlineText", card, "SIGNAL LOST", 48f, FontStyles.Bold, palette.HazardPrimary, TextAlignmentOptions.Center);
            PlaceCentered(headline.rectTransform, 0f, 138f, 500f, 60f);

            var badgeGo = CreatePanel("NewBestBadge", card, panelSprite, palette.GoalAccent, new Vector2(180f, 34f));
            PlaceCentered(badgeGo.GetComponent<RectTransform>(), 0f, 78f, 180f, 34f);
            var badgeTxt = CreateText("BadgeLabel", badgeGo.transform, "NEW RECORD!", 16f, FontStyles.Bold, palette.SpaceBackground, TextAlignmentOptions.Center);
            StretchFull(badgeTxt.rectTransform);

            var scoreTxt = CreateText("RunScoreText", card, "SCORE: 0", 28f, FontStyles.Bold, palette.UiTextPrimary, TextAlignmentOptions.Center);
            PlaceCentered(scoreTxt.rectTransform, 0f, 16f, 500f, 40f);

            var bestTxt = CreateText("BestScoreText", card, "BEST SCORE: 0", 22f, FontStyles.Normal, palette.UiTextSecondary, TextAlignmentOptions.Center);
            PlaceCentered(bestTxt.rectTransform, 0f, -34f, 500f, 34f);

            var primaryBtn = CreateButton("PrimaryActionBtn", card, panelSprite, palette, "RETRY RUN", new Vector2(230f, 62f), true);
            PlaceCentered(primaryBtn.GetComponent<RectTransform>(), -128f, -128f, 230f, 62f);
            var primaryLabel = primaryBtn.GetComponentInChildren<TextMeshProUGUI>();

            var titleBtn = CreateButton("EndTitleBtn", card, panelSprite, palette, "TITLE", new Vector2(210f, 62f), false);
            PlaceCentered(titleBtn.GetComponent<RectTransform>(), 128f, -128f, 210f, 62f);

            view.Bind(palette, card, headline, scoreTxt, bestTxt, badgeGo, primaryBtn, primaryLabel, titleBtn);
            view.SetVisible(false);
            return view;
        }

        private static GameObject CreateModalBackdrop(
            string name,
            Transform parent,
            Sprite solidSprite,
            NeonPaletteData palette,
            out Transform cardTransform,
            Vector2 cardSize,
            Sprite panelSprite)
        {
            var backdrop = CreateUiObject(name, parent);
            StretchFull(backdrop.GetComponent<RectTransform>());
            var dimImg = backdrop.AddComponent<UnityEngine.UI.Image>();
            dimImg.sprite = solidSprite;
            dimImg.color = new Color(palette.SpaceBackground.r, palette.SpaceBackground.g, palette.SpaceBackground.b, 0.78f);

            var card = CreatePanel("ModalCard", backdrop.transform, panelSprite, palette.UiPanel, cardSize);
            PlaceCentered(card.GetComponent<RectTransform>(), 0f, 0f, cardSize.x, cardSize.y);
            cardTransform = card.transform;
            return backdrop;
        }

        private static GameObject CreatePanel(string name, Transform parent, Sprite sprite, Color color, Vector2 size)
        {
            var go = CreateUiObject(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = size;
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private static UnityEngine.UI.Button CreateButton(
            string name,
            Transform parent,
            Sprite panelSprite,
            NeonPaletteData palette,
            string label,
            Vector2 size,
            bool primaryAccent)
        {
            var go = CreateUiObject(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = size;

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = panelSprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            Color primaryFill = new Color(palette.ShipPrimary.r * 0.80f, palette.ShipPrimary.g * 0.80f, palette.ShipPrimary.b * 0.82f, 1f);
            Color normalColor = primaryAccent ? primaryFill : palette.UiPanel;
            img.color = normalColor;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = primaryAccent ? new Color(0.92f, 1f, 1f, 1f) : new Color(1.35f, 1.35f, 1.55f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.85f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = 0.1f;
            btn.colors = colors;

            var text = CreateText("Label", go.transform, label, 22f, FontStyles.Bold,
                primaryAccent ? palette.SpaceBackground : palette.UiTextPrimary,
                TextAlignmentOptions.Center);
            StretchFull(text.rectTransform);
            return btn;
        }

        private static UnityEngine.UI.Slider CreateSlider(string name, Transform parent, Sprite solidSprite, NeonPaletteData palette, float posY)
        {
            var sliderGo = CreateUiObject(name, parent);
            var rect = sliderGo.GetComponent<RectTransform>();
            PlaceCentered(rect, 0f, posY, 420f, 28f);

            var bgGo = CreateUiObject("Background", sliderGo.transform);
            StretchFull(bgGo.GetComponent<RectTransform>());
            var bgImg = bgGo.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = solidSprite;
            bgImg.color = palette.GridAccent;
            bgImg.raycastTarget = false;

            var fillArea = CreateUiObject("Fill Area", sliderGo.transform);
            StretchFull(fillArea.GetComponent<RectTransform>());
            var fillGo = CreateUiObject("Fill", fillArea.transform);
            StretchFull(fillGo.GetComponent<RectTransform>());
            var fillImg = fillGo.AddComponent<UnityEngine.UI.Image>();
            fillImg.sprite = solidSprite;
            fillImg.color = palette.ShipPrimary;
            fillImg.raycastTarget = false;

            var handleArea = CreateUiObject("Handle Slide Area", sliderGo.transform);
            StretchFull(handleArea.GetComponent<RectTransform>());
            var handleGo = CreateUiObject("Handle", handleArea.transform);
            var handleRect = handleGo.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(22f, 34f);
            var handleImg = handleGo.AddComponent<UnityEngine.UI.Image>();
            handleImg.sprite = solidSprite;
            handleImg.color = palette.ShipSecondary;

            var slider = sliderGo.AddComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fillGo.GetComponent<RectTransform>();
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImg;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            return slider;
        }

        private static TextMeshProUGUI CreateText(
            string name,
            Transform parent,
            string content,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions alignment)
        {
            var go = CreateUiObject(name, parent);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void PlaceCentered(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
        }

        private static void PlaceTopLeft(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
        }
    }
}
