using System;
using System.Collections.Generic;
using UnityEngine;

namespace BottleBattle
{
    /// <summary>
    /// Responsive, dependency-free prototype for the main menu.
    /// It uses Unity IMGUI so the first screen works before any art package is imported.
    /// The final art can later replace the procedural shapes without changing menu logic.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        private const float DesignWidth = 1080f;
        private const float DesignHeight = 1920f;
        private const int MinimumBottleCount = 3;
        private const int MaximumBottleCount = 10;

        // Online mode is hidden until the Firebase backend is back up.
        private static readonly bool OnlinePlayEnabled = false;

        [SerializeField, Range(MinimumBottleCount, MaximumBottleCount)]
        private int showcaseBottleCount = 7;

        private readonly Dictionary<string, GUIStyle> panelStyles = new();
        private readonly List<Texture2D> generatedTextures = new();

        private Font uiFont;
        private GUIStyle titleCoral;
        private GUIStyle titleNavy;
        private GUIStyle topBarText;
        private GUIStyle coinBalanceText;
        private GUIStyle coinPlusText;
        private GUIStyle buttonText;
        private GUIStyle secondaryButtonText;
        private GUIStyle bottleBrandText;
        private GUIStyle bottleNumberText;
        private GUIStyle bottleFooterText;
        private GUIStyle bottleMarkText;
        private GUIStyle hintText;
        private GUIStyle settingsTitleText;
        private GUIStyle settingLabelText;
        private GUIStyle settingValueText;
        private GUIStyle languageText;
        private GUIStyle settingsHintText;

        private string statusMessage = string.Empty;
        private float statusUntil;
        private bool settingsOpen;
        private Texture2D ukFlagTexture;
        private Texture2D turkishFlagTexture;
        private Texture2D coinIconTexture;

        private static readonly Color Cream = Html("#FFF8E8");
        private static readonly Color CreamDark = Html("#F5E5C2");
        private static readonly Color Navy = Html("#123E64");
        private static readonly Color Coral = Html("#FF5266");
        private static readonly Color Cyan = Html("#15AFE0");
        private static readonly Color Lime = Html("#84C62D");
        private static readonly Color Gold = Html("#FFB817");
        private static readonly Color Purple = Html("#9A61C6");
        private static readonly Color Orange = Html("#F57C1F");
        private static readonly Color Teal = Html("#36BEAD");
        private static readonly Color Oak = Html("#C88538");
        private static readonly Color OakDark = Html("#8B5222");
        private static readonly Color White = new(1f, 1f, 1f, 1f);
        private static readonly Color Shadow = new(0.08f, 0.18f, 0.24f, 0.22f);

        private static readonly Color[] BottleColors =
        {
            Coral, Cyan, Lime, Gold, Purple, Orange, Teal,
            Html("#ED6DA8"), Html("#4D83E1"), Html("#A8C93A")
        };

        public event Action PlayRequested;
        public event Action OnlinePlayRequested;
        public event Action DailyPuzzleRequested;
        public event Action SettingsRequested;

        public int ShowcaseBottleCount => showcaseBottleCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureMenuExists()
        {
            if (FindAnyObjectByType<MainMenuController>() != null)
            {
                return;
            }

            var menu = new GameObject("Main Menu");
            menu.AddComponent<MainMenuController>();
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
        }

        private void OnEnable()
        {
            coinIconTexture ??= Resources.Load<Texture2D>("UI/coin-icon");
            CreateStyles();
        }

        private void OnDestroy()
        {
            foreach (Texture2D texture in generatedTextures)
            {
                if (texture != null)
                {
                    Destroy(texture);
                }
            }
        }

        private void Update()
        {
#if UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.Minus))
            {
                SetBottleCount(showcaseBottleCount - 1);
            }

            if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus))
            {
                SetBottleCount(showcaseBottleCount + 1);
            }
#endif
        }

        public void SetBottleCount(int count)
        {
            showcaseBottleCount = Mathf.Clamp(count, MinimumBottleCount, MaximumBottleCount);
        }

        private void OnGUI()
        {
            if (uiFont == null)
            {
                CreateStyles();
            }

            // Follow the language: Fredoka has no Ğ/Ş/İ, so Turkish text uses Inter.
            buttonText.font = UiKit.Display;
            secondaryButtonText.font = UiKit.Display;
            settingsTitleText.font = UiKit.Display;

            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;

            Rect safeArea = Screen.safeArea;
            float scale = Mathf.Min(safeArea.width / DesignWidth, safeArea.height / DesignHeight);
            float contentWidth = DesignWidth * scale;
            float contentHeight = DesignHeight * scale;
            float safeTop = Screen.height - safeArea.yMax;
            float offsetX = safeArea.x + (safeArea.width - contentWidth) * 0.5f;
            float offsetY = safeTop + (safeArea.height - contentHeight) * 0.5f;

            GUI.matrix = Matrix4x4.TRS(
                new Vector3(offsetX, offsetY, 0f),
                Quaternion.identity,
                new Vector3(scale, scale, 1f));

            DrawBackground();
            if (settingsOpen)
            {
                DrawSettingsPage();
            }
            else
            {
                DrawTopBar();
                DrawTitle();
                DrawBottleShowcase();
                DrawActions();
                DrawStatus();
            }

            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }

        private void DrawBackground()
        {
            GUI.color = Cream;
            GUI.DrawTexture(new Rect(0f, 0f, DesignWidth, DesignHeight), Texture2D.whiteTexture);

            GUI.color = new Color(CreamDark.r, CreamDark.g, CreamDark.b, 0.55f);
            DrawCircle(new Rect(-95f, 530f, 230f, 230f));
            DrawCircle(new Rect(935f, 590f, 220f, 220f));
            DrawCircle(new Rect(-65f, 1510f, 190f, 190f));
            DrawCircle(new Rect(950f, 1545f, 195f, 195f));
            GUI.color = White;
        }

        private void DrawTopBar()
        {
            if (DrawRoundedButton(
                    new Rect(54f, 56f, 126f, 112f),
                    string.Empty,
                    Cream,
                    CreamDark,
                    topBarText))
            {
                SettingsRequested?.Invoke();
                settingsOpen = true;
                return;
            }

            DrawSettingsGlyph(new Rect(54f, 56f, 126f, 112f));

            Rect coinPanel = new(740f, 68f, 286f, 84f);
            GUI.color = Shadow;
            DrawRoundedPanel(
                new Rect(coinPanel.x + 5f, coinPanel.y + 7f, coinPanel.width, coinPanel.height),
                Shadow,
                Shadow,
                28);
            GUI.color = White;
            DrawRoundedPanel(coinPanel, Cream, CreamDark, 28);
            if (coinIconTexture != null)
            {
                GUI.DrawTexture(
                    new Rect(752f, 78f, 64f, 64f),
                    coinIconTexture,
                    ScaleMode.ScaleToFit,
                    true);
            }
            GUI.Label(
                new Rect(818f, 78f, 134f, 64f),
                CoinWallet.Balance.ToString("N0"),
                coinBalanceText);

            Rect addButton = new(968f, 91f, 40f, 40f);
            GUI.color = Lime;
            DrawCircle(addButton);
            GUI.color = White;
            GUI.Label(addButton, "+", coinPlusText);
            if (GUI.Button(addButton, GUIContent.none, GUIStyle.none))
            {
                BackgroundMusicController.Play(Sfx.Tap);
                ShowStatus(Loc.T("COIN SHOP COMING SOON", "JETON MAĞAZASI YAKINDA"));
            }
        }

        private void DrawSettingsPage()
        {
            if (DrawRoundedButton(
                    new Rect(54f, 56f, 126f, 112f),
                    "<",
                    Cream,
                    CreamDark,
                    topBarText))
            {
                settingsOpen = false;
                return;
            }

            GUI.Label(new Rect(210f, 58f, 660f, 110f), Loc.T("SETTINGS", "AYARLAR"), settingsTitleText);

            bool muted = BackgroundMusicController.IsMuted;
            if (DrawRoundedButton(
                    new Rect(800f, 56f, 226f, 112f),
                    muted ? Loc.T("MUTED", "SESSİZ") : Loc.T("SOUND ON", "SES AÇIK"),
                    muted ? Coral : Cream,
                    muted ? Darken(Coral, 0.18f) : CreamDark,
                    coinBalanceText))
            {
                BackgroundMusicController.SetMuted(!muted);
            }

            DrawVolumeSetting(
                new Rect(90f, 290f, 900f, 330f),
                Loc.T("MUSIC VOLUME", "MÜZİK SESİ"),
                Coral,
                BackgroundMusicController.Volume,
                BackgroundMusicController.SetVolume);

            DrawVolumeSetting(
                new Rect(90f, 675f, 900f, 330f),
                Loc.T("SOUND EFFECTS", "SES EFEKTLERİ"),
                Cyan,
                BackgroundMusicController.SoundEffectsVolume,
                BackgroundMusicController.SetSoundEffectsVolume);

            Rect languageCard = new(90f, 1060f, 900f, 390f);
            GUI.color = Shadow;
            DrawRoundedPanel(
                new Rect(languageCard.x + 8f, languageCard.y + 10f, languageCard.width, languageCard.height),
                Shadow,
                Shadow,
                36);
            GUI.color = White;
            DrawRoundedPanel(languageCard, White, CreamDark, 36);
            GUI.Label(
                new Rect(languageCard.x + 55f, languageCard.y + 32f, 790f, 64f),
                Loc.T("LANGUAGE", "DİL"),
                settingLabelText);

            const float optionGap = 24f;
            float optionWidth = (790f - optionGap) * 0.5f;
            DrawLanguageOption(
                new Rect(languageCard.x + 55f, languageCard.y + 120f, optionWidth, 150f),
                GameLanguage.English,
                GetUkFlagTexture(),
                "ENGLISH");
            DrawLanguageOption(
                new Rect(languageCard.x + 55f + optionWidth + optionGap, languageCard.y + 120f, optionWidth, 150f),
                GameLanguage.Turkish,
                GetTurkishFlagTexture(),
                "TÜRKÇE");

            GUI.Label(
                new Rect(languageCard.x + 60f, languageCard.y + 296f, 780f, 54f),
                Loc.T("TAP A LANGUAGE TO SWITCH", "DEĞİŞTİRMEK İÇİN BİR DİLE DOKUN"),
                settingsHintText);

            GUI.Label(
                new Rect(130f, 1575f, 820f, 70f),
                Loc.T("YOUR SETTINGS ARE SAVED AUTOMATICALLY", "AYARLARIN OTOMATİK OLARAK KAYDEDİLİR"),
                settingsHintText);
        }

        private void DrawLanguageOption(Rect rect, GameLanguage language, Texture2D flag, string name)
        {
            bool selected = Loc.Language == language;
            DrawRoundedPanel(rect, selected ? Html("#EAF6DA") : Cream, selected ? Lime : CreamDark, 28);
            GUI.DrawTexture(
                new Rect(rect.x + 24f, rect.y + 43f, 96f, 64f),
                flag,
                ScaleMode.StretchToFill,
                true);
            GUI.Label(new Rect(rect.x + 138f, rect.y + 27f, rect.width - 150f, 92f), name, languageText);

            if (selected)
            {
                GUI.color = Lime;
                DrawCircle(new Rect(rect.xMax - 34f, rect.y - 14f, 44f, 44f));
                GUI.color = White;
                GUI.Label(new Rect(rect.xMax - 34f, rect.y - 15f, 44f, 44f), "✓", settingsHintText);
            }

            if (!selected && GUI.Button(rect, GUIContent.none, GUIStyle.none))
            {
                BackgroundMusicController.Play(Sfx.Tap);
                Loc.Language = language;
            }
        }

        private void DrawVolumeSetting(
            Rect card,
            string label,
            Color accent,
            float value,
            Action<float> setValue)
        {
            GUI.color = Shadow;
            DrawRoundedPanel(
                new Rect(card.x + 8f, card.y + 10f, card.width, card.height),
                Shadow,
                Shadow,
                36);
            GUI.color = White;
            DrawRoundedPanel(card, White, CreamDark, 36);
            GUI.Label(new Rect(card.x + 55f, card.y + 34f, 570f, 64f), label, settingLabelText);
            GUI.Label(
                new Rect(card.x + 650f, card.y + 34f, 195f, 64f),
                $"{Mathf.RoundToInt(value * 100f)}%",
                settingValueText);

            Rect track = new(card.x + 105f, card.y + 190f, 690f, 30f);
            Rect hitArea = new(track.x - 30f, track.y - 42f, track.width + 60f, 114f);
            Event guiEvent = Event.current;
            if ((guiEvent.type == EventType.MouseDown || guiEvent.type == EventType.MouseDrag) &&
                guiEvent.button == 0 &&
                hitArea.Contains(guiEvent.mousePosition))
            {
                value = Mathf.Clamp01((guiEvent.mousePosition.x - track.x) / track.width);
                setValue(value);
                guiEvent.Use();
            }

            DrawRoundedPanel(track, CreamDark, Darken(CreamDark, 0.08f), 15);
            if (value > 0.001f)
            {
                DrawRoundedPanel(
                    new Rect(track.x, track.y, Mathf.Max(18f, track.width * value), track.height),
                    accent,
                    Darken(accent, 0.16f),
                    15);
            }

            float knobX = track.x + track.width * value;
            GUI.color = Shadow;
            DrawCircle(new Rect(knobX - 25f, track.center.y - 23f, 60f, 60f));
            GUI.color = White;
            DrawCircle(new Rect(knobX - 30f, track.center.y - 30f, 60f, 60f));
            GUI.color = accent;
            DrawCircle(new Rect(knobX - 20f, track.center.y - 20f, 40f, 40f));
            GUI.color = White;

            GUI.Label(new Rect(track.x - 72f, track.y - 19f, 55f, 66f), "-", settingValueText);
            GUI.Label(new Rect(track.xMax + 18f, track.y - 19f, 55f, 66f), "+", settingValueText);
        }

        private void DrawSettingsGlyph(Rect buttonRect)
        {
            float left = buttonRect.x + 31f;
            float width = buttonRect.width - 62f;
            float[] offsets = { 30f, 55f, 80f };
            float[] knobs = { 0.30f, 0.72f, 0.46f };
            GUI.color = Navy;
            for (int index = 0; index < offsets.Length; index++)
            {
                float y = buttonRect.y + offsets[index];
                GUI.DrawTexture(new Rect(left, y, width, 5f), Texture2D.whiteTexture);
                DrawCircle(new Rect(left + width * knobs[index] - 7f, y - 5f, 15f, 15f));
            }
            GUI.color = White;
        }

        private void DrawTitle()
        {
            GUI.color = Shadow;
            GUI.Label(new Rect(8f, 186f, DesignWidth, 142f), "BOTTLE", titleCoral);
            GUI.Label(new Rect(8f, 306f, DesignWidth, 142f), "BATTLE", titleNavy);

            GUI.color = White;
            GUI.Label(new Rect(0f, 178f, DesignWidth, 142f), "BOTTLE", titleCoral);
            GUI.Label(new Rect(0f, 298f, DesignWidth, 142f), "BATTLE", titleNavy);
        }

        private void DrawBottleShowcase()
        {
            const float left = 88f;
            const float right = 992f;
            const float shelfTop = 908f;
            float availableWidth = right - left;
            float density = Mathf.InverseLerp(MinimumBottleCount, MaximumBottleCount, showcaseBottleCount);
            float gap = Mathf.Lerp(28f, 7f, density);
            float bottleWidth = Mathf.Min(
                134f,
                (availableWidth - gap * (showcaseBottleCount - 1)) / showcaseBottleCount);
            float usedWidth = bottleWidth * showcaseBottleCount + gap * (showcaseBottleCount - 1);
            float startX = left + (availableWidth - usedWidth) * 0.5f;
            float bottleHeight = Mathf.Lerp(300f, 220f, density);

            for (int index = 0; index < showcaseBottleCount; index++)
            {
                float x = startX + index * (bottleWidth + gap);
                DrawBottle(new Rect(x, shelfTop - bottleHeight, bottleWidth, bottleHeight), index);
            }

            GUI.color = Shadow;
            DrawRoundedPanel(new Rect(78f, shelfTop + 16f, 924f, 70f), Shadow, Shadow, 24);
            GUI.color = White;
            DrawRoundedPanel(new Rect(66f, shelfTop, 948f, 68f), Oak, OakDark, 24);
            DrawRoundedPanel(new Rect(116f, shelfTop + 55f, 48f, 38f), Oak, OakDark, 12);
            DrawRoundedPanel(new Rect(916f, shelfTop + 55f, 48f, 38f), Oak, OakDark, 12);

#if UNITY_EDITOR
            GUI.Label(
                new Rect(320f, 1024f, 440f, 34f),
                $"Preview: {showcaseBottleCount} bottles  (− / +)",
                hintText);
#endif
        }

        private void DrawBottle(Rect rect, int index)
        {
            if (DrawSpriteBottle(rect, index))
            {
                return;
            }

            Color color = BottleColors[index % BottleColors.Length];
            float capHeight = Mathf.Max(22f, rect.height * 0.10f);
            float neckWidth = rect.width * 0.48f;
            float neckHeight = rect.height * 0.13f;
            float neckX = rect.center.x - neckWidth * 0.5f;
            float bodyTop = rect.y + capHeight + neckHeight * 0.62f;
            float bodyHeight = rect.yMax - bodyTop;
            Color edge = Darken(color, 0.28f);

            GUI.color = Shadow;
            DrawRoundedPanel(
                new Rect(rect.x + 7f, bodyTop + 9f, rect.width, rect.yMax - bodyTop),
                Shadow,
                Shadow,
                Mathf.RoundToInt(rect.width * 0.22f));

            GUI.color = White;
            DrawRoundedPanel(
                new Rect(rect.x, bodyTop, rect.width, rect.yMax - bodyTop),
                color,
                edge,
                Mathf.RoundToInt(rect.width * 0.22f));
            DrawRoundedPanel(
                new Rect(
                    rect.x + rect.width * 0.79f,
                    bodyTop + 8f,
                    rect.width * 0.14f,
                    bodyHeight - 18f),
                Darken(color, 0.13f),
                Color.clear,
                Mathf.RoundToInt(rect.width * 0.07f));
            DrawRoundedPanel(
                new Rect(
                    rect.x + rect.width * 0.10f,
                    rect.yMax - bodyHeight * 0.13f,
                    rect.width * 0.80f,
                    bodyHeight * 0.09f),
                Darken(color, 0.17f),
                Color.clear,
                10);
            DrawRoundedPanel(
                new Rect(neckX, rect.y + capHeight * 0.75f, neckWidth, neckHeight),
                color,
                edge,
                Mathf.RoundToInt(neckWidth * 0.25f));
            DrawRoundedPanel(
                new Rect(neckX - 5f, rect.y, neckWidth + 10f, capHeight),
                Lighten(color, 0.08f),
                edge,
                12);

            GUI.color = new Color(1f, 1f, 1f, 0.30f);
            for (int groove = 1; groove <= 3; groove++)
            {
                float grooveX = neckX - 5f + (neckWidth + 10f) * groove / 4f;
                GUI.DrawTexture(
                    new Rect(grooveX, rect.y + 4f, 2f, Mathf.Max(8f, capHeight - 8f)),
                    Texture2D.whiteTexture);
            }

            GUI.color = new Color(1f, 1f, 1f, 0.22f);
            DrawRoundedPanel(
                new Rect(rect.x + rect.width * 0.12f, bodyTop + 10f, rect.width * 0.18f, rect.height * 0.53f),
                new Color(1f, 1f, 1f, 0.18f),
                new Color(1f, 1f, 1f, 0f),
                12);
            GUI.color = new Color(1f, 1f, 1f, 0.46f);
            DrawCircle(
                new Rect(
                    rect.x + rect.width * 0.27f,
                    bodyTop + bodyHeight * 0.09f,
                    rect.width * 0.10f,
                    rect.width * 0.10f));
            GUI.color = White;

            float labelHeight = bodyHeight * 0.38f;
            float labelY = bodyTop + bodyHeight * 0.31f;
            Rect labelRect = new(
                rect.x + rect.width * 0.12f,
                labelY,
                rect.width * 0.76f,
                labelHeight);
            DrawRoundedPanel(
                labelRect,
                new Color(Cream.r, Cream.g, Cream.b, 0.96f),
                new Color(edge.r, edge.g, edge.b, 0.70f),
                Mathf.RoundToInt(rect.width * 0.10f));
            GUI.Label(
                new Rect(labelRect.x, labelRect.y + labelHeight * 0.04f, labelRect.width, labelHeight * 0.24f),
                "BOTTLE",
                bottleBrandText);
            GUI.Label(
                new Rect(labelRect.x, labelRect.y + labelHeight * 0.20f, labelRect.width, labelHeight * 0.54f),
                $"{index + 1:00}",
                bottleNumberText);
            GUI.Label(
                new Rect(labelRect.x, labelRect.y + labelHeight * 0.69f, labelRect.width, labelHeight * 0.23f),
                "ORDER",
                bottleFooterText);

            string mark = (index % 4) switch
            {
                0 => "●",
                1 => "≈",
                2 => "◆",
                _ => "☀"
            };
            GUI.Label(
                new Rect(rect.x, bodyTop + (rect.yMax - bodyTop) * 0.40f, rect.width, rect.height * 0.25f),
                mark,
                bottleMarkText);
        }

        private bool DrawSpriteBottle(Rect rect, int index)
        {
            if (!BottleSpriteCatalog.TryGet(
                    index,
                    out Texture2D texture,
                    out Rect textureCoordinates,
                    out float aspectRatio))
            {
                return false;
            }

            GUI.color = Shadow;
            DrawCircle(
                new Rect(
                    rect.x + rect.width * 0.13f,
                    rect.yMax - rect.height * 0.055f,
                    rect.width * 0.74f,
                    rect.height * 0.09f));

            float drawHeight = rect.height * 0.98f;
            float drawWidth = drawHeight * aspectRatio;
            float maximumWidth = rect.width * 0.98f;
            if (drawWidth > maximumWidth)
            {
                drawWidth = maximumWidth;
                drawHeight = drawWidth / aspectRatio;
            }

            Rect drawRect = new(
                rect.center.x - drawWidth * 0.5f,
                rect.yMax - drawHeight,
                drawWidth,
                drawHeight);

            GUI.color = White;
            GUI.DrawTextureWithTexCoords(drawRect, texture, textureCoordinates, true);
            return true;
        }

        private void DrawActions()
        {
            if (DrawRoundedButton(
                    new Rect(124f, 1088f, 832f, 152f),
                    Loc.T("PLAY", "OYNA"),
                    Coral,
                    Darken(Coral, 0.24f),
                    buttonText))
            {
                PlayRequested?.Invoke();
                OpenLevelSelect();
            }

            float dailyPuzzleY = 1271f;
            if (OnlinePlayEnabled)
            {
                if (DrawRoundedButton(
                        new Rect(124f, 1264f, 832f, 152f),
                        Loc.T("PLAY ONLINE", "ÇEVRİMİÇİ OYNA"),
                        Cyan,
                        Darken(Cyan, 0.25f),
                        buttonText))
                {
                    OnlinePlayRequested?.Invoke();
                    OpenOnlineMatch();
                }

                GUI.color = Lime;
                DrawCircle(new Rect(886f, 1304f, 44f, 44f));
                GUI.color = White;
                dailyPuzzleY = 1447f;
            }

            if (DrawRoundedButton(
                    new Rect(190f, dailyPuzzleY, 700f, 120f),
                    Loc.T("▣   DAILY PUZZLE", "GÜNLÜK BULMACA"),
                    Cream,
                    CreamDark,
                    secondaryButtonText))
            {
                DailyPuzzleRequested?.Invoke();
                OpenDailyPuzzle();
            }

        }

        private void DrawStatus()
        {
            if (string.IsNullOrEmpty(statusMessage) || Time.unscaledTime >= statusUntil)
            {
                return;
            }

            DrawRoundedPanel(new Rect(215f, 1750f, 650f, 76f), Navy, Darken(Navy, 0.18f), 28);
            GUI.Label(new Rect(235f, 1762f, 610f, 50f), statusMessage, hintText);
        }

        private void ShowStatus(string message)
        {
            statusMessage = message;
            statusUntil = Time.unscaledTime + 2.2f;
        }

        private void OpenLevelSelect()
        {
            LevelSelectController levelSelect = FindAnyObjectByType<LevelSelectController>();
            if (levelSelect == null)
            {
                levelSelect = gameObject.AddComponent<LevelSelectController>();
            }

            levelSelect.Begin();
            enabled = false;
        }

        private void OpenDailyPuzzle()
        {
            BottleGameController game = FindAnyObjectByType<BottleGameController>();
            if (game == null)
            {
                game = gameObject.AddComponent<BottleGameController>();
            }

            game.BeginDailyPuzzle();
            enabled = false;
        }

        private void OpenOnlineMatch()
        {
            OnlineMatchController online = FindAnyObjectByType<OnlineMatchController>();
            if (online == null)
            {
                online = gameObject.AddComponent<OnlineMatchController>();
            }

            online.Begin();
            enabled = false;
        }

        private bool DrawRoundedButton(
            Rect rect,
            string text,
            Color fill,
            Color border,
            GUIStyle textStyle)
        {
            GUIStyle background = GetPanelStyle(fill, border, 34);
            GUI.color = Shadow;
            GUI.Box(new Rect(rect.x + 6f, rect.y + 10f, rect.width, rect.height), GUIContent.none, background);
            GUI.color = White;
            bool clicked = GUI.Button(rect, text, MergeBackground(textStyle, background));
            if (clicked)
            {
                BackgroundMusicController.Play(Sfx.Tap);
            }

            return clicked;
        }

        private void DrawRoundedPanel(
            Rect rect,
            Color fill,
            Color border,
            int radius = 28)
        {
            GUI.Box(rect, GUIContent.none, GetPanelStyle(fill, border, radius));
        }

        private void DrawCircle(Rect rect)
        {
            GUI.DrawTexture(rect, GetCircleTexture(), ScaleMode.StretchToFill, true);
        }

        private GUIStyle GetPanelStyle(Color fill, Color border, int radius)
        {
            string key = $"{ColorUtility.ToHtmlStringRGBA(fill)}-{ColorUtility.ToHtmlStringRGBA(border)}-{radius}";
            if (panelStyles.TryGetValue(key, out GUIStyle style))
            {
                return style;
            }

            const int textureSize = 96;
            int textureRadius = Mathf.Clamp(radius, 8, 44);
            var texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
            {
                name = $"Rounded-{key}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            int borderWidth = 4;
            var pixels = new Color[textureSize * textureSize];
            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    bool outer = InsideRoundedRect(x, y, textureSize, textureSize, textureRadius);
                    bool inner = InsideRoundedRect(
                        x - borderWidth,
                        y - borderWidth,
                        textureSize - borderWidth * 2,
                        textureSize - borderWidth * 2,
                        Mathf.Max(1, textureRadius - borderWidth));

                    pixels[y * textureSize + x] = !outer
                        ? Color.clear
                        : inner ? fill : border;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            generatedTextures.Add(texture);

            int slice = textureRadius + 2;
            style = new GUIStyle
            {
                normal = { background = texture },
                hover = { background = texture },
                active = { background = texture },
                border = new RectOffset(slice, slice, slice, slice),
                padding = new RectOffset(16, 16, 8, 8)
            };
            panelStyles[key] = style;
            return style;
        }

        private Texture2D GetCircleTexture()
        {
            const string key = "circle-white";
            if (panelStyles.TryGetValue(key, out GUIStyle style))
            {
                return style.normal.background;
            }

            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Circle",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color[size * size];
            Vector2 center = new((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.49f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = Mathf.Clamp01(radius - distance + 1f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            generatedTextures.Add(texture);
            panelStyles[key] = new GUIStyle { normal = { background = texture } };
            return texture;
        }

        private Texture2D GetTurkishFlagTexture()
        {
            if (turkishFlagTexture != null)
            {
                return turkishFlagTexture;
            }

            const int width = 150;
            const int height = 100;
            Color flagRed = Html("#E30A17");
            var pixels = new Color[width * height];

            // Crescent and star proportions follow the official flag, scaled to the height.
            float g = height;
            var outerCenter = new Vector2(0.5f * g, 0.5f * g);
            float outerRadius = 0.25f * g;
            var innerCenter = new Vector2(0.5625f * g, 0.5f * g);
            float innerRadius = 0.2f * g;
            var starCenter = new Vector2(0.854f * g, 0.5f * g);
            float starRadius = 0.125f * g;
            var star = new Vector2[10];
            for (int point = 0; point < 10; point++)
            {
                // First point faces the crescent's opening (pointing left).
                float angle = Mathf.PI + point * Mathf.PI / 5f;
                float radius = point % 2 == 0 ? starRadius : starRadius * 0.382f;
                star[point] = starCenter + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    bool crescent = Vector2.Distance(p, outerCenter) <= outerRadius &&
                                    Vector2.Distance(p, innerCenter) > innerRadius;
                    pixels[y * width + x] = crescent || InsidePolygon(p, star) ? White : flagRed;
                }
            }

            turkishFlagTexture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Turkish-Language-Flag",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            turkishFlagTexture.SetPixels(pixels);
            turkishFlagTexture.Apply(false, true);
            generatedTextures.Add(turkishFlagTexture);
            return turkishFlagTexture;
        }

        private static bool InsidePolygon(Vector2 point, Vector2[] polygon)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                if ((polygon[i].y > point.y) != (polygon[j].y > point.y) &&
                    point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y) /
                    (polygon[j].y - polygon[i].y) + polygon[i].x)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        private Texture2D GetUkFlagTexture()
        {
            if (ukFlagTexture != null)
            {
                return ukFlagTexture;
            }

            const int width = 150;
            const int height = 96;
            Color flagNavy = Html("#173A74");
            Color flagRed = Html("#D62D3C");
            var pixels = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                float normalizedY = y / (height - 1f);
                for (int x = 0; x < width; x++)
                {
                    float normalizedX = x / (width - 1f);
                    float firstDiagonal = Mathf.Abs(normalizedY - normalizedX);
                    float secondDiagonal = Mathf.Abs(normalizedY - (1f - normalizedX));
                    Color pixel = flagNavy;

                    if (firstDiagonal < 0.13f || secondDiagonal < 0.13f)
                    {
                        pixel = White;
                    }
                    if (firstDiagonal < 0.045f || secondDiagonal < 0.045f)
                    {
                        pixel = flagRed;
                    }
                    if (Mathf.Abs(normalizedX - 0.5f) < 0.13f ||
                        Mathf.Abs(normalizedY - 0.5f) < 0.19f)
                    {
                        pixel = White;
                    }
                    if (Mathf.Abs(normalizedX - 0.5f) < 0.065f ||
                        Mathf.Abs(normalizedY - 0.5f) < 0.09f)
                    {
                        pixel = flagRed;
                    }

                    pixels[y * width + x] = pixel;
                }
            }

            ukFlagTexture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "English-Language-Flag",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            ukFlagTexture.SetPixels(pixels);
            ukFlagTexture.Apply(false, true);
            generatedTextures.Add(ukFlagTexture);
            return ukFlagTexture;
        }

        private static GUIStyle MergeBackground(GUIStyle textStyle, GUIStyle background)
        {
            var style = new GUIStyle(textStyle)
            {
                normal = { background = background.normal.background },
                hover = { background = background.normal.background },
                active = { background = background.normal.background },
                border = background.border,
                padding = background.padding
            };
            return style;
        }

        private void CreateStyles()
        {
            uiFont = Resources.Load<Font>("Fonts/Inter-Regular");
            if (uiFont == null)
            {
                uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            if (uiFont == null)
            {
                uiFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Segoe UI", "Arial", "Liberation Sans" },
                    32);
            }

            titleCoral = CreateTextStyle(116, Coral, FontStyle.Bold, TextAnchor.MiddleCenter);
            titleNavy = CreateTextStyle(112, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            topBarText = CreateTextStyle(40, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            coinBalanceText = CreateTextStyle(30, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            coinPlusText = CreateTextStyle(23, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            buttonText = CreateTextStyle(52, White, FontStyle.Bold, TextAnchor.MiddleCenter);
            secondaryButtonText = CreateTextStyle(39, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            bottleBrandText = CreateTextStyle(12, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            bottleNumberText = CreateTextStyle(30, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            bottleFooterText = CreateTextStyle(10, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            bottleMarkText = CreateTextStyle(1, Color.clear, FontStyle.Normal, TextAnchor.MiddleCenter);
            hintText = CreateTextStyle(27, White, FontStyle.Bold, TextAnchor.MiddleCenter);
            settingsTitleText = CreateTextStyle(58, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            settingLabelText = CreateTextStyle(35, Navy, FontStyle.Bold, TextAnchor.MiddleLeft);
            settingValueText = CreateTextStyle(32, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            languageText = CreateTextStyle(39, Navy, FontStyle.Bold, TextAnchor.MiddleLeft);
            settingsHintText = CreateTextStyle(22, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);

            // Playful display face for the logo, buttons and page titles.
            titleCoral.font = UiKit.LogoFont;
            titleNavy.font = UiKit.LogoFont;
            buttonText.font = UiKit.Display;
            secondaryButtonText.font = UiKit.Display;
            settingsTitleText.font = UiKit.Display;
        }

        private GUIStyle CreateTextStyle(
            int size,
            Color color,
            FontStyle fontStyle,
            TextAnchor alignment)
        {
            return new GUIStyle
            {
                font = fontStyle == FontStyle.Bold ? UiKit.Body : uiFont,
                fontSize = size,
                fontStyle = FontStyle.Normal,
                alignment = alignment,
                normal = { textColor = color },
                hover = { textColor = color },
                active = { textColor = color },
                wordWrap = false,
                clipping = TextClipping.Clip
            };
        }

        private static bool InsideRoundedRect(
            int x,
            int y,
            int width,
            int height,
            int radius)
        {
            if (x < 0 || y < 0 || x >= width || y >= height)
            {
                return false;
            }

            int nearestX = Mathf.Clamp(x, radius, width - radius - 1);
            int nearestY = Mathf.Clamp(y, radius, height - radius - 1);
            int dx = x - nearestX;
            int dy = y - nearestY;
            return dx * dx + dy * dy <= radius * radius;
        }

        private static Color Html(string html)
        {
            ColorUtility.TryParseHtmlString(html, out Color color);
            return color;
        }

        private static Color Darken(Color color, float amount)
        {
            return new Color(
                Mathf.Clamp01(color.r - amount),
                Mathf.Clamp01(color.g - amount),
                Mathf.Clamp01(color.b - amount),
                color.a);
        }

        private static Color Lighten(Color color, float amount)
        {
            return new Color(
                Mathf.Clamp01(color.r + amount),
                Mathf.Clamp01(color.g + amount),
                Mathf.Clamp01(color.b + amount),
                color.a);
        }
    }
}
