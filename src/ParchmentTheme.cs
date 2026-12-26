using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;

namespace ModMenu
{
    /// <summary>
    /// Procedural hand-drawn storybook parchment sprites & DICEOMANCER color palette + native TMP font discovery.
    /// Generates resolution-independent 9-slice sprites with bold dark ink outlines and subtle paper grain
    /// so the Mod Menu blends seamlessly with DICEOMANCER's hand-painted tabletop aesthetic.
    /// </summary>
    public static class ParchmentTheme
    {
        // DICEOMANCER Storybook Palette
        public static readonly Color ScrimColor = new Color(0.09f, 0.07f, 0.09f, 0.74f);
        public static readonly Color InkDark = Hex("#2E221C");
        public static readonly Color InkMedium = Hex("#524136");
        public static readonly Color InkMuted = Hex("#7A6759");
        public static readonly Color HeaderBg = Hex("#31241E");
        public static readonly Color HeaderAccent = Hex("#C9A25B");
        public static readonly Color CreamTitle = Hex("#F7F1D8");
        public static readonly Color ParchmentMain = Hex("#F5EEDB");
        public static readonly Color ParchmentCard = Hex("#ECE1C6");
        public static readonly Color ParchmentCardAlt = Hex("#F2E9D2");
        public static readonly Color ParchmentSelected = Hex("#FCF5DC");
        public static readonly Color ParchmentInput = Hex("#FAF5E6");
        public static readonly Color ParchmentFooter = Hex("#E5D8B9");
        public static readonly Color DividerColor = Hex("#C9B795");

        // Tabletop Action & Mana Accent Colors
        public static readonly Color AmberNormal = Hex("#E27D27");
        public static readonly Color AmberHover = Hex("#F1933B");
        public static readonly Color AmberPressed = Hex("#C26218");

        public static readonly Color SageNormal = Hex("#4B8857");
        public static readonly Color SageHover = Hex("#5C9E69");
        public static readonly Color SagePressed = Hex("#3A6D44");

        public static readonly Color CrimsonNormal = Hex("#C24B3E");
        public static readonly Color CrimsonHover = Hex("#D65E51");
        public static readonly Color CrimsonPressed = Hex("#9D372C");

        public static readonly Color TealNormal = Hex("#4A7D8B");
        public static readonly Color LilacAccent = Hex("#B786B8"); // DICEOMANCER logo hex die accent
        public static readonly Color SteelBlue = Hex("#4E7FB0");

        public static readonly Color NeutralBtnNormal = Hex("#E4D7B9");
        public static readonly Color NeutralBtnHover = Hex("#EFE4C9");
        public static readonly Color NeutralBtnPressed = Hex("#CFC09D");

        public static readonly Color RestartBannerBg = Hex("#F6D696");
        public static readonly Color RestartBannerBorder = Hex("#C97420");
        public static readonly Color ErrorCardBg = Hex("#F4D4CE");
        public static readonly Color ErrorCardBorder = Hex("#B23D32");

        public static readonly Color[] MonogramPalette =
        {
            Hex("#B786B8"), // Lilac (Purple mana)
            Hex("#D25949"), // Coral (Red mana)
            Hex("#5285B5"), // Sky (Blue mana)
            Hex("#549164"), // Moss (Green mana)
            Hex("#D98C34")  // Amber (Lantern)
        };

        // Cached 9-slice sprites
        public static Sprite PanelSprite { get; private set; } = null!;
        public static Sprite CardSprite { get; private set; } = null!;
        public static Sprite SelectedCardSprite { get; private set; } = null!;
        public static Sprite HeaderSprite { get; private set; } = null!;
        public static Sprite ButtonSprite { get; private set; } = null!;
        public static Sprite PillSprite { get; private set; } = null!;
        public static Sprite InputSprite { get; private set; } = null!;
        public static Sprite TrackSprite { get; private set; } = null!;
        public static Sprite KnobSprite { get; private set; } = null!;
        public static Sprite HexDiceSprite { get; private set; } = null!;
        public static Sprite ErrorBoxSprite { get; private set; } = null!;
        public static Sprite BannerSprite { get; private set; } = null!;

        public static TMP_FontAsset? GameFont { get; private set; }

        private static bool _spritesInitialized;

        public static void EnsureInitialized()
        {
            if (!_spritesInitialized)
            {
                _spritesInitialized = true;
                PanelSprite = CreateInkCardSprite(96, 18, 4.0f, ParchmentMain, InkDark, true, true);
                CardSprite = CreateInkCardSprite(72, 13, 2.6f, Color.white, InkDark, false, true);
                SelectedCardSprite = CreateInkCardSprite(72, 13, 3.6f, ParchmentSelected, AmberNormal, false, true);
                HeaderSprite = CreateTopRoundedHeaderSprite(96, 16, HeaderBg, HeaderAccent, InkDark);
                ButtonSprite = CreateInkCardSprite(64, 11, 2.6f, Color.white, InkDark, false, false);
                PillSprite = CreatePillSprite(64, 32, 2.0f, Color.white, InkDark);
                InputSprite = CreateInkCardSprite(64, 10, 2.4f, ParchmentInput, InkMedium, false, false);
                TrackSprite = CreatePillSprite(64, 20, 2.0f, Hex("#D9C9A8"), InkDark);
                KnobSprite = CreateCircleSprite(44, 3.0f, ParchmentMain, InkDark, AmberNormal);
                HexDiceSprite = CreateHexDieSprite(64, LilacAccent, InkDark, CreamTitle);
                ErrorBoxSprite = CreateInkCardSprite(64, 10, 2.4f, ErrorCardBg, ErrorCardBorder, false, false);
                BannerSprite = CreateInkCardSprite(64, 10, 2.4f, RestartBannerBg, RestartBannerBorder, false, false);
            }

            if (GameFont == null)
            {
                DiscoverGameFont();
            }
        }

        public static void CaptureFontFrom(TMP_Text? text)
        {
            if (text != null && text.font != null)
            {
                GameFont = text.font;
            }
        }

        public static TMP_FontAsset? DiscoverGameFont()
        {
            if (GameFont != null) return GameFont;

            try
            {
                // 1. Prefer an active TMP_Text in the current scene (exact MainMenu/UI hand-drawn font)
                var texts = UnityEngine.Object.FindObjectsOfType<TextMeshProUGUI>(true);
                foreach (var t in texts)
                {
                    if (t == null || t.font == null) continue;
                    var fname = t.font.name ?? "";
                    if (fname.IndexOf("LiberationSans", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    GameFont = t.font;
                    return GameFont;
                }

                // 2. Scan loaded TMP_FontAssets
                var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
                var preferred = fonts.FirstOrDefault(f =>
                    f != null &&
                    !string.IsNullOrEmpty(f.name) &&
                    f.name.IndexOf("LiberationSans", StringComparison.OrdinalIgnoreCase) < 0 &&
                    (f.fallbackFontAssetTable != null && f.fallbackFontAssetTable.Count > 0));

                GameFont = preferred ?? fonts.FirstOrDefault(f => f != null) ?? TMP_Settings.defaultFontAsset;
            }
            catch
            {
                GameFont = TMP_Settings.defaultFontAsset;
            }

            return GameFont;
        }

        public static Sprite? TryLoadModIcon(string modDirectory)
        {
            if (string.IsNullOrEmpty(modDirectory)) return null;
            string[] candidates =
            {
                "mod_image.png",
                "icon.png",
                "assets/icon.png",
                "assets/mod_image.png"
            };

            foreach (var rel in candidates)
            {
                var path = Path.Combine(modDirectory, rel);
                if (!File.Exists(path)) continue;
                try
                {
                    var bytes = File.ReadAllBytes(path);
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (tex.LoadImage(bytes))
                    {
                        tex.filterMode = FilterMode.Bilinear;
                        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    }
                    UnityEngine.Object.Destroy(tex);
                }
                catch { }
            }

            return null;
        }

        public static Color GetMonogramColor(string modId)
        {
            int hash = 17;
            if (!string.IsNullOrEmpty(modId))
            {
                for (int i = 0; i < modId.Length; i++)
                {
                    hash = hash * 31 + modId[i];
                }
            }
            return MonogramPalette[Math.Abs(hash) % MonogramPalette.Length];
        }

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;
        }

        private static Sprite CreateInkCardSprite(
            int size,
            int radius,
            float borderWidth,
            Color fill,
            Color border,
            bool withPaperGrain,
            bool withInnerRim)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = (size - 1) * 0.5f;
            float r = radius;
            float bx = half - r - 1f;
            float by = half - r - 1f;

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Subtle hand-drawn organic ink wobble (0.35px)
                    float wobble = Mathf.Sin(x * 0.37f + y * 0.19f) * 0.28f;
                    float dx = Mathf.Abs(x - half) - bx;
                    float dy = Mathf.Abs(y - half) - by;
                    float sd = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                               + Mathf.Min(Mathf.Max(dx, dy), 0f) - r + wobble;

                    if (sd > 1.2f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float outerAlpha = Mathf.Clamp01(0.6f - sd);
                    float innerDist = -sd;

                    Color col;
                    if (innerDist < borderWidth)
                    {
                        col = border;
                    }
                    else
                    {
                        float blend = Mathf.Clamp01(innerDist - borderWidth);
                        Color baseFill = fill;

                        if (withPaperGrain)
                        {
                            float n = HashNoise(x, y) * 0.022f - 0.011f;
                            baseFill = new Color(
                                Mathf.Clamp01(baseFill.r + n),
                                Mathf.Clamp01(baseFill.g + n * 0.9f),
                                Mathf.Clamp01(baseFill.b + n * 0.7f),
                                baseFill.a);
                        }

                        if (withInnerRim && innerDist < borderWidth + 2.2f)
                        {
                            baseFill = Color.Lerp(baseFill, Color.white, 0.18f);
                        }

                        col = Color.Lerp(border, baseFill, blend);
                    }

                    col.a *= outerAlpha;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);

            int slice = Mathf.Min(size / 2 - 2, radius + Mathf.CeilToInt(borderWidth) + 3);
            return Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(slice, slice, slice, slice));
        }

        private static Sprite CreateTopRoundedHeaderSprite(int size, int radius, Color fill, Color trim, Color outline)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = (size - 1) * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isTopHalf = y > size / 2;
                    float dx = Mathf.Abs(x - half) - (half - radius - 1f);
                    float dy = isTopHalf ? (y - (size - 1 - radius - 1f)) : -radius;
                    float sd = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                               + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;

                    if (sd > 1.0f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.5f - sd);
                    Color col = fill;

                    if (y < 4)
                    {
                        col = trim;
                    }
                    else if (y < 6)
                    {
                        col = outline;
                    }
                    else if (-sd < 3.0f)
                    {
                        col = outline;
                    }

                    col.a *= alpha;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);

            int slice = radius + 6;
            return Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(slice, 10, slice, slice));
        }

        private static Sprite CreatePillSprite(int width, int height, float borderWidth, Color fill, Color border)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float r = (height - 2f) * 0.5f;
            float cx = (width - 1) * 0.5f;
            float cy = (height - 1) * 0.5f;
            float bx = cx - r - 1f;

            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x - cx) - bx, 0f);
                    float dy = y - cy;
                    float sd = Mathf.Sqrt(dx * dx + dy * dy) - r;

                    if (sd > 1.0f)
                    {
                        pixels[y * width + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.6f - sd);
                    float inner = -sd;
                    Color col = inner < borderWidth ? border : Color.Lerp(border, fill, Mathf.Clamp01(inner - borderWidth));
                    col.a *= alpha;
                    pixels[y * width + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);

            int sx = Mathf.FloorToInt(r) + 2;
            int sy = Mathf.Max(4, height / 3);
            return Sprite.Create(
                tex,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(sx, sy, sx, sy));
        }

        private static Sprite CreateCircleSprite(int size, float borderWidth, Color fill, Color border, Color pip)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float c = (size - 1) * 0.5f;
            float r = c - 1.5f;
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    float sd = d - r;
                    if (sd > 1.0f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.6f - sd);
                    Color col;
                    if (-sd < borderWidth) col = border;
                    else if (d < r * 0.34f) col = pip;
                    else col = fill;

                    col.a *= alpha;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);

            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateHexDieSprite(int size, Color fill, Color border, Color innerLines)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float c = (size - 1) * 0.5f;
            float r = c - 4f;
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Flat/pointy hexagon SDF
                    float px = Mathf.Abs(x - c);
                    float py = Mathf.Abs(y - c);
                    float sd = Mathf.Max(px * 0.8660254f + py * 0.5f, py) - r * 0.8660254f;

                    if (sd > 1.2f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.6f - sd);
                    Color col;
                    if (-sd < 3.4f)
                    {
                        col = border;
                    }
                    else
                    {
                        // Subtle 3D cube facets inside hexagon (classic die silhouette)
                        float rx = x - c;
                        float ry = y - c;
                        float shade = ry > 0 ? (rx < 0 ? 1.08f : 0.94f) : 0.84f;
                        col = new Color(
                            Mathf.Clamp01(fill.r * shade),
                            Mathf.Clamp01(fill.g * shade),
                            Mathf.Clamp01(fill.b * shade),
                            1f);

                        // Inner Y-edges of isometric die
                        bool onCenterDown = Mathf.Abs(rx) < 1.3f && ry < 0;
                        bool onUpperLeft = ry >= 0 && Mathf.Abs(ry - (-rx * 0.577f)) < 1.4f && rx <= 0;
                        bool onUpperRight = ry >= 0 && Mathf.Abs(ry - (rx * 0.577f)) < 1.4f && rx >= 0;
                        if (onCenterDown || onUpperLeft || onUpperRight)
                        {
                            col = Color.Lerp(col, innerLines, 0.55f);
                        }
                    }

                    col.a *= alpha;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);

            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float HashNoise(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7FFFFFFF) / (float)0x7FFFFFFF;
        }
    }
}
