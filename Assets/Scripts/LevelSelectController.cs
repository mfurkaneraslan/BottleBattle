using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BottleBattle
{
    /// <summary>
    /// Level map: a winding path of level nodes grouped into chapters, scrolling upward
    /// from level 1 at the bottom.
    /// </summary>
    public sealed class LevelSelectController : MonoBehaviour
    {
        private const float DesignWidth = 1080f;
        private const float DesignHeight = 1920f;
        private const int FinalLevel = 100;
        private const string SavedLevelKey = "BottleOrder.CurrentLevel";

        private const float ViewportTop = 200f;
        private const float ViewportHeight = DesignHeight - ViewportTop;
        private const float NodeSize = 150f;
        private const float CurrentNodeSize = 190f;
        private const float LevelPitch = 210f;
        private const float ChapterCardHeight = 230f;
        private const float PathAmplitude = 290f;

        private readonly Vector2[] nodeCenters = new Vector2[FinalLevel + 1];
        private readonly List<(int chapter, float top)> chapterCards = new();
        private float contentHeight;

        private Texture2D starTexture;
        private Vector2 scrollPosition;
        private float touchDragDistance;
        private bool pointerScrolling;
        private float lastPointerY;
        private int pointerReleaseFrame = -1;

        public void Begin()
        {
            enabled = true;
            BuildLayout();
            int unlocked = Mathf.Clamp(PlayerPrefs.GetInt(SavedLevelKey, 1), 1, FinalLevel);
            scrollPosition.y = Mathf.Clamp(nodeCenters[unlocked].y - ViewportHeight * 0.55f, 0f, MaxScroll);
        }

        private float MaxScroll => Mathf.Max(0f, contentHeight - ViewportHeight);

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
        }

        private void OnEnable()
        {
            starTexture ??= Resources.Load<Texture2D>("UI/completion-star");
            if (contentHeight <= 0f)
            {
                BuildLayout();
            }
        }

        /// <summary>
        /// Places every level node (bottom to top) and a chapter card below the first level of each chapter.
        /// Positions are in scroll-content space, y growing downward.
        /// </summary>
        private void BuildLayout()
        {
            chapterCards.Clear();
            var fromBottom = new float[FinalLevel + 1];
            var cardBottoms = new List<(int chapter, float bottom)>();
            float distance = 120f;
            for (int level = 1; level <= FinalLevel; level++)
            {
                int chapter = UiKit.ChapterOf(level);
                if (UiKit.ChapterFirstLevel(chapter) == level)
                {
                    distance += 30f;
                    cardBottoms.Add((chapter, distance));
                    distance += ChapterCardHeight + 150f;
                }

                fromBottom[level] = distance;
                distance += LevelPitch;
            }

            contentHeight = distance + 140f;
            for (int level = 1; level <= FinalLevel; level++)
            {
                float x = DesignWidth * 0.5f + PathAmplitude * Mathf.Sin((level - 1) * 0.9f);
                nodeCenters[level] = new Vector2(x, contentHeight - fromBottom[level]);
            }

            foreach ((int chapter, float bottom) in cardBottoms)
            {
                chapterCards.Add((chapter, contentHeight - bottom - ChapterCardHeight));
            }
        }

        private void HandleScrollEvent(Event currentEvent)
        {
            if (currentEvent == null)
            {
                return;
            }

            if (pointerReleaseFrame >= 0 &&
                Time.frameCount > pointerReleaseFrame &&
                currentEvent.type == EventType.Repaint)
            {
                touchDragDistance = 0f;
                pointerReleaseFrame = -1;
            }

            Vector2 pointer = currentEvent.mousePosition;
            bool overMap = pointer.y >= ViewportTop && pointer.y <= DesignHeight;

            if (overMap && currentEvent.type == EventType.ScrollWheel)
            {
                scrollPosition.y = Mathf.Clamp(scrollPosition.y + currentEvent.delta.y * 120f, 0f, MaxScroll);
                currentEvent.Use();
                return;
            }

            if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && overMap)
            {
                pointerScrolling = true;
                lastPointerY = pointer.y;
                touchDragDistance = 0f;
            }
            else if (pointerScrolling && currentEvent.type == EventType.MouseDrag)
            {
                float delta = pointer.y - lastPointerY;
                scrollPosition.y = Mathf.Clamp(scrollPosition.y - delta, 0f, MaxScroll);
                touchDragDistance += Mathf.Abs(delta);
                lastPointerY = pointer.y;
                currentEvent.Use();
            }
            else if (pointerScrolling && currentEvent.type == EventType.MouseUp && currentEvent.button == 0)
            {
                pointerScrolling = false;
                pointerReleaseFrame = Time.frameCount;
            }
        }

        private void OnGUI()
        {
            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            Rect safeArea = Screen.safeArea;
            float scale = Mathf.Min(safeArea.width / DesignWidth, safeArea.height / DesignHeight);
            float contentWidth = DesignWidth * scale;
            float scaledHeight = DesignHeight * scale;
            float safeTop = Screen.height - safeArea.yMax;
            float offsetX = safeArea.x + (safeArea.width - contentWidth) * 0.5f;
            float offsetY = safeTop + (safeArea.height - scaledHeight) * 0.5f;
            GUI.matrix = Matrix4x4.TRS(new Vector3(offsetX, offsetY, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));

            HandleScrollEvent(Event.current);
            GUI.color = UiKit.Tint(UiKit.Cream);
            GUI.DrawTexture(new Rect(0f, 0f, DesignWidth, DesignHeight), Texture2D.whiteTexture);
            GUI.color = Color.white;
            DrawMap();
            DrawHeader();

            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }

        private void DrawHeader()
        {
            // Solid strip so the map scrolls underneath the header.
            GUI.color = UiKit.Tint(UiKit.Cream);
            GUI.DrawTexture(new Rect(0f, 0f, DesignWidth, ViewportTop), Texture2D.whiteTexture);
            GUI.color = Color.white;

            if (UiKit.Button(new Rect(44f, 48f, 124f, 124f), "<", Color.white, UiKit.CreamLine, UiKit.Text(64, UiKit.Navy, true), 40f, 9f))
            {
                ReturnToMenu();
            }

            GUI.Label(new Rect(190f, 50f, 560f, 100f), Loc.T("LEVELS", "SEVİYELER"), UiKit.Text(76, UiKit.Navy, true));

            int totalStars = 0;
            for (int level = 1; level <= FinalLevel; level++)
            {
                totalStars += GetStars(level);
            }

            Rect pill = new(770f, 66f, 266f, 84f);
            UiKit.RaisedPanel(pill, Color.white, UiKit.CreamLine, 42f, 8f);
            if (starTexture != null)
            {
                GUI.DrawTexture(new Rect(pill.x + 14f, pill.y + 12f, 60f, 60f), starTexture, ScaleMode.ScaleToFit, true);
            }
            GUI.Label(
                new Rect(pill.x + 80f, pill.y, pill.width - 92f, pill.height),
                $"{totalStars} / {FinalLevel * 3}",
                UiKit.Text(34, UiKit.Navy));
        }

        private void DrawMap()
        {
            Rect viewport = new(0f, ViewportTop, DesignWidth, ViewportHeight);
            Rect content = new(0f, 0f, DesignWidth, contentHeight);
            scrollPosition = GUI.BeginScrollView(viewport, scrollPosition, content, false, false, GUIStyle.none, GUIStyle.none);

            float visibleTop = scrollPosition.y - 300f;
            float visibleBottom = scrollPosition.y + ViewportHeight + 300f;
            int unlocked = Mathf.Clamp(PlayerPrefs.GetInt(SavedLevelKey, 1), 1, FinalLevel);

            for (int level = 1; level < FinalLevel; level++)
            {
                if (UiKit.ChapterOf(level) != UiKit.ChapterOf(level + 1))
                {
                    continue;
                }
                Vector2 from = nodeCenters[level];
                Vector2 to = nodeCenters[level + 1];
                if (Mathf.Max(from.y, to.y) < visibleTop || Mathf.Min(from.y, to.y) > visibleBottom)
                {
                    continue;
                }
                DrawPathDots(from, to, level < unlocked);
            }

            foreach ((int chapter, float top) in chapterCards)
            {
                if (top + ChapterCardHeight >= visibleTop && top <= visibleBottom)
                {
                    DrawChapterCard(chapter, top, unlocked);
                }
            }

            for (int level = 1; level <= FinalLevel; level++)
            {
                float y = nodeCenters[level].y;
                if (y >= visibleTop && y <= visibleBottom)
                {
                    DrawNode(level, unlocked);
                }
            }

            // The "PLAY!" tag goes on top of every node so the next level never hides it.
            if (GetStars(unlocked) == 0)
            {
                Vector2 center = nodeCenters[unlocked];
                Rect tag = new(center.x - 92f, center.y - CurrentNodeSize * 0.5f - 104f, 184f, 72f);
                UiKit.RaisedPanel(tag, UiKit.Lime, UiKit.LimeDark, 36f, 8f);
                GUI.Label(tag, Loc.T("PLAY!", "OYNA!"), UiKit.Text(40, Color.white, true));
            }

            GUI.EndScrollView();
        }

        private void DrawPathDots(Vector2 from, Vector2 to, bool travelled)
        {
            const float spacing = 44f;
            const float clearance = 100f;
            float length = Vector2.Distance(from, to);
            Color color = travelled ? UiKit.Gold : UiKit.PathDot;
            for (float distance = clearance; distance <= length - clearance; distance += spacing)
            {
                Vector2 point = Vector2.Lerp(from, to, distance / length);
                UiKit.Circle(new Rect(point.x - 11f, point.y - 11f, 22f, 22f), color);
            }
        }

        private void DrawNode(int level, int unlocked)
        {
            Vector2 center = nodeCenters[level];
            bool done = level < unlocked || GetStars(level) > 0;
            bool current = level == unlocked && !done;
            bool open = level <= unlocked;
            float size = current ? CurrentNodeSize : NodeSize;
            Rect node = new(center.x - size * 0.5f, center.y - size * 0.5f, size, size);

            if (current)
            {
                UiKit.Circle(new Rect(node.x - 22f, node.y - 22f, size + 44f, size + 44f), new Color(UiKit.Lime.r, UiKit.Lime.g, UiKit.Lime.b, 0.22f));
                UiKit.Circle(new Rect(node.x, node.y + 14f, size, size), UiKit.LimeDark);
                UiKit.Circle(new Rect(node.x - 10f, node.y - 10f, size + 20f, size + 20f), Color.white);
                UiKit.Circle(node, UiKit.Lime);
            }
            else
            {
                // Finished levels read like medals: 3 stars gold, 2 silver, 1 bronze.
                int earned = GetStars(level);
                Color face = !done ? UiKit.Track : earned >= 3 ? UiKit.Gold : earned == 2 ? UiKit.Silver : UiKit.Bronze;
                Color edge = !done ? UiKit.CreamLine : earned >= 3 ? UiKit.GoldDark : earned == 2 ? UiKit.SilverDark : UiKit.BronzeDark;
                UiKit.Circle(new Rect(node.x, node.y + 12f, size, size), edge);
                UiKit.Circle(node, face);
            }

            GUI.Label(
                node,
                level.ToString(CultureInfo.InvariantCulture),
                UiKit.Text(current ? 76 : 60, open ? Color.white : UiKit.LockedText, true));

            if (done && starTexture != null)
            {
                int stars = GetStars(level);
                for (int star = 0; star < 3; star++)
                {
                    GUI.color = star < stars ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.3f);
                    GUI.DrawTexture(
                        new Rect(center.x - 69f + star * 46f, node.yMax + 14f, 46f, 46f),
                        starTexture,
                        ScaleMode.ScaleToFit,
                        true);
                }
                GUI.color = Color.white;
            }

            if (open &&
                GUI.Button(new Rect(node.x - 10f, node.y - 10f, size + 20f, size + 20f), GUIContent.none, GUIStyle.none) &&
                touchDragDistance < 18f)
            {
                BackgroundMusicController.Play(Sfx.Tap);
                StartLevel(level);
            }
        }

        private void DrawChapterCard(int chapter, float top, int unlocked)
        {
            int first = UiKit.ChapterFirstLevel(chapter);
            int last = UiKit.ChapterLastLevel(chapter);
            bool locked = first > unlocked;
            Rect card = new(40f, top, DesignWidth - 80f, ChapterCardHeight);
            Color fill = locked ? Color.Lerp(UiKit.Navy, UiKit.Cream, 0.45f) : UiKit.Navy;
            UiKit.RaisedPanel(card, fill, Color.Lerp(fill, Color.black, 0.25f), 60f, 12f);

            float bottleX = card.x + 40f;
            float[] heights = { 160f, 136f, 120f };
            for (int index = 0; index < heights.Length; index++)
            {
                int identity = (chapter * 3 + index * 7) % BottleSpriteCatalog.BottleCount;
                if (BottleSpriteCatalog.TryGet(identity, out Texture2D texture, out Rect coords, out float aspect))
                {
                    float height = heights[index];
                    float width = height * aspect;
                    GUI.color = locked ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
                    GUI.DrawTextureWithTexCoords(
                        new Rect(bottleX, card.y + 35f + (heights[0] - height), width, height),
                        texture,
                        coords,
                        true);
                    GUI.color = Color.white;
                    bottleX += width + 6f;
                }
            }

            float textX = card.x + 300f;
            GUI.Label(
                new Rect(textX, card.y + 30f, 520f, 44f),
                Loc.T($"CHAPTER {chapter + 1} · LEVELS {first}–{last}", $"BÖLÜM {chapter + 1} · SEVİYE {first}–{last}"),
                UiKit.Text(28, UiKit.NavyLight, false, TextAnchor.MiddleLeft));
            GUI.Label(
                new Rect(textX, card.y + 74f, 620f, 80f),
                UiKit.ChapterName(chapter),
                UiKit.Text(56, Color.white, true, TextAnchor.MiddleLeft));

            int earned = 0;
            for (int level = first; level <= last; level++)
            {
                earned += GetStars(level);
            }
            int maximum = (last - first + 1) * 3;
            Rect bar = new(textX, card.y + 170f, 440f, 22f);
            UiKit.Panel(bar, new Color(1f, 1f, 1f, 0.18f), 11f);
            if (earned > 0)
            {
                UiKit.Panel(new Rect(bar.x, bar.y, Mathf.Max(22f, bar.width * earned / maximum), bar.height), UiKit.Gold, 11f);
            }
            GUI.Label(
                new Rect(bar.xMax + 16f, card.y + 152f, card.xMax - bar.xMax - 50f, 56f),
                $"{earned}/{maximum} ★",
                UiKit.Text(32, UiKit.Gold, false, TextAnchor.MiddleRight));
        }

        private void StartLevel(int level)
        {
            BottleGameController game = GetComponent<BottleGameController>();
            if (game == null) game = gameObject.AddComponent<BottleGameController>();
            game.BeginLevel(level);
            enabled = false;
        }

        private void ReturnToMenu()
        {
            MainMenuController menu = GetComponent<MainMenuController>();
            if (menu == null) menu = gameObject.AddComponent<MainMenuController>();
            menu.enabled = true;
            enabled = false;
        }

        private static int GetStars(int level) => Mathf.Clamp(PlayerPrefs.GetInt(GetStarsKey(level), 0), 0, 3);
        private static string GetStarsKey(int level) => $"BottleOrder.Level.{level}.Stars";
    }
}
