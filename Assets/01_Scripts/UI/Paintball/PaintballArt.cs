using System;
using System.Collections.Generic;
using UnityEngine;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>
    /// Sprites vectoriales generados una sola vez (SDF) para que el HUD no dependa de assets externos
    /// y mantenga una iconografía coherente. Los iconos son blancos y se tiñen con Image.color.
    /// </summary>
    public static class PaintballArt
    {
        private const int IconSize = 64;

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public enum Icon
        {
            Grenade, Dash, Infinity, GrenadePack, Shield, Health, Rifle, Target, Hit, Death,
            Clock, Star, Warning, Reload, Diamond, Chevrons, Triangle, PlayerArrow, Plus, Bolt
        }

        // ---------------------------------------------------------------- sprites públicos

        public static Sprite WhitePixel => Get("white", () => Raster(4, 4, 100f, Vector4.zero, (x, y) => Color.white));

        public static Sprite Pill => Get("pill", () => Raster(32, 32, 100f, new Vector4(12, 12, 12, 12), (x, y) =>
        {
            Vector2 p = new Vector2(x + 0.5f - 16f, y + 0.5f - 16f);
            float dist = RoundBox(p, new Vector2(16f, 16f), 16f);
            return new Color(1f, 1f, 1f, Cov(dist));
        }));

        public static Sprite Circle => Get("circle", () => Raster(128, 128, 100f, Vector4.zero, (x, y) =>
        {
            Vector2 p = new Vector2(x + 0.5f - 64f, y + 0.5f - 64f);
            return new Color(1f, 1f, 1f, Cov(p.magnitude - 63f));
        }));

        public static Sprite SoftCircle => Get("softcircle", () => Raster(128, 128, 100f, Vector4.zero, (x, y) =>
        {
            Vector2 p = new Vector2(x + 0.5f - 64f, y + 0.5f - 64f) / 64f;
            float a = Mathf.Clamp01(1f - p.magnitude);
            return new Color(1f, 1f, 1f, a * a);
        }));

        /// <summary>Anillo; thickness en fracción del radio (0-1).</summary>
        public static Sprite Ring(float thickness)
        {
            string key = "ring" + thickness.ToString("F2");
            return Get(key, () => Raster(128, 128, 100f, Vector4.zero, (x, y) =>
            {
                Vector2 p = new Vector2(x + 0.5f - 64f, y + 0.5f - 64f);
                float r = 63f;
                float t = r * thickness;
                float d = Mathf.Abs(p.magnitude - (r - t * 0.5f)) - t * 0.5f;
                return new Color(1f, 1f, 1f, Cov(d));
            }));
        }

        /// <summary>Panel semitransparente con esquinas biseladas (arriba-izq/abajo-der) y borde fino luminoso.</summary>
        public static Sprite Panel(Color fill, Color border, bool mirror = false, float cut = 9f, float borderPx = 1.5f)
        {
            string key = $"panel{ColorUtility.ToHtmlStringRGBA(fill)}{ColorUtility.ToHtmlStringRGBA(border)}{mirror}{cut}{borderPx}";
            return Get(key, () =>
            {
                int border9 = Mathf.CeilToInt(cut + borderPx) + 3;
                return Raster(64, 64, 100f, new Vector4(border9, border9, border9, border9), (x, y) =>
                {
                    float px = x + 0.5f - 32f;
                    float py = y + 0.5f - 32f;
                    if (mirror) px = -px;
                    float d = Mathf.Max(Mathf.Max(Mathf.Abs(px) - 32f, Mathf.Abs(py) - 32f),
                        Mathf.Max((-px + py - (64f - cut)) * 0.7071f, (px - py - (64f - cut)) * 0.7071f));
                    float outer = Cov(d);
                    float inner = Cov(d + borderPx);
                    Color c = Color.Lerp(border, fill, inner);
                    c.a = outer * Mathf.Lerp(border.a, fill.a, inner);
                    return c;
                });
            });
        }

        public static Sprite PanelDark => Panel(new Color(0.063f, 0.094f, 0.125f, 0.74f),
            new Color(PaintballPalette.Cyan.r, PaintballPalette.Cyan.g, PaintballPalette.Cyan.b, 0.55f));

        /// <summary>Hexágono con borde para habilidades/granadas.</summary>
        public static Sprite Hexagon(bool outlineOnly = false)
        {
            return Get(outlineOnly ? "hexo" : "hex", () => Raster(96, 96, 100f, Vector4.zero, (x, y) =>
            {
                Vector2 p = new Vector2(x + 0.5f - 48f, y + 0.5f - 48f);
                float d = HexDist(p, 44f);
                float outer = Cov(d);
                float inner = Cov(d + 2.5f);
                float a = outlineOnly ? outer * (1f - inner) : Mathf.Max(outer * (1f - inner), inner * 0.35f);
                return new Color(1f, 1f, 1f, a);
            }));
        }

        /// <summary>Segmento de arco (±halfAngle) en la parte superior, con degradado radial. Para indicadores de daño.</summary>
        public static Sprite DamageArc => Get("damagearc", () => Raster(256, 256, 100f, Vector4.zero, (x, y) =>
        {
            Vector2 p = new Vector2(x + 0.5f - 128f, y + 0.5f - 128f) / 128f;
            float r = p.magnitude;
            if (r < 0.001f) return Color.clear;
            float ang = Mathf.Abs(Mathf.Atan2(p.x, p.y)) * Mathf.Rad2Deg; // 0 = arriba
            float half = 24f;
            float angularFade = Mathf.Clamp01((half - ang) / 9f);
            float radial = Mathf.Clamp01((r - 0.70f) / 0.12f) * Mathf.Clamp01((1f - r) / 0.16f);
            float a = angularFade * radial;
            return new Color(1f, 1f, 1f, a);
        }));

        /// <summary>Vigneta roja de bordes para daño sin dirección conocida.</summary>
        public static Sprite EdgeVignette => Get("edgevignette", () => Raster(128, 128, 100f, Vector4.zero, (x, y) =>
        {
            Vector2 p = new Vector2((x + 0.5f - 64f) / 64f, (y + 0.5f - 64f) / 64f);
            float edge = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y));
            float a = Mathf.Clamp01((edge - 0.55f) / 0.45f);
            return new Color(1f, 1f, 1f, a * a);
        }));

        /// <summary>Textura de rejilla que se repite, para el fondo del minimapa.</summary>
        public static Texture2D GridTexture => GetTexture("grid", () =>
        {
            const int size = 64;
            var tex = NewTexture(size, size, TextureWrapMode.Repeat);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool line = x == 0 || y == 0;
                pixels[y * size + x] = line ? new Color(1f, 1f, 1f, 0.16f) : new Color(1f, 1f, 1f, 0f);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        });

        // ---------------------------------------------------------------- iconos

        private static readonly Vector2[] ShieldPoly =
        {
            new Vector2(-0.62f, 0.62f), new Vector2(0f, 0.8f), new Vector2(0.62f, 0.62f),
            new Vector2(0.56f, -0.1f), new Vector2(0f, -0.82f), new Vector2(-0.56f, -0.1f)
        };

        private static readonly Vector2[] BoltPoly =
        {
            new Vector2(0.15f, 0.9f), new Vector2(-0.5f, -0.1f), new Vector2(-0.05f, -0.1f),
            new Vector2(-0.2f, -0.9f), new Vector2(0.5f, 0.15f), new Vector2(0.05f, 0.15f)
        };

        private static readonly Vector2[] TrianglePoly =
        {
            new Vector2(0f, 0.8f), new Vector2(0.85f, -0.62f), new Vector2(-0.85f, -0.62f)
        };

        private static readonly Vector2[] ArrowPoly =
        {
            new Vector2(0f, 0.85f), new Vector2(0.62f, -0.7f), new Vector2(0f, -0.3f), new Vector2(-0.62f, -0.7f)
        };

        private static readonly Vector2[] GripPoly =
        {
            new Vector2(-0.35f, -0.05f), new Vector2(-0.12f, -0.05f), new Vector2(-0.2f, -0.5f), new Vector2(-0.45f, -0.5f)
        };

        private static Vector2[] _star;

        private static Vector2[] StarPoly
        {
            get
            {
                if (_star != null) return _star;
                _star = new Vector2[10];
                for (int i = 0; i < 10; i++)
                {
                    float r = i % 2 == 0 ? 0.88f : 0.38f;
                    float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                    _star[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                }
                return _star;
            }
        }

        public static Sprite GetIcon(Icon icon)
        {
            return Get("icon" + icon, () => Raster(IconSize, IconSize, 100f, Vector4.zero, (x, y) =>
            {
                Vector2 p = new Vector2((x + 0.5f) / (IconSize * 0.5f) - 1f, (y + 0.5f) / (IconSize * 0.5f) - 1f);
                float d = IconSdf(icon, p) * (IconSize * 0.5f);
                return new Color(1f, 1f, 1f, Cov(d));
            }));
        }

        private static float IconSdf(Icon icon, Vector2 p)
        {
            switch (icon)
            {
                case Icon.Grenade: return GrenadeSdf(p);

                case Icon.GrenadePack:
                {
                    Vector2 q = (p - new Vector2(-0.12f, -0.12f)) / 0.78f;
                    float g = GrenadeSdf(q) * 0.78f;
                    float plus = Min(Seg(p, new Vector2(0.3f, 0.58f), new Vector2(0.84f, 0.58f), 0.08f),
                        Seg(p, new Vector2(0.57f, 0.31f), new Vector2(0.57f, 0.85f), 0.08f));
                    return Min(g, plus);
                }

                case Icon.Dash:
                    return Min(Min(Seg(p, new Vector2(-0.66f, 0.5f), new Vector2(-0.16f, 0f), 0.11f),
                            Seg(p, new Vector2(-0.16f, 0f), new Vector2(-0.66f, -0.5f), 0.11f)),
                        Min(Seg(p, new Vector2(-0.06f, 0.5f), new Vector2(0.44f, 0f), 0.11f),
                            Seg(p, new Vector2(0.44f, 0f), new Vector2(-0.06f, -0.5f), 0.11f)));

                case Icon.Infinity:
                    return Min(Mathf.Abs(Circ(p, new Vector2(-0.34f, 0f), 0.3f)) - 0.1f,
                        Mathf.Abs(Circ(p, new Vector2(0.34f, 0f), 0.3f)) - 0.1f);

                case Icon.Shield:
                {
                    float outer = Poly(p, ShieldPoly);
                    float ring = Mathf.Abs(outer + 0.09f) - 0.09f;
                    return Min(ring, outer + 0.36f);
                }

                case Icon.Health:
                case Icon.Plus:
                    return Min(Box(p, Vector2.zero, new Vector2(0.64f, 0.2f), 0.05f),
                        Box(p, Vector2.zero, new Vector2(0.2f, 0.64f), 0.05f));

                case Icon.Rifle:
                {
                    float d = Box(p, new Vector2(-0.05f, 0.05f), new Vector2(0.55f, 0.14f), 0.05f);
                    d = Min(d, Seg(p, new Vector2(0.45f, 0.08f), new Vector2(0.92f, 0.08f), 0.06f));
                    d = Min(d, Circ(p, new Vector2(-0.2f, 0.34f), 0.2f));
                    d = Min(d, Box(p, new Vector2(-0.2f, 0.2f), new Vector2(0.07f, 0.08f), 0f));
                    d = Min(d, Poly(p, GripPoly));
                    d = Min(d, Box(p, new Vector2(-0.7f, 0f), new Vector2(0.14f, 0.1f), 0.03f));
                    return d;
                }

                case Icon.Target:
                {
                    float d = Mathf.Abs(p.magnitude - 0.5f) - 0.07f;
                    d = Min(d, p.magnitude - 0.14f);
                    d = Min(d, Seg(p, new Vector2(0f, 0.68f), new Vector2(0f, 0.95f), 0.06f));
                    d = Min(d, Seg(p, new Vector2(0f, -0.68f), new Vector2(0f, -0.95f), 0.06f));
                    d = Min(d, Seg(p, new Vector2(0.68f, 0f), new Vector2(0.95f, 0f), 0.06f));
                    d = Min(d, Seg(p, new Vector2(-0.68f, 0f), new Vector2(-0.95f, 0f), 0.06f));
                    return d;
                }

                case Icon.Hit:
                {
                    float d = Seg(p, new Vector2(0.3f, 0.3f), new Vector2(0.82f, 0.82f), 0.09f);
                    d = Min(d, Seg(p, new Vector2(-0.3f, 0.3f), new Vector2(-0.82f, 0.82f), 0.09f));
                    d = Min(d, Seg(p, new Vector2(0.3f, -0.3f), new Vector2(0.82f, -0.82f), 0.09f));
                    d = Min(d, Seg(p, new Vector2(-0.3f, -0.3f), new Vector2(-0.82f, -0.82f), 0.09f));
                    return d;
                }

                case Icon.Death:
                    return Min(Seg(p, new Vector2(-0.62f, -0.62f), new Vector2(0.62f, 0.62f), 0.13f),
                        Seg(p, new Vector2(-0.62f, 0.62f), new Vector2(0.62f, -0.62f), 0.13f));

                case Icon.Clock:
                {
                    float d = Mathf.Abs(p.magnitude - 0.68f) - 0.09f;
                    d = Min(d, Seg(p, Vector2.zero, new Vector2(0f, 0.42f), 0.07f));
                    d = Min(d, Seg(p, Vector2.zero, new Vector2(0.3f, -0.16f), 0.07f));
                    return d;
                }

                case Icon.Star: return Poly(p, StarPoly);

                case Icon.Warning:
                {
                    float tri = Poly(p, TrianglePoly);
                    float ring = Mathf.Abs(tri + 0.1f) - 0.1f;
                    float mark = Min(Box(p, new Vector2(0f, 0.08f), new Vector2(0.07f, 0.26f), 0.03f),
                        Circ(p, new Vector2(0f, -0.34f), 0.09f));
                    return Min(ring, mark);
                }

                case Icon.Reload:
                {
                    float r = p.magnitude;
                    float d = Mathf.Abs(r - 0.55f) - 0.1f;
                    float ang = Mathf.Atan2(p.y, p.x);
                    float delta = Mathf.Abs(Mathf.DeltaAngle(ang * Mathf.Rad2Deg, 35f)) * Mathf.Deg2Rad;
                    float wedge = (delta - 0.42f) * Mathf.Max(r, 0.2f);
                    d = Mathf.Max(d, -wedge);
                    Vector2 tip = new Vector2(Mathf.Cos(0.61f), Mathf.Sin(0.61f)) * 0.55f;
                    Vector2[] head =
                    {
                        tip + new Vector2(0.3f, 0.12f), tip + new Vector2(-0.12f, 0.3f), tip + new Vector2(-0.08f, -0.26f)
                    };
                    return Min(d, Poly(p, head));
                }

                case Icon.Diamond: return (Mathf.Abs(p.x) + Mathf.Abs(p.y) - 0.82f) * 0.7071f;

                case Icon.Chevrons:
                    return Min(Min(Seg(p, new Vector2(-0.52f, -0.05f), new Vector2(0f, 0.45f), 0.12f),
                            Seg(p, new Vector2(0f, 0.45f), new Vector2(0.52f, -0.05f), 0.12f)),
                        Min(Seg(p, new Vector2(-0.52f, -0.55f), new Vector2(0f, -0.05f), 0.12f),
                            Seg(p, new Vector2(0f, -0.05f), new Vector2(0.52f, -0.55f), 0.12f)));

                case Icon.Triangle: return Poly(p, TrianglePoly);
                case Icon.PlayerArrow: return Poly(p, ArrowPoly);
                case Icon.Bolt: return Poly(p, BoltPoly);
            }
            return 1f;
        }

        private static float GrenadeSdf(Vector2 p)
        {
            float d = Circ(p, new Vector2(0f, -0.14f), 0.52f);
            d = Mathf.Max(d, -Box(p, new Vector2(0f, -0.08f), new Vector2(0.8f, 0.035f), 0f));
            d = Mathf.Max(d, -Box(p, new Vector2(0f, -0.3f), new Vector2(0.8f, 0.035f), 0f));
            d = Min(d, Box(p, new Vector2(0f, 0.42f), new Vector2(0.17f, 0.12f), 0.03f));
            d = Min(d, Seg(p, new Vector2(0.05f, 0.64f), new Vector2(0.52f, 0.42f), 0.07f));
            d = Min(d, Mathf.Abs(Circ(p, new Vector2(-0.38f, 0.52f), 0.17f)) - 0.05f);
            return d;
        }

        // ---------------------------------------------------------------- SDF helpers

        private static float Min(float a, float b) => a < b ? a : b;
        private static float Cov(float d) => Mathf.Clamp01(0.5f - d);
        private static float Circ(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        private static float Box(Vector2 p, Vector2 c, Vector2 half, float round)
        {
            float qx = Mathf.Abs(p.x - c.x) - half.x + round;
            float qy = Mathf.Abs(p.y - c.y) - half.y + round;
            return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - round;
        }

        private static float RoundBox(Vector2 p, Vector2 half, float radius) => Box(p, Vector2.zero, half, radius);

        private static float Seg(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - r;
        }

        private static float Poly(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i];
                Vector2 w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y;
                bool c2 = p.y < v[j].y;
                bool c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }

        private static float HexDist(Vector2 p, float r)
        {
            Vector2 k = new Vector2(-0.866025404f, 0.5f);
            float kz = 0.577350269f;
            p = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
            p -= 2f * Mathf.Min(Vector2.Dot(k, p), 0f) * k;
            p -= new Vector2(Mathf.Clamp(p.x, -kz * r, kz * r), r);
            return p.magnitude * Mathf.Sign(p.y);
        }

        // ---------------------------------------------------------------- infraestructura

        private static readonly Dictionary<string, Texture2D> TextureCache = new Dictionary<string, Texture2D>();

        private static Sprite Get(string key, Func<Sprite> factory)
        {
            if (Cache.TryGetValue(key, out Sprite sprite) && sprite != null) return sprite;
            sprite = factory();
            sprite.name = "PBHUD_" + key;
            Cache[key] = sprite;
            return sprite;
        }

        private static Texture2D GetTexture(string key, Func<Texture2D> factory)
        {
            if (TextureCache.TryGetValue(key, out Texture2D tex) && tex != null) return tex;
            tex = factory();
            tex.name = "PBHUD_" + key;
            TextureCache[key] = tex;
            return tex;
        }

        private static Texture2D NewTexture(int w, int h, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = wrap,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        private static Sprite Raster(int w, int h, float ppu, Vector4 border, Func<int, int, Color> pixel)
        {
            Texture2D tex = NewTexture(w, h);
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                pixels[y * w + x] = pixel(x, y);
            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, border);
        }
    }
}
