using UnityEngine;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>
    /// Paleta oficial del HUD de Paintball Royale - Rediseño visual profesional.
    /// Inspirada en shooters competitivos modernos con identidad tecnológica futurista.
    /// </summary>
    public static class PaintballPalette
    {
        // === COLORES PRINCIPALES ===
        public static readonly Color Cyan = Hex("00E5FF");        // Color tecnológico principal
        public static readonly Color CyanDim = Hex("00B8CC");     // Cian atenuado para fondos
        public static readonly Color CyanGlow = Hex("40F0FF");    // Cian brillante para émbolos
        
        public static readonly Color White = Color.white;          // Lectura principal
        public static readonly Color WhiteSoft = new Color(1f, 1f, 1f, 0.85f); // Texto secundario
        public static readonly Color WhiteMuted = new Color(1f, 1f, 1f, 0.55f); // Texto terciario
        
        public static readonly Color NavyBlack = Hex("101820");    // Fondo de paneles principal
        public static readonly Color NavyBlackDeep = Hex("080C12"); // Fondo más profundo
        public static readonly Color NavyBlackElevated = Hex("151E2A"); // Paneles elevados
        
        public static readonly Color Metal = Hex("39434D");        // Bordes metálicos, separadores
        public static readonly Color MetalLight = Hex("4A5563");   // Metal iluminado
        public static readonly Color MetalDark = Hex("2A3139");    // Metal oscuro
        
        public static readonly Color Garnet = Hex("6A1B2F");       // Identidad Paintball (vinotinto)
        public static readonly Color GarnetGlow = Hex("8B2A42");   // Vinotinto brillante
        public static readonly Color GarnetDark = Hex("45121F");   // Vinotinto oscuro

        // Pink para compatibilidad con CrosshairColors
        public static readonly Color Pink = Hex("FF3D9A");         // Rosa para opciones de mira
        
        // === COLORES FUNCIONALES ===
        public static readonly Color Warning = Hex("FF8C32");      // Naranja: advertencias, granadas
        public static readonly Color WarningGlow = Hex("FFA850");  // Naranja brillante
        public static readonly Color WarningDim = Hex("CC6F28");   // Naranja atenuado
        
        public static readonly Color Shield = Hex("40E0A0");       // Verde: escudo, salud, power-ups positivos
        public static readonly Color ShieldGlow = Hex("60F0C0");   // Verde brillante
        public static readonly Color ShieldDim = Hex("32B880");    // Verde atenuado
        
        public static readonly Color Danger = Hex("FF4141");       // Rojo: peligro, daño, sin munición
        public static readonly Color DangerGlow = Hex("FF6868");   // Rojo brillante
        public static readonly Color DangerDim = Hex("CC3333");    // Rojo atenuado
        
        // === COLORES DE EQUIPO ===
        public static readonly Color TeamBlue = Hex("2E8BFF");     // Equipo azul
        public static readonly Color TeamBlueGlow = Hex("5AB0FF"); // Equipo azul brillante
        public static readonly Color TeamRed = Hex("FF3E3E");      // Equipo rojo
        public static readonly Color TeamRedGlow = Hex("FF6E6E");  // Equipo rojo brillante
        
        // === TEXTOS ===
        public static readonly Color TextPrimary = Hex("FFFFFF");   // Texto principal
        public static readonly Color TextSecondary = Hex("B8C8D8"); // Texto secundario
        public static readonly Color TextMuted = Hex("8898A8");     // Texto atenuado
        public static readonly Color TextDisabled = Hex("586878");  // Texto deshabilitado
        
        // === PANEL ALPHAS ===
        public static readonly float PanelAlphaBase = 0.92f;       // Opacidad base paneles
        public static readonly float PanelAlphaOverlay = 0.85f;    // Opacidad overlays
        public static readonly float BorderAlpha = 0.65f;          // Opacidad bordes
        public static readonly float BorderAlphaSubtle = 0.35f;    // Opacidad bordes sutiles
        public static readonly float AccentAlpha = 0.8f;           // Opacidad acentos
        
        // === GRADIENTES PREDEFINIDOS ===
        public static readonly Gradient GradientCyanToWhite = CreateGradient(
            new GradientColorKey(Cyan, 0f), 
            new GradientColorKey(White, 1f)
        );
        
        public static readonly Gradient GradientShieldToCyan = CreateGradient(
            new GradientColorKey(Shield, 0f), 
            new GradientColorKey(Cyan, 1f)
        );
        
        public static readonly Gradient GradientWarningToDanger = CreateGradient(
            new GradientColorKey(Warning, 0f), 
            new GradientColorKey(Danger, 1f)
        );
        
        public static readonly Gradient GradientPanelVertical = CreateGradient(
            new GradientColorKey(NavyBlack, 0f),
            new GradientColorKey(NavyBlackElevated, 0.5f),
            new GradientColorKey(NavyBlack, 1f)
        );
        
        public static readonly Gradient GradientDamageVignette = CreateGradient(
            new GradientColorKey(new Color(Danger.r, Danger.g, Danger.b, 0f), 0f),
            new GradientColorKey(new Color(Danger.r, Danger.g, Danger.b, 0.45f), 1f)
        );

        // === UTILIDADES ===
        public static Color Hex(string value)
        {
            return ColorUtility.TryParseHtmlString("#" + value, out Color color) ? color : Color.magenta;
        }
        
        public static Color WithAlpha(this Color color, float alpha) 
            => new Color(color.r, color.g, color.b, alpha);
        
        public static Color LerpAlpha(Color a, Color b, float t) 
            => new Color(Mathf.Lerp(a.r, b.r, t), Mathf.Lerp(a.g, b.g, t), Mathf.Lerp(a.b, b.b, t), Mathf.Lerp(a.a, b.a, t));
        
        private static Gradient CreateGradient(params GradientColorKey[] keys)
        {
            var g = new Gradient();
            g.colorKeys = keys;
            g.alphaKeys = new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) };
            return g;
        }
    }
}
