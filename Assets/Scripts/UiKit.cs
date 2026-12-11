using System.Collections.Generic;
using UnityEngine;

namespace BottleBattle
{
    /// <summary>
    /// Shared look for the IMGUI screens: palette, fonts, anti-aliased rounded panels,
    /// raised buttons and level chapters. All sizes are in the 1080 x 1920 design space.
    /// </summary>
    public static class UiKit
    {
        public static readonly Color Cream = Html("#FFF8E8");
        public static readonly Color CreamLine = Html("#EADBB8");
        public static readonly Color CardShadow = Html("#D9C69C");
        public static readonly Color Navy = Html("#123E64");
        public static readonly Color NavyLight = Html("#A9C3DA");
        public static readonly Color Muted = Html("#5F7387");
        public static readonly Color Coral = Html("#FF5266");
        public static readonly Color CoralDark = Html("#C93246");
        public static readonly Color CoralSoft = Html("#FFE1E4");
        public static readonly Color Cyan = Html("#15AFE0");
        public static readonly Color Lime = Html("#84C62D");
        public static readonly Color LimeDark = Html("#5E9418");
        public static readonly Color LimeSoft = Html("#E6F5D3");
        public static readonly Color LimeText = Html("#3F7A0E");
        public static readonly Color Gold = Html("#FFB817");
        public static readonly Color GoldDark = Html("#C98A00");
        public static readonly Color GoldSoft = Html("#FFF1CC");
        public static readonly Color Silver = Html("#9DB4CC");
        public static readonly Color SilverDark = Html("#6F88A3");
        public static readonly Color Bronze = Html("#E39A5B");
        public static readonly Color BronzeDark = Html("#B06A2E");
        public static readonly Color Brown = Html("#7A5C22");
        public static readonly Color Oak = Html("#C88538");
        public static readonly Color OakDark = Html("#A86A28");
        public static readonly Color Track = Html("#EFE6D2");
        public static readonly Color PathDot = Html("#E5D3A8");
        public static readonly Color LockedText = Html("#8F7E61");
        public static readonly Color CoverLight = Html("#D5DCE3");
        public static readonly Color CoverShade = Html("#C3CBD4");
        public static readonly Color CoverCap = Html("#9AA6B2");
        public static readonly Color CoverMark = Html("#6F7F8F");
        public static readonly Color Overlay = new(0.06f, 0.13f, 0.21f, 0.74f);
        public static readonly Color SoftShadow = new(0.07f, 0.24f, 0.39f, 0.13f);
        public static readonly Color White = Color.white;

        private static readonly Dictionary<int, GUIStyle> PanelStyles = new();
        private static readonly Dictionary<long, GUIStyle> OutlineStyles = new();
        private static readonly Dictionary<string, GUIStyle> TextStyles = new();
        private static Texture2D circleTexture;
        private static Font displayFont;
        private static Font bodyFont;

        private static readonly (int first, int last, string name)[] Chapters =
        {
            (1, 10, "THE KITCHEN"),
            (11, 20, "THE PANTRY"),
            (21, 35, "THE CORNER SHOP"),
            (36, 50, "THE CAFE"),
            (51, 70, "THE MARKET"),
            (71, 100, "THE WAREHOUSE")
        };

        /// <summary>Fredoka, always: used for the "BOTTLE BATTLE" logo.</summary>
        public static Font LogoFont => displayFont != null ? displayFont : displayFont = LoadFont("Fonts/Fredoka-SemiBold");

        /// <summary>Display face for titles and buttons. Fredoka has no Ğ, Ş or İ, so Turkish uses Inter.</summary>
        public static Font Display => Loc.Turkish ? Body : LogoFont;
        public static Font Body => bodyFont != null ? bodyFont : bodyFont = LoadFont("Fonts/Inter-Bold");

        public static int ChapterCount => Chapters.Length;

        /// <summary>
        /// Colour to put in GUI.color. The project renders in linear colour space, where IMGUI
        /// treats GUI.color as linear and the result looks washed out; convert so the sRGB hex
        /// values above appear as designed. Text colours in GUIStyles are not affected.
        /// </summary>
        public static Color Tint(Color color)
        {
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
        }

        public static int ChapterOf(int level)
        {
            for (int index = 0; index < Chapters.Length; index++)
            {
                if (level <= Chapters[index].last)
                {
                    return index;
                }
            }
            return Chapters.Length - 1;
        }

        public static int ChapterFirstLevel(int chapter) => Chapters[chapter].first;
        public static int ChapterLastLevel(int chapter) => Chapters[chapter].last;
        public static string ChapterName(int chapter) => Loc.Turkish ? ChapterNamesTr[chapter] : Chapters[chapter].name;

        private static readonly string[] ChapterNamesTr = { "MUTFAK", "KİLER", "KÖŞE BAKKALI", "KAFE", "PAZAR", "DEPO" };

        public static string Moves(int count) => Loc.Turkish ? $"{count} HAMLE" : count == 1 ? "1 MOVE" : $"{count} MOVES";

        /// <summary>A text style using Fredoka (display) or Inter Bold (body). Cached per combination.</summary>
        public static GUIStyle Text(
            int size,
            Color color,
            bool display = false,
            TextAnchor anchor = TextAnchor.MiddleCenter,
            bool wrap = false)
        {
            string key = $"{size}-{ColorUtility.ToHtmlStringRGBA(color)}-{display}-{(int)anchor}-{wrap}-{Loc.Turkish}";
            if (TextStyles.TryGetValue(key, out GUIStyle style))
            {
                return style;
            }

            style = new GUIStyle
            {
                font = display ? Display : Body,
                fontSize = size,
                fontStyle = FontStyle.Normal,
                alignment = anchor,
                wordWrap = wrap,
                clipping = TextClipping.Overflow,
                normal = { textColor = color },
                hover = { textColor = color },
                active = { textColor = color }
            };
            TextStyles[key] = style;
            return style;
        }

        /// <summary>Flat rounded rectangle with smooth corners.</summary>
        public static void Panel(Rect rect, Color fill, float radius)
        {
            if (Event.current.type != EventType.Repaint || rect.width <= 0f || rect.height <= 0f)
            {
                return;
            }

            int pixelRadius = Mathf.Clamp(
                Mathf.RoundToInt(Mathf.Min(radius, rect.width * 0.5f, rect.height * 0.5f)),
                2,
                160);
            Color previous = GUI.color;
            GUI.color = previous * Tint(fill);
            GetPanelStyle(pixelRadius).Draw(rect, false, false, false, false);
            GUI.color = previous;
        }

        /// <summary>Rounded panel with a solid "3D" lip under it, like the buttons in the menu.</summary>
        public static void RaisedPanel(Rect rect, Color fill, Color lip, float radius, float depth = 12f)
        {
            Panel(new Rect(rect.x, rect.y + depth, rect.width, rect.height), lip, radius);
            Panel(rect, fill, radius);
        }

        /// <summary>Smooth rounded outline (ring) of the given thickness.</summary>
        public static void Outline(Rect rect, Color color, float radius, float thickness)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            int pixelRadius = Mathf.Clamp(
                Mathf.RoundToInt(Mathf.Min(radius, rect.width * 0.5f, rect.height * 0.5f)),
                4,
                160);
            int pixelThickness = Mathf.Clamp(Mathf.RoundToInt(thickness), 1, pixelRadius);
            Color previous = GUI.color;
            GUI.color = previous * Tint(color);
            GetOutlineStyle(pixelRadius, pixelThickness).Draw(rect, false, false, false, false);
            GUI.color = previous;
        }

        public static void Circle(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = previous * Tint(color);
            GUI.DrawTexture(rect, GetCircleTexture(), ScaleMode.StretchToFill, true);
            GUI.color = previous;
        }

        /// <summary>
        /// Raised button: coloured face over a darker lip that sinks while pressed.
        /// Returns true on click.
        /// </summary>
        private static bool primaryMouseHeld;

        public static bool Button(
            Rect rect,
            string label,
            Color fill,
            Color lip,
            GUIStyle textStyle,
            float radius = 48f,
            float depth = 12f)
        {
            Event current = Event.current;
            // The project uses the Input System only, so the legacy Input class
            // throws; track the primary button from IMGUI events instead.
            if (current.rawType == EventType.MouseDown && current.button == 0)
            {
                primaryMouseHeld = true;
            }
            else if (current.rawType == EventType.MouseUp && current.button == 0)
            {
                primaryMouseHeld = false;
            }

            bool pressed = GUI.enabled &&
                           primaryMouseHeld &&
                           rect.Contains(current.mousePosition);
            float sink = pressed ? depth * 0.6f : 0f;
            Rect face = new(rect.x, rect.y + sink, rect.width, rect.height);

            Panel(new Rect(rect.x, rect.y + depth, rect.width, rect.height), lip, radius);
            Panel(face, fill, radius);
            if (!string.IsNullOrEmpty(label))
            {
                GUI.Label(face, label, textStyle);
            }

            bool clicked = GUI.Button(new Rect(rect.x, rect.y, rect.width, rect.height + depth), GUIContent.none, GUIStyle.none);
            if (clicked)
            {
                BackgroundMusicController.Play(Sfx.Tap);
            }

            return clicked;
        }

        /// <summary>
        /// Sets GUI.matrix so a designWidth x designHeight canvas fits inside
        /// Screen.safeArea (uniform scale, centred horizontally). The canvas is
        /// centred vertically, or pinned to the top of the safe area when
        /// anchorTop is true. Phones taller than 9:16 (every notched iPhone)
        /// leave spare space above/below the canvas; use ScreenRect() to paint it.
        /// </summary>
        public static void FitToSafeArea(float designWidth, float designHeight, bool anchorTop = false)
        {
            Rect safeArea = Screen.safeArea;
            if (safeArea.width <= 0f || safeArea.height <= 0f)
            {
                safeArea = new Rect(0f, 0f, Screen.width, Screen.height);
            }

            float scale = Mathf.Min(safeArea.width / designWidth, safeArea.height / designHeight);
            float safeTop = Screen.height - safeArea.yMax;
            float offsetX = safeArea.x + (safeArea.width - designWidth * scale) * 0.5f;
            float offsetY = anchorTop ? safeTop : safeTop + (safeArea.height - designHeight * scale) * 0.5f;
            GUI.matrix = Matrix4x4.TRS(
                new Vector3(offsetX, offsetY, 0f),
                Quaternion.identity,
                new Vector3(scale, scale, 1f));
        }

        /// <summary>
        /// The whole physical screen (notch and home-indicator areas included)
        /// expressed in the current GUI.matrix coordinates.
        /// </summary>
        public static Rect ScreenRect()
        {
            Matrix4x4 inverse = GUI.matrix.inverse;
            Vector3 topLeft = inverse.MultiplyPoint3x4(Vector3.zero);
            Vector3 bottomRight = inverse.MultiplyPoint3x4(new Vector3(Screen.width, Screen.height, 0f));
            return Rect.MinMaxRect(topLeft.x, topLeft.y, bottomRight.x, bottomRight.y);
        }

        /// <summary>Fills the whole screen (not just the design canvas) with a colour.</summary>
        public static void FillScreen(Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(ScreenRect(), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public static void DrawOverlay(float width, float height)
        {
            // Cover the whole screen so popups also dim the space around the canvas.
            FillScreen(Tint(Overlay));
        }

        /// <summary>Cream card with a coloured title banner overlapping its top edge.</summary>
        public static void BannerCard(Rect card, string title, Color bannerFill, Color bannerLip)
        {
            RaisedPanel(card, Cream, CardShadow, 80f, 20f);
            GUIStyle titleStyle = Text(72, White, true);
            float bannerWidth = Mathf.Min(card.width - 80f, titleStyle.CalcSize(new GUIContent(title)).x + 140f);
            Rect banner = new(card.center.x - bannerWidth * 0.5f, card.y - 72f, bannerWidth, 144f);
            RaisedPanel(banner, bannerFill, bannerLip, 56f, 14f);
            GUI.Label(banner, title, titleStyle);
        }

        /// <summary>A small labelled stat tile (e.g. MOVES / 9).</summary>
        public static void StatChip(Rect rect, string label, string value, Color fill, Color labelColor)
        {
            Panel(rect, fill, 44f);
            GUI.Label(new Rect(rect.x, rect.y + 18f, rect.width, 40f), label, Text(28, labelColor));
            GUI.Label(new Rect(rect.x, rect.y + 58f, rect.width, rect.height - 70f), value, Text(64, Navy, true));
        }

        private static GUIStyle GetPanelStyle(int radius)
        {
            if (PanelStyles.TryGetValue(radius, out GUIStyle style) && style.normal.background != null)
            {
                return style;
            }

            int size = radius * 2 + 2;
            var texture = NewTexture(size, $"Panel-{radius}");
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = RoundedDistance(x, y, size, radius);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - distance));
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);

            style = SlicedStyle(texture, radius + 1);
            PanelStyles[radius] = style;
            return style;
        }

        private static GUIStyle GetOutlineStyle(int radius, int thickness)
        {
            long key = radius * 1000L + thickness;
            if (OutlineStyles.TryGetValue(key, out GUIStyle style) && style.normal.background != null)
            {
                return style;
            }

            int size = radius * 2 + 2;
            var texture = NewTexture(size, $"Outline-{radius}-{thickness}");
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = RoundedDistance(x, y, size, radius);
                    float alpha = Mathf.Clamp01(0.5f - distance) * Mathf.Clamp01(0.5f + distance + thickness);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);

            style = SlicedStyle(texture, radius + 1);
            OutlineStyles[key] = style;
            return style;
        }

        private static Texture2D GetCircleTexture()
        {
            if (circleTexture != null)
            {
                return circleTexture;
            }

            const int size = 128;
            circleTexture = NewTexture(size, "Circle");
            var pixels = new Color[size * size];
            Vector2 center = new(size * 0.5f, size * 0.5f);
            float radius = size * 0.5f - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) - radius;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - distance));
                }
            }
            circleTexture.SetPixels(pixels);
            circleTexture.Apply(false, true);
            return circleTexture;
        }

        /// <summary>Signed distance from a pixel centre to the edge of a size x size square with rounded corners.</summary>
        private static float RoundedDistance(int x, int y, int size, int radius)
        {
            float half = size * 0.5f;
            float px = Mathf.Abs(x + 0.5f - half) - (half - radius - 0.5f);
            float py = Mathf.Abs(y + 0.5f - half) - (half - radius - 0.5f);
            float outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude;
            float inside = Mathf.Min(Mathf.Max(px, py), 0f);
            return outside + inside - radius;
        }

        private static Texture2D NewTexture(int size, string name)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        private static GUIStyle SlicedStyle(Texture2D texture, int slice)
        {
            return new GUIStyle
            {
                normal = { background = texture },
                border = new RectOffset(slice, slice, slice, slice)
            };
        }

        private static Font LoadFont(string path)
        {
            Font font = Resources.Load<Font>(path);
            if (font == null)
            {
                font = Resources.Load<Font>("Fonts/Inter-Regular");
            }
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return font;
        }

        private static Color Html(string html)
        {
            ColorUtility.TryParseHtmlString(html, out Color color);
            return color;
        }
    }
}
