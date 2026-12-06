using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BottleBattle
{
    /// <summary>
    /// The first playable Bottle Battle mode. Players reorder the colored bottles
    /// on the upper shelf to match the hidden order on the lower shelf.
    /// </summary>
    public sealed class BottleGameController : MonoBehaviour
    {
        private const float DesignWidth = 1080f;
        private const float DesignHeight = 1920f;
        private const int FinalLevel = 100;
        private const string SavedLevelKey = "BottleOrder.CurrentLevel";
        private const string DailyRewardKeyPrefix = "BottleBattle.DailyReward.";
        private const float UpperTop = 560f;
        private const float UpperBase = 1000f;
        private const float LowerTop = 1150f;
        private const float LowerBase = 1536f;
        private const float SwapDuration = 0.24f;
        private const float RevealStep = 0.09f;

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
        private static readonly Color Grey = Html("#B9BDC2");
        private static readonly Color GreyDark = Html("#858B92");
        private static readonly Color Oak = Html("#C88538");
        private static readonly Color OakDark = Html("#8B5222");
        private static readonly Color SkyBlue = Html("#35BCE9");
        private static readonly Color DeepBlue = Html("#0879AA");
        private static readonly Color White = Color.white;
        private static readonly Color Shadow = new(0.08f, 0.18f, 0.24f, 0.22f);

        private static readonly Color[] BottleColors =
        {
            Coral, Cyan, Lime, Gold, Purple, Orange, Teal
        };

        private readonly Dictionary<string, GUIStyle> panelStyles = new();
        private readonly List<Texture2D> generatedTextures = new();
        private readonly List<int> currentOrder = new();
        private readonly List<int> targetOrder = new();
        private readonly List<Rect> upperBottleRects = new();
        private readonly HashSet<int> colorHintSlots = new();
        private readonly HashSet<int> shapeHintSlots = new();

        private Font uiFont;
        private Texture2D completionStarTexture;
        private Texture2D coinIconTexture;
        private GUIStyle headerStyle;
        private GUIStyle titleStyle;
        private GUIStyle subtitleStyle;
        private GUIStyle correctCountStyle;
        private GUIStyle buttonStyle;
        private GUIStyle bottleBrandStyle;
        private GUIStyle bottleNumberStyle;
        private GUIStyle bottleFooterStyle;
        private GUIStyle bottleMarkStyle;
        private GUIStyle completionStyle;
        private GUIStyle popupTitleStyle;
        private GUIStyle popupStatStyle;
        private GUIStyle popupSmallStyle;
        private GUIStyle earnedStarStyle;
        private GUIStyle emptyStarStyle;
        private GUIStyle depthPopupTitleStyle;
        private GUIStyle depthPopupTitleShadowStyle;
        private GUIStyle depthPopupStatStyle;
        private GUIStyle depthPopupSmallStyle;
        private GUIStyle depthPopupLevelStyle;
        private GUIStyle tutorialTitleStyle;
        private GUIStyle tutorialMessageStyle;
        private GUIStyle tutorialArrowStyle;
        private GUIStyle tutorialHintStyle;
        private GUIStyle hintPopupTitleStyle;
        private GUIStyle hintOptionTitleStyle;
        private GUIStyle hintOptionDescriptionStyle;
        private GUIStyle hintCoinStyle;
        private GUIStyle hintPriceStyle;

        private int currentLevel;
        private int moveCount;
        private int minimumMoves;
        private int moveLimit;
        private int earnedStars;
        private int earnedCoins;
        private int bestMoveCount;
        private int draggedIndex = -1;
        private Vector2 dragPosition;
        private bool completed;
        private bool failed;
        private bool allLevelsCompleted;
        private bool tutorialActive;
        private bool dailyPuzzleMode;
        private bool dailyRewardAlreadyClaimed;
        private bool onlinePuzzleMode;
        private bool onlineMatchFinished;
        private bool onlinePlayerWon;
        private bool hintPopupOpen;
        private bool singleBottleHintPurchased;
        private bool shapeHintPurchased;
        private bool fullRevealHintPurchased;
        private int tutorialStage;
        private int tutorialSourceIndex;
        private int tutorialTargetIndex;
        private int correctBeforeSwap;
        private int debugRevealTapCount;
        private string tutorialMessage = string.Empty;
        private string hintMessage = string.Empty;
        private string dailyPuzzleDateKey = string.Empty;
        private string dailyPuzzleDateLabel = string.Empty;

        private static readonly string[] TurkishMonths =
        {
            "OCAK", "ŞUBAT", "MART", "NİSAN", "MAYIS", "HAZİRAN",
            "TEMMUZ", "AĞUSTOS", "EYLÜL", "EKİM", "KASIM", "ARALIK"
        };
        private OnlineMatchController onlineSession;
        private float tutorialResultUntil;
        private float hintMessageUntil;
        private float completionPopupReadyAt;
        private bool completionPopupSoundPlayed;
        private float completedAt;
        private float swapStartedAt = -10f;
        private int slideIndexA = -1;
        private int slideIndexB = -1;
        private Vector2 slideFromA;
        private Vector2 slideFromB;
        private Rect lastDragRect;
        private int lastCorrectDelta;
        private float correctDeltaUntil;

        public void Begin()
        {
            enabled = true;
            int savedLevel = PlayerPrefs.GetInt(SavedLevelKey, 1);
            LoadLevel(Mathf.Clamp(savedLevel, 1, FinalLevel));
        }

        public void BeginLevel(int level)
        {
            enabled = true;
            LoadLevel(Mathf.Clamp(level, 1, FinalLevel));
        }

        public void BeginDailyPuzzle()
        {
            enabled = true;
            LoadDailyPuzzle();
        }

        public void BeginOnlineMatch(int seed, int bottleCount, OnlineMatchController session)
        {
            enabled = true;
            LoadOnlinePuzzle(seed, bottleCount, session);
        }

        public void ReceiveOnlineResult(bool won)
        {
            if (!onlinePuzzleMode || onlineMatchFinished)
            {
                return;
            }
            onlineMatchFinished = true;
            onlinePlayerWon = won;
            draggedIndex = -1;
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
        }

        private void OnEnable()
        {
            completionStarTexture ??= Resources.Load<Texture2D>("UI/completion-star");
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

        private void LoadLevel(int level)
        {
            bool enteringDifferentLevel = dailyPuzzleMode || onlinePuzzleMode || currentLevel != level;
            dailyPuzzleMode = false;
            onlinePuzzleMode = false;
            onlineSession = null;
            currentLevel = Mathf.Clamp(level, 1, FinalLevel);
            completed = false;
            failed = false;
            allLevelsCompleted = false;
            completionPopupReadyAt = 0f;
            completionPopupSoundPlayed = false;
            moveCount = 0;
            minimumMoves = 0;
            earnedStars = 0;
            earnedCoins = 0;
            bestMoveCount = PlayerPrefs.GetInt(GetBestMovesKey(currentLevel), 0);
            draggedIndex = -1;
            ResetTransientVisuals();
            hintPopupOpen = false;
            hintMessage = string.Empty;
            hintMessageUntil = 0f;
            if (enteringDifferentLevel)
            {
                colorHintSlots.Clear();
                shapeHintSlots.Clear();
                singleBottleHintPurchased = false;
                shapeHintPurchased = false;
                fullRevealHintPurchased = false;
                debugRevealTapCount = 0;
            }
            // The first three levels are guided lessons every time they are played.
            tutorialActive = currentLevel <= 3;
            tutorialStage = 0;
            tutorialResultUntil = 0f;
            currentOrder.Clear();
            targetOrder.Clear();

            int bottleCount = GetBottleCount(currentLevel);
            var random = new System.Random(currentLevel * 7919 + 104729);
            int availableTypeCount = GetAvailableBottleTypeCount(currentLevel);

            var availableBottleIds = new List<int>(availableTypeCount);
            for (int index = 0; index < availableTypeCount; index++)
            {
                availableBottleIds.Add(index);
            }

            Shuffle(availableBottleIds, random);
            for (int index = 0; index < bottleCount; index++)
            {
                targetOrder.Add(availableBottleIds[index]);
            }
            Shuffle(targetOrder, random);
            currentOrder.AddRange(targetOrder);

            int maxStartingCorrect = bottleCount <= 3 ? 1 : Mathf.Max(1, bottleCount / 4);
            int shuffleAttempts = 0;
            do
            {
                Shuffle(currentOrder, random);
                shuffleAttempts++;
            }
            while ((OrdersMatch() || GetCorrectCount() > maxStartingCorrect) &&
                   bottleCount > 1 &&
                   shuffleAttempts < 128);

            SetupTutorialMove();
            minimumMoves = CalculateMinimumMoves(currentOrder, targetOrder);
            moveLimit = minimumMoves > 5 ? 15 : Mathf.Max(1, minimumMoves * 3);
        }

        private void LoadDailyPuzzle()
        {
            DateTime today = DateTime.Now.Date;
            string newDateKey = today.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            bool enteringDifferentDaily = !dailyPuzzleMode || dailyPuzzleDateKey != newDateKey;
            dailyPuzzleMode = true;
            onlinePuzzleMode = false;
            onlineSession = null;
            dailyPuzzleDateKey = newDateKey;
            dailyPuzzleDateLabel = Loc.Turkish
                ? $"{today.Day} {TurkishMonths[today.Month - 1]}"
                : today.ToString("MMM dd", CultureInfo.InvariantCulture).ToUpperInvariant();
            dailyRewardAlreadyClaimed = PlayerPrefs.GetInt(DailyRewardKeyPrefix + dailyPuzzleDateKey, 0) == 1;

            completed = false;
            failed = false;
            allLevelsCompleted = false;
            completionPopupReadyAt = 0f;
            completionPopupSoundPlayed = false;
            moveCount = 0;
            minimumMoves = 0;
            earnedStars = 0;
            earnedCoins = 0;
            bestMoveCount = PlayerPrefs.GetInt(GetDailyBestMovesKey(dailyPuzzleDateKey), 0);
            draggedIndex = -1;
            ResetTransientVisuals();
            hintPopupOpen = false;
            hintMessage = string.Empty;
            hintMessageUntil = 0f;
            if (enteringDifferentDaily)
            {
                colorHintSlots.Clear();
                shapeHintSlots.Clear();
                singleBottleHintPurchased = false;
                shapeHintPurchased = false;
                fullRevealHintPurchased = false;
                debugRevealTapCount = 0;
            }

            tutorialActive = false;
            tutorialStage = 3;
            tutorialResultUntil = 0f;
            currentOrder.Clear();
            targetOrder.Clear();

            int dateNumber = today.Year * 10000 + today.Month * 100 + today.Day;
            int bottleCount = 10 + dateNumber % 3;
            var random = new System.Random(unchecked(dateNumber * 7919 + 208081));
            var availableBottleIds = new List<int>(BottleSpriteCatalog.BottleCount);
            for (int index = 0; index < BottleSpriteCatalog.BottleCount; index++)
            {
                availableBottleIds.Add(index);
            }

            Shuffle(availableBottleIds, random);
            for (int index = 0; index < bottleCount; index++)
            {
                targetOrder.Add(availableBottleIds[index]);
            }
            Shuffle(targetOrder, random);
            currentOrder.AddRange(targetOrder);

            int maxStartingCorrect = Mathf.Max(1, bottleCount / 5);
            int shuffleAttempts = 0;
            do
            {
                Shuffle(currentOrder, random);
                shuffleAttempts++;
            }
            while ((OrdersMatch() || GetCorrectCount() > maxStartingCorrect) && shuffleAttempts < 128);

            minimumMoves = CalculateMinimumMoves(currentOrder, targetOrder);
            // Larger daily puzzles get a wider one-star recovery range.
            int dailyMoveMultiplier = minimumMoves > 7 ? 4 : 3;
            moveLimit = Mathf.Max(1, minimumMoves * dailyMoveMultiplier);
        }

        private void LoadOnlinePuzzle(int seed, int requestedBottleCount, OnlineMatchController session)
        {
            dailyPuzzleMode = false;
            onlinePuzzleMode = true;
            onlineSession = session;
            onlineMatchFinished = false;
            onlinePlayerWon = false;
            currentLevel = 0;
            completed = false;
            failed = false;
            allLevelsCompleted = false;
            completionPopupReadyAt = 0f;
            completionPopupSoundPlayed = false;
            moveCount = 0;
            minimumMoves = 0;
            moveLimit = int.MaxValue;
            earnedStars = 0;
            earnedCoins = 0;
            bestMoveCount = 0;
            draggedIndex = -1;
            ResetTransientVisuals();
            hintPopupOpen = false;
            hintMessage = string.Empty;
            hintMessageUntil = 0f;
            colorHintSlots.Clear();
            shapeHintSlots.Clear();
            singleBottleHintPurchased = false;
            shapeHintPurchased = false;
            fullRevealHintPurchased = false;
            debugRevealTapCount = 0;
            tutorialActive = false;
            tutorialStage = 3;
            tutorialResultUntil = 0f;
            currentOrder.Clear();
            targetOrder.Clear();

            int bottleCount = Mathf.Clamp(requestedBottleCount, 10, 12);
            var random = new System.Random(seed);
            var availableBottleIds = new List<int>(BottleSpriteCatalog.BottleCount);
            for (int index = 0; index < BottleSpriteCatalog.BottleCount; index++)
            {
                availableBottleIds.Add(index);
            }
            Shuffle(availableBottleIds, random);
            for (int index = 0; index < bottleCount; index++)
            {
                targetOrder.Add(availableBottleIds[index]);
            }
            Shuffle(targetOrder, random);
            currentOrder.AddRange(targetOrder);

            int maxStartingCorrect = Mathf.Max(1, bottleCount / 5);
            int shuffleAttempts = 0;
            do
            {
                Shuffle(currentOrder, random);
                shuffleAttempts++;
            }
            while ((OrdersMatch() || GetCorrectCount() > maxStartingCorrect) && shuffleAttempts < 128);

            minimumMoves = CalculateMinimumMoves(currentOrder, targetOrder);
        }

        private void ResetTransientVisuals()
        {
            completedAt = 0f;
            swapStartedAt = -10f;
            slideIndexA = -1;
            slideIndexB = -1;
            lastCorrectDelta = 0;
            correctDeltaUntil = 0f;
        }

        private static int GetBottleCount(int level)
        {
            if (level == 1)
            {
                return 2;
            }

            if (level == 2)
            {
                return 3;
            }

            if (level <= 5)
            {
                return 4;
            }

            if (level <= 10)
            {
                return 5;
            }

            if (level <= 20)
            {
                return 6;
            }

            if (level <= 35)
            {
                return 7;
            }

            if (level <= 50)
            {
                return 8;
            }

            if (level <= 70)
            {
                return 9;
            }

            return 10;
        }

        private static int GetAvailableBottleTypeCount(int level)
        {
            if (level <= 10)
            {
                return 7;
            }

            if (level <= 30)
            {
                return 10;
            }

            if (level <= 60)
            {
                return 15;
            }

            return BottleSpriteCatalog.BottleCount;
        }

        private static void Shuffle(List<int> values, System.Random random)
        {
            for (int index = values.Count - 1; index > 0; index--)
            {
                int other = random.Next(index + 1);
                (values[index], values[other]) = (values[other], values[index]);
            }
        }

        private void OnGUI()
        {
            if (uiFont == null)
            {
                CreateStyles();
            }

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

            AdvanceTutorial();
            DrawBackground();
            DrawHeader();
            DrawPuzzle();
            if (tutorialActive && !failed && !hintPopupOpen)
            {
                DrawTutorial();
            }
            HandleDrag(Event.current);
            DrawBottomAction();
            if (hintPopupOpen)
            {
                DrawHintPopup();
            }
            else if (onlineMatchFinished)
            {
                DrawOnlineResultPopup();
            }
            else if (onlinePuzzleMode && completed)
            {
                DrawOnlineFinishPending();
            }
            else if (failed)
            {
                DrawFailurePopup();
            }
            else if (completed && Time.unscaledTime >= completionPopupReadyAt)
            {
                if (!completionPopupSoundPlayed && Event.current.type == EventType.Repaint)
                {
                    completionPopupSoundPlayed = true;
                    if (earnedCoins > 0)
                    {
                        BackgroundMusicController.Play(Sfx.Coin);
                    }
                }

                DrawDepthCompletionPopup();
            }

            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }

        private void DrawBackground()
        {
            GUI.color = UiKit.Tint(UiKit.Cream);
            GUI.DrawTexture(new Rect(0f, 0f, DesignWidth, DesignHeight), Texture2D.whiteTexture);
            GUI.color = White;
        }

        private void DrawHeader()
        {
            if (UiKit.Button(
                    new Rect(44f, 48f, 124f, 124f),
                    "<",
                    White,
                    UiKit.CreamLine,
                    UiKit.Text(64, UiKit.Navy, true),
                    40f,
                    9f))
            {
                if (tutorialActive && tutorialStage < 3)
                {
                    tutorialMessage = Loc.T("COMPLETE THE HIGHLIGHTED TUTORIAL MOVE FIRST.", "ÖNCE VURGULANAN EĞİTİM HAMLESİNİ YAP.");
                }
                else if (onlinePuzzleMode && onlineSession != null)
                {
                    onlineSession.ForfeitAndExit();
                    enabled = false;
                }
                else
                {
                    ReturnToMenu();
                }
            }

            string title = onlinePuzzleMode ? Loc.T("ONLINE MATCH", "ÇEVRİMİÇİ MAÇ") : dailyPuzzleMode ? Loc.T("DAILY PUZZLE", "GÜNLÜK BULMACA") : Loc.T($"LEVEL {currentLevel}", $"SEVİYE {currentLevel}");
            int chapter = UiKit.ChapterOf(currentLevel);
            string subtitle = onlinePuzzleMode
                ? Loc.T("FIRST TO FINISH WINS", "İLK BİTİREN KAZANIR")
                : dailyPuzzleMode
                    ? dailyPuzzleDateLabel
                    : Loc.T($"CHAPTER {chapter + 1} · {UiKit.ChapterName(chapter)}", $"BÖLÜM {chapter + 1} · {UiKit.ChapterName(chapter)}");
            GUI.Label(
                new Rect(190f, 44f, 570f, 84f),
                title,
                UiKit.Text(dailyPuzzleMode || onlinePuzzleMode ? 60 : 72, UiKit.Navy, true));
            GUI.Label(new Rect(190f, 126f, 570f, 44f), subtitle, UiKit.Text(28, UiKit.Muted));

            if (!onlinePuzzleMode)
            {
                Rect pill = new(780f, 68f, 256f, 84f);
                UiKit.Panel(pill, UiKit.Navy, 42f);
                DrawCoinIcon(new Rect(pill.x + 12f, pill.y + 12f, 60f, 60f));
                GUI.Label(
                    new Rect(pill.x + 78f, pill.y, pill.width - 92f, pill.height),
                    CoinWallet.Balance.ToString("N0", CultureInfo.InvariantCulture),
                    UiKit.Text(34, White));
            }
        }

        private void DrawStatusCard()
        {
            Rect card = new(44f, 214f, 992f, 300f);
            UiKit.RaisedPanel(card, White, UiKit.CreamLine, 60f, 12f);

            int correct = GetCorrectCount();
            int total = Mathf.Max(1, targetOrder.Count);
            GUIStyle countStyle = UiKit.Text(104, UiKit.Navy, true, TextAnchor.MiddleLeft);
            GUIStyle totalStyle = UiKit.Text(60, UiKit.Muted, true, TextAnchor.MiddleLeft);
            string countText = correct.ToString(CultureInfo.InvariantCulture);
            string totalText = $" / {targetOrder.Count}";
            float x = card.x + 48f;
            float countWidth = countStyle.CalcSize(new GUIContent(countText)).x;
            GUI.Label(new Rect(x, card.y + 22f, countWidth + 8f, 116f), countText, countStyle);
            x += countWidth + 2f;
            float totalWidth = totalStyle.CalcSize(new GUIContent(totalText)).x;
            GUI.Label(new Rect(x, card.y + 44f, totalWidth + 8f, 90f), totalText, totalStyle);
            x += totalWidth + 26f;
            GUI.Label(
                new Rect(x, card.y + 48f, 440f, 84f),
                Loc.T("IN THE RIGHT PLACE", "DOĞRU YERDE"),
                UiKit.Text(32, UiKit.Navy, false, TextAnchor.MiddleLeft));

            if (Time.unscaledTime < correctDeltaUntil)
            {
                string deltaText = lastCorrectDelta > 0
                    ? $"+{lastCorrectDelta}"
                    : lastCorrectDelta < 0
                        ? lastCorrectDelta.ToString(CultureInfo.InvariantCulture)
                        : "±0";
                Color fill = lastCorrectDelta > 0 ? UiKit.LimeSoft : lastCorrectDelta < 0 ? UiKit.CoralSoft : UiKit.Track;
                Color text = lastCorrectDelta > 0 ? UiKit.LimeText : lastCorrectDelta < 0 ? UiKit.CoralDark : UiKit.Muted;
                Rect badge = new(card.xMax - 196f, card.y + 46f, 148f, 84f);
                UiKit.Panel(badge, fill, 42f);
                GUI.Label(badge, deltaText, UiKit.Text(50, text, true));
            }

            const float gap = 16f;
            float lightsLeft = card.x + 48f;
            float lightWidth = (card.width - 96f - gap * (total - 1)) / total;
            for (int index = 0; index < total; index++)
            {
                UiKit.Panel(
                    new Rect(lightsLeft + index * (lightWidth + gap), card.y + 158f, lightWidth, 30f),
                    index < correct ? UiKit.Lime : UiKit.Track,
                    15f);
            }

            string movesText;
            string goalText;
            if (onlinePuzzleMode)
            {
                movesText = Loc.T($"MOVES  {moveCount}", $"HAMLE  {moveCount}");
                goalText = Loc.T("NO MOVE LIMIT", "HAMLE SINIRI YOK");
            }
            else
            {
                // Show how many moves are left, and the best star count still reachable.
                movesText = Loc.T($"{UiKit.Moves(Mathf.Max(0, moveLimit - moveCount))} LEFT", $"{UiKit.Moves(Mathf.Max(0, moveLimit - moveCount))} KALDI");
                int reachable = CalculateStars(moveCount + 1);
                int upTo = GetStarLimit(reachable);
                goalText = reachable > 1
                    ? Loc.T($"{reachable}★ IN {upTo} OR FEWER", $"{reachable}★ EN FAZLA {upTo} HAMLE")
                    : Loc.T($"1★ UP TO {upTo}", $"1★ EN FAZLA {upTo} HAMLE");
            }
            GUI.Label(
                new Rect(card.x + 48f, card.y + 212f, 440f, 56f),
                movesText,
                UiKit.Text(30, UiKit.Muted, false, TextAnchor.MiddleLeft));
            GUI.Label(
                new Rect(card.xMax - 488f, card.y + 212f, 440f, 56f),
                goalText,
                UiKit.Text(30, UiKit.Muted, false, TextAnchor.MiddleRight));
        }

        private void DrawPuzzle()
        {
            DrawStatusCard();
            DrawShelfArea(UpperTop, UpperBase, currentOrder, revealColors: true, interactive: true);

            string dividerText = completed ? Loc.T("PERFECT ORDER!", "MÜKEMMEL SIRA!") : failed ? Loc.T("OUT OF MOVES", "HAMLE KALMADI") : Loc.T("MATCH THIS ORDER", "BU SIRAYI BUL");
            Color dividerColor = completed ? UiKit.LimeText : failed ? UiKit.CoralDark : UiKit.Brown;
            GUIStyle dividerStyle = UiKit.Text(40, dividerColor, true);
            float textWidth = dividerStyle.CalcSize(new GUIContent(dividerText)).x + 56f;
            const float dividerY = 1104f;
            float lineWidth = (DesignWidth - textWidth) * 0.5f - 64f;
            UiKit.Panel(new Rect(64f, dividerY - 3f, lineWidth, 6f), UiKit.CreamLine, 3f);
            UiKit.Panel(new Rect((DesignWidth + textWidth) * 0.5f, dividerY - 3f, lineWidth, 6f), UiKit.CreamLine, 3f);
            GUI.Label(new Rect(0f, dividerY - 32f, DesignWidth, 64f), dividerText, dividerStyle);

            int revealCount = completed
                ? Mathf.FloorToInt((Time.unscaledTime - completedAt) / RevealStep) + 1
                : 0;
            DrawShelfArea(
                LowerTop,
                LowerBase,
                targetOrder,
                revealColors: false,
                interactive: false,
                applyHints: true,
                revealCount: revealCount);
        }

        private void DrawShelfArea(
            float top,
            float shelfTop,
            List<int> order,
            bool revealColors,
            bool interactive,
            bool applyHints = false,
            int revealCount = 0)
        {
            const float left = 56f;
            const float right = 1024f;
            const float sink = 14f;
            if (order.Count == 0)
            {
                return;
            }

            float density = Mathf.InverseLerp(2f, 10f, order.Count);
            float gap = Mathf.Lerp(40f, 8f, density);
            float bottleWidth = Mathf.Min(
                170f,
                (right - left - gap * (order.Count - 1)) / order.Count);
            float usedWidth = bottleWidth * order.Count + gap * (order.Count - 1);
            float startX = left + (right - left - usedWidth) * 0.5f;
            float bottleHeight = Mathf.Min(Mathf.Lerp(400f, 330f, density), shelfTop + sink - top);

            DrawShelf(shelfTop);

            if (interactive)
            {
                upperBottleRects.Clear();
            }

            float slideT = Mathf.Clamp01((Time.unscaledTime - swapStartedAt) / SwapDuration);
            bool sliding = interactive && slideT < 1f;
            float eased = 1f - Mathf.Pow(1f - slideT, 3f);

            for (int index = 0; index < order.Count; index++)
            {
                float x = startX + index * (bottleWidth + gap);
                var bottleRect = new Rect(x, shelfTop + sink - bottleHeight, bottleWidth, bottleHeight);

                if (interactive)
                {
                    upperBottleRects.Add(bottleRect);
                }

                if (interactive && draggedIndex == index)
                {
                    UiKit.Outline(
                        new Rect(bottleRect.center.x - 36f, bottleRect.yMax - 92f, 72f, 72f),
                        UiKit.CardShadow,
                        22f,
                        5f);
                    continue;
                }

                Rect drawRect = bottleRect;
                if (sliding && index == slideIndexA)
                {
                    drawRect.position = Vector2.Lerp(slideFromA, bottleRect.position, eased);
                }
                else if (sliding && index == slideIndexB)
                {
                    drawRect.position = Vector2.Lerp(slideFromB, bottleRect.position, eased);
                    drawRect.y -= Mathf.Sin(slideT * Mathf.PI) * 70f;
                }

                bool showColor = revealColors ||
                                 index < revealCount ||
                                 (applyHints && (fullRevealHintPurchased || colorHintSlots.Contains(index)));
                bool showShape = applyHints && !showColor && shapeHintSlots.Contains(index);
                if (showColor)
                {
                    DrawBottle(drawRect, BottleColors[order[index] % BottleColors.Length], order[index], true);
                }
                else if (!showShape || !DrawGrayscaleSpriteBottle(drawRect, order[index]))
                {
                    DrawCoveredBottle(drawRect);
                }

                if (applyHints && index == 0 && !completed)
                {
                    HandleDebugRevealTap(bottleRect);
                }
            }

            if (interactive && draggedIndex >= 0 && draggedIndex < order.Count)
            {
                int hoverIndex = FindBottleAt(dragPosition);
                if (hoverIndex >= 0 && hoverIndex != draggedIndex)
                {
                    Rect hover = upperBottleRects[hoverIndex];
                    UiKit.Outline(
                        new Rect(hover.x - 12f, hover.y - 16f, hover.width + 24f, hover.height + 12f),
                        UiKit.Cyan,
                        36f,
                        7f);
                }

                DrawLiftedBottle(order[draggedIndex], GetDraggedRect(upperBottleRects[draggedIndex], top, shelfTop));
            }
        }

        private Rect GetDraggedRect(Rect original, float top, float shelfTop)
        {
            const float lift = 1.12f;
            float width = original.width * lift;
            float height = original.height * lift;
            float y = Mathf.Clamp(dragPosition.y - height * 0.55f, top - 40f, shelfTop - height - 20f);
            return new Rect(dragPosition.x - width * 0.5f, y, width, height);
        }

        private void DrawLiftedBottle(int identity, Rect rect)
        {
            lastDragRect = rect;
            UiKit.Circle(
                new Rect(rect.center.x - rect.width * 0.4f, UpperBase - 6f, rect.width * 0.8f, 26f),
                UiKit.SoftShadow);
            Matrix4x4 previousMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(-6f, rect.center);
            DrawBottle(rect, BottleColors[identity % BottleColors.Length], identity, true);
            GUI.matrix = previousMatrix;
        }

        private void DrawShelf(float shelfTop)
        {
            UiKit.Panel(new Rect(60f, shelfTop + 34f, 960f, 46f), UiKit.SoftShadow, 23f);
            UiKit.Panel(new Rect(36f, shelfTop + 10f, 1008f, 50f), UiKit.OakDark, 25f);
            UiKit.Panel(new Rect(36f, shelfTop, 1008f, 44f), UiKit.Oak, 22f);
        }

        /// <summary>Hidden target bottle: a covered bottle in the same style as the shelf, with a question mark.</summary>
        private void DrawCoveredBottle(Rect rect)
        {
            float bodyHeight = rect.height * 0.74f;
            float bodyWidth = Mathf.Min(rect.width * 0.86f, bodyHeight * 0.4f);
            float neckWidth = bodyWidth * 0.46f;
            float neckHeight = rect.height * 0.12f;
            float capWidth = bodyWidth * 0.42f;
            float capHeight = rect.height * 0.08f;
            float centerX = rect.center.x;

            Rect body = new(centerX - bodyWidth * 0.5f, rect.yMax - bodyHeight, bodyWidth, bodyHeight);
            Rect neck = new(centerX - neckWidth * 0.5f, body.y - neckHeight + 8f, neckWidth, neckHeight);
            Rect cap = new(centerX - capWidth * 0.5f, neck.y - capHeight + 4f, capWidth, capHeight);

            UiKit.Panel(cap, UiKit.CoverCap, capWidth * 0.3f);
            UiKit.Panel(neck, UiKit.CoverShade, 6f);
            UiKit.Panel(body, UiKit.CoverShade, bodyWidth * 0.36f);
            UiKit.Panel(new Rect(body.x, body.y, body.width * 0.8f, body.height), UiKit.CoverLight, bodyWidth * 0.36f);
            GUI.Label(
                body,
                "?",
                UiKit.Text(Mathf.RoundToInt(Mathf.Clamp(bodyWidth * 0.62f, 28f, 72f)), UiKit.CoverMark, true));
        }

        private void DrawBottle(Rect rect, Color color, int identity, bool colored)
        {
            if (colored && DrawSpriteBottle(rect, identity))
            {
                return;
            }

            float capHeight = Mathf.Max(22f, rect.height * 0.10f);
            float neckWidth = rect.width * 0.48f;
            float neckHeight = rect.height * 0.13f;
            float neckX = rect.center.x - neckWidth * 0.5f;
            float bodyTop = rect.y + capHeight + neckHeight * 0.62f;
            float bodyHeight = rect.yMax - bodyTop;
            Color edge = colored ? Darken(color, 0.28f) : GreyDark;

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
                colored ? Darken(color, 0.13f) : Darken(Grey, 0.09f),
                Color.clear,
                Mathf.RoundToInt(rect.width * 0.07f));
            DrawRoundedPanel(
                new Rect(
                    rect.x + rect.width * 0.10f,
                    rect.yMax - bodyHeight * 0.13f,
                    rect.width * 0.80f,
                    bodyHeight * 0.09f),
                colored ? Darken(color, 0.17f) : Darken(Grey, 0.10f),
                Color.clear,
                10);

            DrawRoundedPanel(
                new Rect(neckX, rect.y + capHeight * 0.75f, neckWidth, neckHeight),
                color,
                edge,
                Mathf.RoundToInt(neckWidth * 0.25f));
            DrawRoundedPanel(
                new Rect(neckX - 5f, rect.y, neckWidth + 10f, capHeight),
                colored ? Lighten(color, 0.08f) : Lighten(Grey, 0.06f),
                edge,
                12);

            GUI.color = new Color(1f, 1f, 1f, colored ? 0.30f : 0.16f);
            for (int groove = 1; groove <= 3; groove++)
            {
                float grooveX = neckX - 5f + (neckWidth + 10f) * groove / 4f;
                GUI.DrawTexture(
                    new Rect(grooveX, rect.y + 4f, 2f, Mathf.Max(8f, capHeight - 8f)),
                    Texture2D.whiteTexture);
            }

            GUI.color = new Color(1f, 1f, 1f, colored ? 0.22f : 0.12f);
            DrawRoundedPanel(
                new Rect(rect.x + rect.width * 0.12f, bodyTop + 10f, rect.width * 0.17f, rect.height * 0.52f),
                GUI.color,
                Color.clear,
                10);
            GUI.color = new Color(1f, 1f, 1f, colored ? 0.46f : 0.20f);
            DrawCircle(
                new Rect(
                    rect.x + rect.width * 0.27f,
                    bodyTop + bodyHeight * 0.09f,
                    rect.width * 0.10f,
                    rect.width * 0.10f));
            GUI.color = White;

            if (colored)
            {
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
                    bottleBrandStyle);
                GUI.Label(
                    new Rect(labelRect.x, labelRect.y + labelHeight * 0.20f, labelRect.width, labelHeight * 0.54f),
                    $"{identity + 1:00}",
                    bottleNumberStyle);
                GUI.Label(
                    new Rect(labelRect.x, labelRect.y + labelHeight * 0.69f, labelRect.width, labelHeight * 0.23f),
                    "ORDER",
                    bottleFooterStyle);

                string mark = (identity % 4) switch
                {
                    0 => "●",
                    1 => "≈",
                    2 => "◆",
                    _ => "☀"
                };
                GUI.Label(
                    new Rect(rect.x, bodyTop + (rect.yMax - bodyTop) * 0.39f, rect.width, rect.height * 0.25f),
                    mark,
                    bottleMarkStyle);
            }
        }

        private bool DrawSpriteBottle(Rect rect, int identity)
        {
            if (!BottleSpriteCatalog.TryGet(
                    identity,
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

        private bool DrawGrayscaleSpriteBottle(Rect rect, int identity)
        {
            if (!BottleSpriteCatalog.TryGetGrayscale(
                    identity,
                    out Texture2D texture,
                    out Rect textureCoordinates,
                    out float aspectRatio))
            {
                return false;
            }

            GUI.color = Shadow;
            DrawCircle(new Rect(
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

        private void HandleDrag(Event guiEvent)
        {
            if (completed || failed || onlineMatchFinished || hintPopupOpen || upperBottleRects.Count == 0)
            {
                return;
            }

            if (guiEvent.type == EventType.MouseDown && guiEvent.button == 0)
            {
                for (int index = 0; index < upperBottleRects.Count; index++)
                {
                    if (!upperBottleRects[index].Contains(guiEvent.mousePosition))
                    {
                        continue;
                    }

                    if (tutorialActive && tutorialStage < 2 && index != tutorialSourceIndex)
                    {
                        guiEvent.Use();
                        return;
                    }

                    if (tutorialActive && tutorialStage == 2)
                    {
                        guiEvent.Use();
                        return;
                    }

                    draggedIndex = index;
                    dragPosition = guiEvent.mousePosition;
                    BackgroundMusicController.Play(Sfx.Pickup, 0.8f);
                    correctBeforeSwap = GetCorrectCount();
                    if (tutorialActive && tutorialStage == 0)
                    {
                        tutorialStage = 1;
                        tutorialMessage = Loc.T("DROP IT ON THE OTHER HIGHLIGHTED BOTTLE.", "DİĞER VURGULANAN ŞİŞENİN ÜSTÜNE BIRAK.");
                    }
                    guiEvent.Use();
                    break;
                }
            }
            else if (guiEvent.type == EventType.MouseDrag && draggedIndex >= 0)
            {
                dragPosition = guiEvent.mousePosition;
                guiEvent.Use();
            }
            else if (guiEvent.type == EventType.MouseUp && draggedIndex >= 0)
            {
                int droppedOnIndex = FindBottleAt(guiEvent.mousePosition);
                if (tutorialActive && tutorialStage == 1 && droppedOnIndex != tutorialTargetIndex)
                {
                    draggedIndex = -1;
                    tutorialStage = 0;
                    tutorialMessage = Loc.T("DRAG THE HIGHLIGHTED BOTTLE. ONLY THE GLOWING TARGET WILL WORK.", "VURGULANAN ŞİŞEYİ SÜRÜKLE. SADECE PARLAYAN HEDEF ÇALIŞIR.");
                    guiEvent.Use();
                    return;
                }

                if (droppedOnIndex >= 0 && droppedOnIndex != draggedIndex)
                {
                    (currentOrder[draggedIndex], currentOrder[droppedOnIndex]) =
                        (currentOrder[droppedOnIndex], currentOrder[draggedIndex]);
                    moveCount++;
                    BackgroundMusicController.PlayDropSound();

                    // The dropped bottle settles from where it was released; the displaced one hops across.
                    slideIndexA = droppedOnIndex;
                    slideFromA = lastDragRect.position;
                    slideIndexB = draggedIndex;
                    slideFromB = upperBottleRects[droppedOnIndex].position;
                    swapStartedAt = Time.unscaledTime;

                    int correctDelta = GetCorrectCount() - correctBeforeSwap;
                    lastCorrectDelta = correctDelta;
                    if (correctDelta > 0)
                    {
                        BackgroundMusicController.Play(Sfx.Correct, 0.75f);
                    }
                    else if (correctDelta < 0)
                    {
                        BackgroundMusicController.Play(Sfx.Wrong, 0.6f);
                    }
                    correctDeltaUntil = Time.unscaledTime + 1.6f;
                    UpdateTutorialFeedback(correctDelta);
                    if (tutorialActive && tutorialStage == 1)
                    {
                        tutorialStage = 2;
                        tutorialResultUntil = Time.unscaledTime + 2.4f;
                    }
                }

                draggedIndex = -1;
                guiEvent.Use();
                CheckCompletion();
            }
        }

        private int FindBottleAt(Vector2 position)
        {
            for (int index = 0; index < upperBottleRects.Count; index++)
            {
                if (upperBottleRects[index].Contains(position))
                {
                    return index;
                }
            }

            return -1;
        }

        private void CheckCompletion()
        {
            completed = OrdersMatch();
            if (!completed)
            {
                failed = !onlinePuzzleMode && moveCount >= moveLimit;
                if (failed)
                {
                    BackgroundMusicController.Play(Sfx.Fail);
                }

                return;
            }

            completedAt = Time.unscaledTime;
            draggedIndex = -1;
            BackgroundMusicController.Play(Sfx.Win);
            if (onlinePuzzleMode)
            {
                onlineSession?.SubmitCompletion(moveCount);
                return;
            }

            // Let the hidden shelf finish revealing before the popup covers it.
            completionPopupReadyAt = completedAt + RevealStep * targetOrder.Count + 0.45f;
            if (tutorialActive)
            {
                completionPopupReadyAt = Mathf.Max(
                    completionPopupReadyAt,
                    Mathf.Max(Time.unscaledTime + 1.7f, tutorialResultUntil));
            }

            earnedStars = CalculateStars(moveCount);
            if (dailyPuzzleMode)
            {
                earnedCoins = dailyRewardAlreadyClaimed
                    ? 0
                    : earnedStars switch
                    {
                        3 => 150,
                        2 => 100,
                        _ => 70
                    };
                if (earnedCoins > 0)
                {
                    CoinWallet.Add(earnedCoins);
                    PlayerPrefs.SetInt(DailyRewardKeyPrefix + dailyPuzzleDateKey, 1);
                    dailyRewardAlreadyClaimed = true;
                }

                if (bestMoveCount <= 0 || moveCount < bestMoveCount)
                {
                    bestMoveCount = moveCount;
                    PlayerPrefs.SetInt(GetDailyBestMovesKey(dailyPuzzleDateKey), bestMoveCount);
                }

                PlayerPrefs.Save();
                return;
            }

            earnedCoins = earnedStars switch
            {
                3 => 15,
                2 => 10,
                _ => 5
            };
            CoinWallet.Add(earnedCoins);
            int savedStars = PlayerPrefs.GetInt(GetStarsKey(currentLevel), 0);
            if (earnedStars > savedStars)
            {
                PlayerPrefs.SetInt(GetStarsKey(currentLevel), earnedStars);
            }

            if (bestMoveCount <= 0 || moveCount < bestMoveCount)
            {
                bestMoveCount = moveCount;
                PlayerPrefs.SetInt(GetBestMovesKey(currentLevel), bestMoveCount);
            }

            int unlockedLevel = PlayerPrefs.GetInt(SavedLevelKey, 1);
            if (currentLevel < FinalLevel)
            {
                PlayerPrefs.SetInt(SavedLevelKey, Mathf.Max(unlockedLevel, currentLevel + 1));
            }
            else
            {
                PlayerPrefs.SetInt(SavedLevelKey, FinalLevel);
                allLevelsCompleted = true;
            }

            PlayerPrefs.Save();
        }

        private bool OrdersMatch()
        {
            if (currentOrder.Count != targetOrder.Count)
            {
                return false;
            }

            for (int index = 0; index < currentOrder.Count; index++)
            {
                if (currentOrder[index] != targetOrder[index])
                {
                    return false;
                }
            }

            return true;
        }

        private int GetCorrectCount()
        {
            int correctCount = 0;
            int comparedCount = Mathf.Min(currentOrder.Count, targetOrder.Count);
            for (int index = 0; index < comparedCount; index++)
            {
                if (currentOrder[index] == targetOrder[index])
                {
                    correctCount++;
                }
            }

            return correctCount;
        }

        private static int CalculateMinimumMoves(List<int> start, List<int> target)
        {
            int count = Mathf.Min(start.Count, target.Count);
            var targetPositions = new Dictionary<int, int>(count);
            for (int index = 0; index < count; index++)
            {
                targetPositions[target[index]] = index;
            }

            var visited = new bool[count];
            int minimum = 0;
            for (int startIndex = 0; startIndex < count; startIndex++)
            {
                if (visited[startIndex])
                {
                    continue;
                }

                int cycleLength = 0;
                int currentIndex = startIndex;
                while (!visited[currentIndex])
                {
                    visited[currentIndex] = true;
                    currentIndex = targetPositions[start[currentIndex]];
                    cycleLength++;
                }

                if (cycleLength > 1)
                {
                    minimum += cycleLength - 1;
                }
            }

            return minimum;
        }

        /// <summary>
        /// Splits the moves between the best solution and the move limit into thirds:
        /// near the best solution earns 3 stars, the middle 2, the last third 1.
        /// </summary>
        private int GetStarLimit(int stars)
        {
            if (stars <= 1)
            {
                return moveLimit;
            }

            int spare = Mathf.Max(0, moveLimit - minimumMoves);
            int limit = stars >= 3
                ? minimumMoves + Mathf.RoundToInt(spare / 3f)
                : minimumMoves + Mathf.RoundToInt(spare * 2f / 3f);
            return Mathf.Clamp(limit, minimumMoves, moveLimit);
        }

        private int CalculateStars(int moves)
        {
            if (moves <= GetStarLimit(3))
            {
                return 3;
            }

            return moves <= GetStarLimit(2) ? 2 : 1;
        }

        private static string GetStarsKey(int level)
        {
            return $"BottleOrder.Level.{level}.Stars";
        }

        private static string GetBestMovesKey(int level)
        {
            return $"BottleOrder.Level.{level}.BestMoves";
        }

        private static string GetDailyBestMovesKey(string dateKey)
        {
            return $"BottleBattle.Daily.{dateKey}.BestMoves";
        }

        private void SetupTutorialMove()
        {
            if (!tutorialActive || currentOrder.Count < 2)
            {
                tutorialStage = 3;
                return;
            }

            currentOrder.Clear();
            if (currentLevel == 1)
            {
                currentOrder.Add(targetOrder[1]);
                currentOrder.Add(targetOrder[0]);
                tutorialSourceIndex = 0;
                tutorialTargetIndex = 1;
            }
            else if (currentLevel == 2)
            {
                currentOrder.Add(targetOrder[1]);
                currentOrder.Add(targetOrder[2]);
                currentOrder.Add(targetOrder[0]);
                tutorialSourceIndex = 0;
                tutorialTargetIndex = 2;
            }
            else
            {
                currentOrder.Add(targetOrder[1]);
                currentOrder.Add(targetOrder[2]);
                currentOrder.Add(targetOrder[3]);
                currentOrder.Add(targetOrder[0]);
                tutorialSourceIndex = 0;
                tutorialTargetIndex = 2;
            }

            tutorialMessage = currentLevel switch
            {
                1 => Loc.T("DRAG THE HIGHLIGHTED BOTTLE.", "VURGULANAN ŞİŞEYİ SÜRÜKLE."),
                2 => Loc.T("MAKE THIS SWAP AND WATCH THE CORRECT COUNT INCREASE BY ONE.", "BU DEĞİŞİMİ YAP VE DOĞRU SAYISININ BİR ARTTIĞINI GÖR."),
                _ => Loc.T("MAKE THIS SWAP. THE CORRECT COUNT WILL NOT CHANGE.", "BU DEĞİŞİMİ YAP. DOĞRU SAYISI DEĞİŞMEYECEK.")
            };
        }

        private void AdvanceTutorial()
        {
            if (!tutorialActive || tutorialStage != 2 || completed || Time.unscaledTime < tutorialResultUntil)
            {
                return;
            }

            tutorialStage = 3;
            tutorialMessage = currentLevel switch
            {
                2 => Loc.T("NOW USE THE CORRECT COUNT AS A CLUE AND FINISH THE ORDER.", "ŞİMDİ DOĞRU SAYISINI İPUCU OLARAK KULLAN VE SIRAYI TAMAMLA."),
                3 => Loc.T("USE +2, +1 AND NO CHANGE AS CLUES TO FIND THE FULL ORDER.", "TÜM SIRAYI BULMAK İÇİN +2, +1 VE DEĞİŞMEDİ İPUÇLARINI KULLAN."),
                _ => tutorialMessage
            };
        }

        private void UpdateTutorialFeedback(int correctDelta)
        {
            if (!tutorialActive)
            {
                return;
            }

            tutorialMessage = correctDelta switch
            {
                2 => Loc.T("+2 CORRECT: BOTH SWAPPED BOTTLES ARE NOW IN THE RIGHT PLACE.", "+2 DOĞRU: YER DEĞİŞTİREN İKİ ŞİŞE DE ARTIK DOĞRU YERDE."),
                1 => Loc.T("+1 CORRECT: ONE OF THE TWO SWAPPED BOTTLES IS NOW RIGHT.", "+1 DOĞRU: YER DEĞİŞTİREN ŞİŞELERDEN BİRİ ARTIK DOĞRU YERDE."),
                0 => Loc.T("NO CHANGE: BOTH SWAPPED BOTTLES ARE STILL IN THE WRONG PLACE.", "DEĞİŞMEDİ: YER DEĞİŞTİREN İKİ ŞİŞE DE HÂLÂ YANLIŞ YERDE."),
                _ => Loc.T("CORRECT WENT DOWN: TRY A DIFFERENT PAIR OF BOTTLES.", "DOĞRU SAYISI AZALDI: BAŞKA BİR ŞİŞE ÇİFTİ DENE.")
            };
        }

        private void DrawTutorial()
        {
            bool forcedStep = tutorialStage <= 2;
            if (forcedStep)
            {
                UiKit.DrawOverlay(DesignWidth, DesignHeight);
            }

            if (!completed && tutorialStage == 0 && tutorialSourceIndex < upperBottleRects.Count)
            {
                DrawTutorialBottle(tutorialSourceIndex, Loc.T("DRAG", "SÜRÜKLE"));
            }
            else if (!completed && tutorialStage == 1 && tutorialTargetIndex < upperBottleRects.Count)
            {
                DrawTutorialBottle(tutorialTargetIndex, Loc.T("DROP HERE", "BURAYA BIRAK"));
                if (draggedIndex >= 0 && draggedIndex < upperBottleRects.Count)
                {
                    Rect draggedRect = GetDraggedRect(upperBottleRects[draggedIndex], UpperTop, UpperBase);
                    DrawLiftedBottle(currentOrder[draggedIndex], draggedRect);
                }
            }
            else if (tutorialStage == 2)
            {
                DrawStatusCard();
                UiKit.Outline(new Rect(30f, 200f, 1020f, 338f), UiKit.Gold, 70f, 10f);
            }

            Rect panel = new(60f, 1600f, 960f, 250f);
            UiKit.RaisedPanel(panel, UiKit.Cream, UiKit.CardShadow, 60f, 14f);
            Rect badge = new(panel.center.x - 210f, panel.y - 40f, 420f, 80f);
            UiKit.Panel(badge, UiKit.Coral, 40f);
            GUI.Label(badge, Loc.T($"TUTORIAL  {currentLevel} / 3", $"EĞİTİM  {currentLevel} / 3"), UiKit.Text(40, White, true));
            GUI.Label(
                new Rect(panel.x + 50f, panel.y + 50f, panel.width - 100f, panel.height - 70f),
                tutorialMessage,
                UiKit.Text(34, UiKit.Navy, false, TextAnchor.MiddleCenter, true));
        }

        private void DrawTutorialBottle(int index, string hint)
        {
            Rect bottle = upperBottleRects[index];
            DrawBottle(
                bottle,
                BottleColors[currentOrder[index] % BottleColors.Length],
                currentOrder[index],
                true);
            UiKit.Outline(
                new Rect(bottle.x - 16f, bottle.y - 16f, bottle.width + 32f, bottle.height + 24f),
                UiKit.Gold,
                40f,
                8f);
            GUI.Label(
                new Rect(bottle.center.x - 160f, bottle.y - 84f, 320f, 60f),
                $"{hint} ↓",
                UiKit.Text(38, UiKit.Gold));
        }

        private void DrawBottomAction()
        {
            if (completed || failed || hintPopupOpen || tutorialActive)
            {
                return;
            }

            if (dailyPuzzleMode || onlinePuzzleMode)
            {
                GUI.Label(
                    new Rect(80f, 1650f, 920f, 120f),
                    onlinePuzzleMode
                        ? Loc.T("FINISH THE ORDER BEFORE YOUR OPPONENT", "SIRAYI RAKİBİNDEN ÖNCE TAMAMLA")
                        : Loc.T("DRAG A BOTTLE ONTO ANOTHER TO SWAP THEM", "YER DEĞİŞTİRMEK İÇİN ŞİŞEYİ DİĞERİNİN ÜSTÜNE SÜRÜKLE"),
                    UiKit.Text(32, UiKit.Muted, false, TextAnchor.MiddleCenter, true));
                return;
            }

            Rect hintButton = new(44f, 1636f, 800f, 156f);
            if (UiKit.Button(hintButton, string.Empty, UiKit.Gold, UiKit.GoldDark, null, 54f, 14f))
            {
                hintPopupOpen = true;
                draggedIndex = -1;
            }
            GUIStyle hintStyle = UiKit.Text(60, UiKit.Navy, true, TextAnchor.MiddleLeft);
            const string hintLabel = "HINTS";
            float labelWidth = hintStyle.CalcSize(new GUIContent(hintLabel)).x;
            float rowX = hintButton.center.x - (72f + 20f + labelWidth) * 0.5f;
            DrawCoinIcon(new Rect(rowX, hintButton.y + 42f, 72f, 72f));
            GUI.Label(new Rect(rowX + 92f, hintButton.y, labelWidth + 10f, hintButton.height), hintLabel, hintStyle);

            if (UiKit.Button(
                    new Rect(880f, 1636f, 156f, 156f),
                    "↻",
                    White,
                    UiKit.CreamLine,
                    UiKit.Text(80, UiKit.Navy),
                    54f,
                    14f))
            {
                LoadLevel(currentLevel);
            }
        }

        private void HandleDebugRevealTap(Rect firstTargetBottle)
        {
            Event guiEvent = Event.current;
            if (fullRevealHintPurchased ||
                guiEvent.type != EventType.MouseUp ||
                guiEvent.button != 0 ||
                !firstTargetBottle.Contains(guiEvent.mousePosition))
            {
                return;
            }

            debugRevealTapCount = Mathf.Min(10, debugRevealTapCount + 1);
            if (debugRevealTapCount >= 10)
            {
                fullRevealHintPurchased = true;
            }
            guiEvent.Use();
        }

        private void DrawCoinIcon(Rect rect)
        {
            GUI.color = White;
            if (coinIconTexture != null)
            {
                GUI.DrawTexture(rect, coinIconTexture, ScaleMode.ScaleToFit, true);
                return;
            }

            GUI.color = Gold;
            DrawCircle(rect);
            GUI.color = White;
        }

        private void DrawHintPopup()
        {
            UiKit.DrawOverlay(DesignWidth, DesignHeight);
            Rect card = new(60f, 330f, 960f, 1250f);
            UiKit.BannerCard(card, Loc.T("HINTS", "İPUÇLARI"), UiKit.Navy, Darken(UiKit.Navy, 0.08f));

            if (UiKit.Button(
                    new Rect(card.xMax - 132f, card.y + 28f, 100f, 100f),
                    "×",
                    UiKit.Coral,
                    UiKit.CoralDark,
                    UiKit.Text(64, White, true),
                    50f,
                    8f))
            {
                hintPopupOpen = false;
                return;
            }

            Rect wallet = new(card.center.x - 170f, card.y + 110f, 340f, 84f);
            UiKit.Panel(wallet, UiKit.Navy, 42f);
            DrawCoinIcon(new Rect(wallet.x + 14f, wallet.y + 12f, 60f, 60f));
            GUI.Label(
                new Rect(wallet.x + 80f, wallet.y, wallet.width - 96f, wallet.height),
                CoinWallet.Balance.ToString("N0", CultureInfo.InvariantCulture),
                UiKit.Text(36, White));

            bool weakerHintsUnavailable = fullRevealHintPurchased;
            DrawHintOption(
                new Rect(card.x + 50f, card.y + 240f, card.width - 100f, 250f),
                Loc.T("REVEAL 1 BOTTLE", "1 ŞİŞE GÖSTER"),
                Loc.T("Shows where one misplaced bottle belongs.", "Yanlış yerdeki bir şişenin yerini gösterir."),
                30,
                singleBottleHintPurchased || weakerHintsUnavailable,
                TryPurchaseSingleBottleHint);
            DrawHintOption(
                new Rect(card.x + 50f, card.y + 520f, card.width - 100f, 250f),
                Loc.T("REVEAL HALF THE SHAPES", "ŞEKİLLERİN YARISINI GÖSTER"),
                Loc.T("Shows the outline of half the hidden bottles.", "Gizli şişelerin yarısının şeklini gösterir."),
                60,
                shapeHintPurchased || weakerHintsUnavailable,
                TryPurchaseShapeHint);
            DrawHintOption(
                new Rect(card.x + 50f, card.y + 800f, card.width - 100f, 250f),
                Loc.T("REVEAL FULL ORDER", "TÜM SIRAYI GÖSTER"),
                Loc.T("Shows every hidden bottle in full colour.", "Tüm gizli şişeleri renkleriyle gösterir."),
                100,
                fullRevealHintPurchased,
                TryPurchaseFullRevealHint);

            string footer = Time.unscaledTime < hintMessageUntil && !string.IsNullOrEmpty(hintMessage)
                ? hintMessage
                : Loc.T("Choose a hint to help with this level.", "Bu seviye için bir ipucu seç.");
            GUI.Label(
                new Rect(card.x + 60f, card.y + 1090f, card.width - 120f, 110f),
                footer,
                UiKit.Text(30, UiKit.Muted, false, TextAnchor.MiddleCenter, true));
        }

        private void DrawHintOption(
            Rect rect,
            string title,
            string description,
            int price,
            bool purchased,
            Action purchaseAction)
        {
            UiKit.RaisedPanel(rect, White, UiKit.CreamLine, 50f, 8f);
            GUI.Label(
                new Rect(rect.x + 40f, rect.y + 34f, rect.width - 320f, 64f),
                title,
                UiKit.Text(44, UiKit.Navy, true, TextAnchor.MiddleLeft));
            GUI.Label(
                new Rect(rect.x + 40f, rect.y + 104f, rect.width - 320f, 110f),
                description,
                UiKit.Text(28, UiKit.Muted, false, TextAnchor.UpperLeft, true));

            Rect priceButton = new(rect.xMax - 250f, rect.y + 50f, 210f, 136f);
            bool previousEnabled = GUI.enabled;
            GUI.enabled = !purchased;
            bool clicked = UiKit.Button(
                priceButton,
                string.Empty,
                purchased ? UiKit.Track : UiKit.Navy,
                purchased ? UiKit.CreamLine : Darken(UiKit.Navy, 0.08f),
                null,
                44f,
                10f);
            GUI.enabled = previousEnabled;
            if (clicked && !purchased)
            {
                purchaseAction();
            }

            if (purchased)
            {
                GUI.Label(priceButton, Loc.T("USED", "KULLANILDI"), UiKit.Text(40, UiKit.Muted, true));
            }
            else
            {
                DrawCoinIcon(new Rect(priceButton.x + 26f, priceButton.center.y - 30f, 60f, 60f));
                GUI.Label(
                    new Rect(priceButton.x + 92f, priceButton.y, priceButton.width - 104f, priceButton.height),
                    price.ToString(CultureInfo.InvariantCulture),
                    UiKit.Text(48, White, true));
            }
        }

        private void TryPurchaseSingleBottleHint()
        {
            var availableSlots = new List<int>();
            for (int currentIndex = 0; currentIndex < currentOrder.Count; currentIndex++)
            {
                if (currentOrder[currentIndex] == targetOrder[currentIndex])
                {
                    continue;
                }

                int correctSlot = targetOrder.IndexOf(currentOrder[currentIndex]);
                if (correctSlot >= 0 && !colorHintSlots.Contains(correctSlot))
                {
                    availableSlots.Add(correctSlot);
                }
            }

            if (availableSlots.Count == 0)
            {
                ShowHintMessage(Loc.T("There are no hidden misplaced bottles left to reveal.", "Gösterilecek yanlış yerde gizli şişe kalmadı."));
                return;
            }

            if (!CoinWallet.TrySpend(30))
            {
                BackgroundMusicController.Play(Sfx.Wrong, 0.6f);
                ShowHintMessage(Loc.T("Not enough coins.", "Yeterli jeton yok."));
                return;
            }

            int selected = availableSlots[(currentLevel + moveCount) % availableSlots.Count];
            colorHintSlots.Add(selected);
            singleBottleHintPurchased = true;
            BackgroundMusicController.Play(Sfx.Reveal);
            ShowHintMessage(Loc.T("One bottle position has been revealed!", "Bir şişenin yeri gösterildi!"));
            hintPopupOpen = false;
        }

        private void TryPurchaseShapeHint()
        {
            if (!CoinWallet.TrySpend(60))
            {
                BackgroundMusicController.Play(Sfx.Wrong, 0.6f);
                ShowHintMessage(Loc.T("Not enough coins.", "Yeterli jeton yok."));
                return;
            }

            var slots = new List<int>();
            for (int index = 0; index < targetOrder.Count; index++)
            {
                slots.Add(index);
            }
            Shuffle(slots, new System.Random(currentLevel * 3571 + 61));
            int revealCount = Mathf.CeilToInt(targetOrder.Count * 0.5f);
            for (int index = 0; index < revealCount; index++)
            {
                shapeHintSlots.Add(slots[index]);
            }
            shapeHintPurchased = true;
            BackgroundMusicController.Play(Sfx.Reveal);
            ShowHintMessage(Loc.T("Half of the target bottle shapes are now visible!", "Hedef şişe şekillerinin yarısı artık görünüyor!"));
            hintPopupOpen = false;
        }

        private void TryPurchaseFullRevealHint()
        {
            if (!CoinWallet.TrySpend(100))
            {
                BackgroundMusicController.Play(Sfx.Wrong, 0.6f);
                ShowHintMessage(Loc.T("Not enough coins.", "Yeterli jeton yok."));
                return;
            }

            fullRevealHintPurchased = true;
            BackgroundMusicController.Play(Sfx.Reveal);
            ShowHintMessage(Loc.T("The full target order has been revealed!", "Hedef sıranın tamamı gösterildi!"));
            hintPopupOpen = false;
        }

        private void ShowHintMessage(string message)
        {
            hintMessage = message;
            hintMessageUntil = Time.unscaledTime + 2.5f;
        }

        private void DrawOnlineFinishPending()
        {
            UiKit.DrawOverlay(DesignWidth, DesignHeight);
            Rect card = new(120f, 760f, 840f, 380f);
            UiKit.RaisedPanel(card, UiKit.Cream, UiKit.CardShadow, 70f, 18f);
            GUI.Label(new Rect(card.x, card.y + 60f, card.width, 90f), Loc.T("ORDER COMPLETE!", "SIRA TAMAM!"), UiKit.Text(64, UiKit.Navy, true));
            GUI.Label(new Rect(card.x, card.y + 170f, card.width, 50f), Loc.T("CHECKING WHO FINISHED FIRST...", "İLK KİMİN BİTİRDİĞİNE BAKILIYOR..."), UiKit.Text(30, UiKit.Muted));
            GUI.Label(new Rect(card.x, card.y + 240f, card.width, 60f), Loc.T($"YOU USED {UiKit.Moves(moveCount)}", $"{UiKit.Moves(moveCount)} KULLANDIN"), UiKit.Text(34, UiKit.Navy));
        }

        private void DrawOnlineResultPopup()
        {
            UiKit.DrawOverlay(DesignWidth, DesignHeight);
            Rect card = new(60f, 600f, 960f, 720f);
            UiKit.BannerCard(
                card,
                onlinePlayerWon ? Loc.T("YOU WIN!", "KAZANDIN!") : Loc.T("OPPONENT WINS", "RAKİP KAZANDI"),
                onlinePlayerWon ? UiKit.Lime : UiKit.Coral,
                onlinePlayerWon ? UiKit.LimeDark : UiKit.CoralDark);
            GUI.Label(
                new Rect(card.x, card.y + 120f, card.width, 80f),
                onlinePlayerWon ? Loc.T("YOU FINISHED FIRST", "İLK SEN BİTİRDİN") : Loc.T("BETTER LUCK NEXT MATCH", "SONRAKİ MAÇTA BOL ŞANS"),
                UiKit.Text(56, UiKit.Navy, true));
            UiKit.StatChip(
                new Rect(card.x + 260f, card.y + 240f, 440f, 170f),
                Loc.T("YOUR MOVES", "HAMLELERİN"),
                moveCount.ToString(CultureInfo.InvariantCulture),
                White,
                UiKit.Muted);

            if (UiKit.Button(
                    new Rect(card.x + 60f, card.y + 490f, card.width - 120f, 156f),
                    "MENU",
                    UiKit.Gold,
                    UiKit.GoldDark,
                    UiKit.Text(60, UiKit.Navy, true),
                    54f,
                    14f))
            {
                onlineSession?.ExitToMenu();
                enabled = false;
            }
        }

        private void DrawFailurePopup()
        {
            UiKit.DrawOverlay(DesignWidth, DesignHeight);
            Rect card = new(60f, 560f, 960f, 760f);
            UiKit.BannerCard(card, Loc.T("OUT OF MOVES", "HAMLE KALMADI"), UiKit.Coral, UiKit.CoralDark);
            GUI.Label(
                new Rect(card.x, card.y + 110f, card.width, 80f),
                dailyPuzzleMode ? Loc.T("DAILY PUZZLE", "GÜNLÜK BULMACA") : Loc.T($"LEVEL {currentLevel}", $"SEVİYE {currentLevel}"),
                UiKit.Text(60, UiKit.Navy, true));
            GUI.Label(
                new Rect(card.x + 60f, card.y + 190f, card.width - 120f, 50f),
                Loc.T("THE BOTTLES ARE STILL OUT OF ORDER", "ŞİŞELER HÂLÂ YANLIŞ SIRADA"),
                UiKit.Text(30, UiKit.Muted));

            float chipWidth = (card.width - 120f - 48f) / 3f;
            float chipY = card.y + 280f;
            UiKit.StatChip(new Rect(card.x + 60f, chipY, chipWidth, 170f), Loc.T("USED", "KULLANILAN"), moveCount.ToString(CultureInfo.InvariantCulture), White, UiKit.Muted);
            UiKit.StatChip(new Rect(card.x + 84f + chipWidth, chipY, chipWidth, 170f), Loc.T("LIMIT", "SINIR"), moveLimit.ToString(CultureInfo.InvariantCulture), White, UiKit.Muted);
            UiKit.StatChip(new Rect(card.x + 108f + chipWidth * 2f, chipY, chipWidth, 170f), Loc.T("BEST POSSIBLE", "EN İYİ"), minimumMoves.ToString(CultureInfo.InvariantCulture), White, UiKit.Muted);

            Rect button = new(card.x + 60f, card.y + 520f, card.width - 120f, 156f);
            if (dailyPuzzleMode)
            {
                if (UiKit.Button(button, Loc.T("MENU", "MENÜ"), UiKit.Gold, UiKit.GoldDark, UiKit.Text(60, UiKit.Navy, true), 54f, 14f))
                {
                    ReturnToMenu();
                }
            }
            else if (UiKit.Button(button, Loc.T("TRY AGAIN", "TEKRAR DENE"), UiKit.Coral, UiKit.CoralDark, UiKit.Text(60, White, true), 54f, 14f))
            {
                LoadLevel(currentLevel);
            }
        }

        private void DrawDepthCompletionPopup()
        {
            UiKit.DrawOverlay(DesignWidth, DesignHeight);
            Rect card = new(60f, 330f, 960f, 1330f);
            UiKit.BannerCard(
                card,
                dailyPuzzleMode ? Loc.T("DAILY COMPLETE!", "GÜNLÜK TAMAM!") : Loc.T("LEVEL COMPLETE!", "SEVİYE TAMAM!"),
                UiKit.Lime,
                UiKit.LimeDark);

            DrawDepthStar(new Rect(card.x + 145f, card.y + 140f, 210f, 210f), earnedStars >= 1);
            DrawDepthStar(new Rect(card.x + 342f, card.y + 90f, 276f, 276f), earnedStars >= 2);
            DrawDepthStar(new Rect(card.x + 605f, card.y + 140f, 210f, 210f), earnedStars >= 3);

            GUI.Label(
                new Rect(card.x, card.y + 390f, card.width, 80f),
                Loc.T($"SOLVED IN {UiKit.Moves(moveCount)}", $"{moveCount} HAMLEDE ÇÖZDÜN"),
                UiKit.Text(64, UiKit.Navy, true));
            int extraMoves = moveCount - minimumMoves;
            GUI.Label(
                new Rect(card.x, card.y + 470f, card.width, 50f),
                extraMoves <= 0
                    ? Loc.T("PERFECT! THE BEST POSSIBLE SOLUTION", "MÜKEMMEL! EN İYİ ÇÖZÜM")
                    : Loc.T($"{UiKit.Moves(extraMoves)} MORE THAN THE BEST POSSIBLE", $"EN İYİ ÇÖZÜMDEN {UiKit.Moves(extraMoves)} FAZLA"),
                UiKit.Text(30, UiKit.Muted));

            Rect orderCard = new(card.x + 60f, card.y + 550f, card.width - 120f, 330f);
            UiKit.Panel(orderCard, White, 56f);
            GUI.Label(
                new Rect(orderCard.x, orderCard.y + 22f, orderCard.width, 44f),
                Loc.T("THE HIDDEN ORDER", "GİZLİ SIRA"),
                UiKit.Text(28, UiKit.Brown));
            DrawMiniShelf(new Rect(orderCard.x + 40f, orderCard.y + 76f, orderCard.width - 80f, 220f), targetOrder);

            float chipWidth = (card.width - 120f - 48f) / 3f;
            float chipY = card.y + 920f;
            UiKit.StatChip(new Rect(card.x + 60f, chipY, chipWidth, 170f), Loc.T("MOVES", "HAMLE"), moveCount.ToString(CultureInfo.InvariantCulture), White, UiKit.Muted);
            UiKit.StatChip(new Rect(card.x + 84f + chipWidth, chipY, chipWidth, 170f), Loc.T("YOUR BEST", "REKORUN"), bestMoveCount.ToString(CultureInfo.InvariantCulture), White, UiKit.Muted);

            Rect reward = new(card.x + 108f + chipWidth * 2f, chipY, chipWidth, 170f);
            UiKit.Panel(reward, UiKit.GoldSoft, 44f);
            GUI.Label(new Rect(reward.x, reward.y + 18f, reward.width, 40f), Loc.T("REWARD", "ÖDÜL"), UiKit.Text(28, UiKit.Brown));
            string rewardText = $"+{earnedCoins}";
            GUIStyle rewardStyle = UiKit.Text(64, UiKit.Navy, true, TextAnchor.MiddleLeft);
            float rewardWidth = rewardStyle.CalcSize(new GUIContent(rewardText)).x;
            float rowX = reward.center.x - (56f + 10f + rewardWidth) * 0.5f;
            DrawCoinIcon(new Rect(rowX, reward.y + 82f, 56f, 56f));
            GUI.Label(new Rect(rowX + 66f, reward.y + 58f, rewardWidth + 8f, 100f), rewardText, rewardStyle);

            float buttonY = card.y + 1130f;
            GUIStyle primaryText = UiKit.Text(60, UiKit.Navy, true);
            if (dailyPuzzleMode)
            {
                if (UiKit.Button(new Rect(card.x + 60f, buttonY, card.width - 120f, 156f), Loc.T("MENU", "MENÜ"), UiKit.Gold, UiKit.GoldDark, primaryText, 54f, 14f))
                {
                    ReturnToMenu();
                }
                return;
            }

            if (UiKit.Button(new Rect(card.x + 60f, buttonY, 190f, 156f), "↻", White, UiKit.CreamLine, UiKit.Text(80, UiKit.Navy), 54f, 14f))
            {
                LoadLevel(currentLevel);
                return;
            }

            if (UiKit.Button(
                    new Rect(card.x + 274f, buttonY, card.width - 334f, 156f),
                    allLevelsCompleted ? Loc.T("MENU", "MENÜ") : Loc.T("NEXT LEVEL", "SONRAKİ SEVİYE"),
                    UiKit.Gold,
                    UiKit.GoldDark,
                    primaryText,
                    54f,
                    14f))
            {
                if (allLevelsCompleted)
                {
                    ReturnToMenu();
                }
                else
                {
                    LoadLevel(currentLevel + 1);
                }
            }
        }

        /// <summary>Small revealed copy of a shelf, used on the completion card.</summary>
        private void DrawMiniShelf(Rect area, List<int> order)
        {
            if (order.Count == 0)
            {
                return;
            }

            const float gap = 8f;
            UiKit.Panel(new Rect(area.x - 12f, area.yMax - 36f, area.width + 24f, 36f), UiKit.Oak, 18f);
            float width = (area.width - gap * (order.Count - 1)) / order.Count;
            float height = area.height - 30f;
            for (int index = 0; index < order.Count; index++)
            {
                Rect bottle = new(area.x + index * (width + gap), area.yMax - 26f - height, width, height);
                DrawBottle(bottle, BottleColors[order[index] % BottleColors.Length], order[index], true);
            }
        }

        private void DrawDepthStar(Rect rect, bool earned)
        {
            if (completionStarTexture == null)
            {
                GUI.Label(rect, "★", UiKit.Text(Mathf.RoundToInt(rect.height * 0.8f), earned ? UiKit.Gold : UiKit.Track));
                return;
            }

            GUI.color = earned ? White : new Color(0.55f, 0.55f, 0.55f, 0.28f);
            GUI.DrawTexture(rect, completionStarTexture, ScaleMode.ScaleToFit, true);
            GUI.color = White;
        }

        private void ReturnToMenu()
        {
            LevelSelectController levelSelect = GetComponent<LevelSelectController>();
            if (levelSelect == null)
            {
                levelSelect = gameObject.AddComponent<LevelSelectController>();
            }

            levelSelect.Begin();
            enabled = false;
        }

        private void DrawRoundedPanel(Rect rect, Color fill, Color border, int radius = 28)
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

            const int borderWidth = 4;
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

            headerStyle = CreateTextStyle(58, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            titleStyle = CreateTextStyle(62, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            subtitleStyle = CreateTextStyle(29, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            correctCountStyle = CreateTextStyle(42, Coral, FontStyle.Bold, TextAnchor.MiddleCenter);
            buttonStyle = CreateTextStyle(46, White, FontStyle.Bold, TextAnchor.MiddleCenter);
            bottleBrandStyle = CreateTextStyle(14, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            bottleNumberStyle = CreateTextStyle(38, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            bottleFooterStyle = CreateTextStyle(12, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            bottleMarkStyle = CreateTextStyle(1, Color.clear, FontStyle.Normal, TextAnchor.MiddleCenter);
            completionStyle = CreateTextStyle(34, Lime, FontStyle.Bold, TextAnchor.MiddleCenter);
            popupTitleStyle = CreateTextStyle(54, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            popupStatStyle = CreateTextStyle(34, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            popupSmallStyle = CreateTextStyle(27, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            earnedStarStyle = CreateTextStyle(112, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            emptyStarStyle = CreateTextStyle(112, Grey, FontStyle.Bold, TextAnchor.MiddleCenter);
            depthPopupTitleStyle = CreateTextStyle(66, White, FontStyle.Bold, TextAnchor.MiddleCenter);
            depthPopupTitleShadowStyle = CreateTextStyle(66, DeepBlue, FontStyle.Bold, TextAnchor.MiddleCenter);
            depthPopupStatStyle = CreateTextStyle(35, White, FontStyle.Bold, TextAnchor.MiddleCenter);
            depthPopupSmallStyle = CreateTextStyle(27, White, FontStyle.Bold, TextAnchor.MiddleCenter);
            depthPopupLevelStyle = CreateTextStyle(32, DeepBlue, FontStyle.Bold, TextAnchor.MiddleCenter);
            tutorialTitleStyle = CreateTextStyle(29, White, FontStyle.Bold, TextAnchor.MiddleCenter);
            tutorialMessageStyle = CreateTextStyle(31, Navy, FontStyle.Bold, TextAnchor.MiddleCenter);
            tutorialMessageStyle.wordWrap = true;
            tutorialArrowStyle = CreateTextStyle(31, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            tutorialHintStyle = CreateTextStyle(22, Gold, FontStyle.Bold, TextAnchor.MiddleLeft);
            hintPopupTitleStyle = CreateTextStyle(58, White, FontStyle.Bold, TextAnchor.MiddleCenter);
            hintOptionTitleStyle = CreateTextStyle(29, Navy, FontStyle.Bold, TextAnchor.MiddleLeft);
            hintOptionDescriptionStyle = CreateTextStyle(23, GreyDark, FontStyle.Bold, TextAnchor.MiddleLeft);
            hintOptionDescriptionStyle.wordWrap = true;
            hintCoinStyle = CreateTextStyle(27, White, FontStyle.Bold, TextAnchor.MiddleCenter);
            hintPriceStyle = CreateTextStyle(29, White, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private GUIStyle CreateTextStyle(int size, Color color, FontStyle fontStyle, TextAnchor alignment)
        {
            return new GUIStyle
            {
                // Real bold font files instead of Unity's synthetic bold.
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

        private static bool InsideRoundedRect(int x, int y, int width, int height, int radius)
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
