using Skyfall.UI.PaintballHUD;
using UnityEngine;

namespace Skyfall.UI
{
    /// <summary>
    /// Identidad visual compartida por todos los menus del juego. Reutiliza la paleta y los
    /// paneles biselados del HUD de Paintball Royale para que menu y partida se sientan como
    /// una sola interfaz. La tipografia deportiva (Oswald) se carga desde Resources; si no
    /// existe, cae en la fuente integrada de Unity.
    /// </summary>
    public static class UITheme
    {
        // === Paleta oficial (misma que PaintballPalette) ===
        public static readonly Color Ink = Hex("080C12");
        public static readonly Color PanelFill = new Color(0.063f, 0.094f, 0.125f, 0.92f);
        public static readonly Color PanelStroke = new Color(0f, 0.898f, 1f, 0.30f);
        public static readonly Color Aether = Hex("00E5FF");
        public static readonly Color AetherDim = Hex("00B8CC");
        public static readonly Color Gold = Hex("FF8C32");
        public static readonly Color TextPrimary = Hex("FFFFFF");
        public static readonly Color TextMuted = Hex("8898A8");
        public static readonly Color Line = new Color(0f, 0.898f, 1f, 0.18f);
        public static readonly Color ButtonFill = new Color(0.082f, 0.118f, 0.165f, 0.82f);
        public static readonly Color FieldFill = new Color(0.031f, 0.055f, 0.078f, 0.92f);

        // Acentos funcionales reutilizados por menus y manual.
        public static readonly Color Shield = Hex("40E0A0");
        public static readonly Color Warning = Hex("FF8C32");
        public static readonly Color Danger = Hex("FF4141");
        public static readonly Color Garnet = Hex("6A1B2F");
        public static readonly Color Pink = Hex("FF3D9A");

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
                    font = Resources.Load<Font>("Fonts/Oswald-Bold");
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

        // Paneles biselados del HUD: comparten corte, borde luminoso y acabado metalico.
        public static Sprite Panel => panel != null ? panel
            : panel = PaintballArt.Panel(PanelFill, PanelStroke, false, 15f, 1.6f);

        public static Sprite Button => button != null ? button
            : button = PaintballArt.Panel(ButtonFill, PanelStroke, false, 9f, 1.6f);

        public static Sprite Field => field != null ? field
            : field = PaintballArt.Panel(FieldFill, new Color(0f, 0.898f, 1f, 0.18f), true, 7f, 1.2f);

        public static Sprite Pill => pill != null ? pill : pill = PaintballArt.Pill;

        public static Sprite Track => track != null ? track : track = Rounded(new Color(1f, 1f, 1f, 0.10f), Color.clear, 0, 12);

        // Hexagonos para numeracion, insignias y decoracion de los menus.
        public static Sprite HexPlate => PaintballArt.Hexagon(false);
        public static Sprite HexOutline => PaintballArt.Hexagon(true);

        public static Color WithAlpha(this Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        public static Color Hex(string value)
        {
            return ColorUtility.TryParseHtmlString("#" + value, out Color color) ? color : Color.magenta;
        }

        /// <summary>Crea un degradado vertical de dos colores para fondos y vinetas.</summary>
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
        /// Rectangulo redondeado con borde, generado pixel a pixel y configurado como sprite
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
