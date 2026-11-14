using UnityEngine;

namespace Skyfall.UI
{
    /// <summary>
    /// Identidad visual compartida por el menú. Centraliza paleta, tipografía y sprites
    /// generados en runtime para que la UI no dependa de assets externos.
    /// </summary>
    public static class UITheme
    {
        public static readonly Color Ink = Hex("03090F");
        public static readonly Color PanelFill = new Color(0.024f, 0.075f, 0.098f, 0.88f);
        public static readonly Color PanelStroke = new Color(0.37f, 0.91f, 0.88f, 0.20f);
        public static readonly Color Aether = Hex("5FE7E0");
        public static readonly Color AetherDim = Hex("2E8F92");
        public static readonly Color Gold = Hex("E8C27A");
        public static readonly Color TextPrimary = Hex("EAF6F5");
        public static readonly Color TextMuted = Hex("89A7AC");
        public static readonly Color Line = new Color(0.37f, 0.91f, 0.88f, 0.22f);
        public static readonly Color ButtonFill = new Color(0.035f, 0.11f, 0.14f, 0.72f);
        public static readonly Color FieldFill = new Color(0.02f, 0.07f, 0.09f, 0.92f);

        private static Font font;
        private static Sprite white;
        private static Sprite panel;
        private static Sprite button;
        private static Sprite field;
        private static Sprite pill;
        private static Sprite track;

        public static Font Font
        {
            get
            {
                if (font == null)
                    font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Sprite White
        {
            get
            {
                if (white == null)
                {
                    var texture = NewTexture(4, 4);
                    Color[] pixels = new Color[16];
                    for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                    texture.SetPixels(pixels);
                    texture.Apply();
                    white = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
                }
                return white;
            }
        }

        public static Sprite Panel => panel != null ? panel : panel = Rounded(PanelFill, PanelStroke, 1, 18);
        public static Sprite Button => button != null ? button : button = Rounded(ButtonFill, PanelStroke, 1, 10);
        public static Sprite Field => field != null ? field : field = Rounded(FieldFill, PanelStroke, 1, 8);
        public static Sprite Pill => pill != null ? pill : pill = Rounded(Color.white, Color.clear, 0, 20);
        public static Sprite Track => track != null ? track : track = Rounded(new Color(1f, 1f, 1f, 0.10f), Color.clear, 0, 12);

        public static Color WithAlpha(this Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        public static Color Hex(string value)
        {
            return ColorUtility.TryParseHtmlString("#" + value, out Color color) ? color : Color.magenta;
        }

        /// <summary>Crea un degradado vertical de dos colores para fondos y viñetas.</summary>
        public static Sprite VerticalGradient(Color bottom, Color top)
        {
            const int height = 256;
            Texture2D texture = NewTexture(2, height);
            var pixels = new Color[2 * height];
            for (int y = 0; y < height; y++)
            {
                Color color = Color.Lerp(bottom, top, y / (height - 1f));
                pixels[y * 2] = color;
                pixels[y * 2 + 1] = color;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 2, height), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Crea un degradado horizontal de izquierda a derecha.</summary>
        public static Sprite HorizontalGradient(Color left, Color right)
        {
            const int width = 256;
            Texture2D texture = NewTexture(width, 2);
            var pixels = new Color[width * 2];
            for (int x = 0; x < width; x++)
            {
                Color color = Color.Lerp(left, right, x / (width - 1f));
                pixels[x] = color;
                pixels[x + width] = color;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, width, 2), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Texture2D NewTexture(int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        /// <summary>
        /// Rectángulo redondeado con borde, generado píxel a píxel y configurado como sprite
        /// 9-slice para poder escalarlo sin deformar las esquinas.
        /// </summary>
        private static Sprite Rounded(Color fill, Color border, int borderWidth, int radius)
        {
            const int size = 64;
            radius = Mathf.Clamp(radius, 1, size / 2 - 1);
            Texture2D texture = NewTexture(size, size);
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float inner = half - radius;
            float halfBorder = borderWidth * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half) - inner;
                    float py = Mathf.Abs(y + 0.5f - half) - inner;
                    float outside = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                    float distance = outside + Mathf.Min(Mathf.Max(px, py), 0f) - radius;

                    Color color;
                    if (distance > 0.5f)
                        color = Color.clear;
                    else if (distance > -Mathf.Max(borderWidth, 0.001f) - halfBorder)
                        color = borderWidth > 0 ? border : fill;
                    else
                        color = fill;

                    if (borderWidth == 0 && distance > -1f)
                        color.a *= Mathf.Clamp01(-distance + 0.5f);
                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            float slice = radius + 2f;
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f,
                0, SpriteMeshType.FullRect, new Vector4(slice, slice, slice, slice));
        }
    }
}
