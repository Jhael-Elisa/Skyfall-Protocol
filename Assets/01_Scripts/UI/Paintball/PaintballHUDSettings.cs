using System;
using Skyfall.Core;
using UnityEngine;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>
    /// Preferencias del HUD de Paintball. Sigue el patrón de <see cref="GameSettings"/> (PlayerPrefs) y reutiliza
    /// <see cref="GameSettings.UIScale"/> como escala general del HUD para que menú y partida compartan el valor.
    /// </summary>
    public static class PaintballHUDSettings
    {
        private const string Prefix = "Skyfall.PaintballHUD.";

        public static event Action Changed;

        public static readonly Color[] CrosshairColors =
        {
            PaintballPalette.Cyan, Color.white, PaintballPalette.Shield,
            PaintballPalette.Warning, PaintballPalette.Pink, PaintballPalette.Danger
        };

        public static readonly string[] CrosshairColorNames = { "CYAN", "WHITE", "GREEN", "ORANGE", "PINK", "RED" };

        // Valores predeterminados
        public const float DefaultCrosshairSize = 16f;
        public const float DefaultCrosshairThickness = 3.2f;
        public const float DefaultCrosshairGap = 7f;
        public const int DefaultCrosshairColor = 0;
        public const float DefaultCrosshairOpacity = 0.95f;
        public const float DefaultCrosshairScale = 1f;
        public const float DefaultElementScale = 1f;
        public const float DefaultMinimapZoom = 32f;

        public static float HudScale
        {
            get => GameSettings.UIScale;
            set { GameSettings.UIScale = value; Notify(); }
        }

        public static float ElementScale
        {
            get => PlayerPrefs.GetFloat(Prefix + "ElementScale", DefaultElementScale);
            set { PlayerPrefs.SetFloat(Prefix + "ElementScale", Mathf.Clamp(value, 0.7f, 1.3f)); Notify(); }
        }

        public static float CrosshairSize
        {
            get => PlayerPrefs.GetFloat(Prefix + "CrosshairSize", DefaultCrosshairSize);
            set { PlayerPrefs.SetFloat(Prefix + "CrosshairSize", Mathf.Clamp(value, 4f, 30f)); Notify(); }
        }

        public static float CrosshairThickness
        {
            get => PlayerPrefs.GetFloat(Prefix + "CrosshairThickness", DefaultCrosshairThickness);
            set { PlayerPrefs.SetFloat(Prefix + "CrosshairThickness", Mathf.Clamp(value, 1f, 8f)); Notify(); }
        }

        public static float CrosshairGap
        {
            get => PlayerPrefs.GetFloat(Prefix + "CrosshairGap", DefaultCrosshairGap);
            set { PlayerPrefs.SetFloat(Prefix + "CrosshairGap", Mathf.Clamp(value, 0f, 30f)); Notify(); }
        }

        public static int CrosshairColorIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "CrosshairColor", DefaultCrosshairColor), 0, CrosshairColors.Length - 1);
            set { PlayerPrefs.SetInt(Prefix + "CrosshairColor", Mathf.Clamp(value, 0, CrosshairColors.Length - 1)); Notify(); }
        }

        public static Color CrosshairColor => CrosshairColors[CrosshairColorIndex];

        public static float CrosshairOpacity
        {
            get => PlayerPrefs.GetFloat(Prefix + "CrosshairOpacity", DefaultCrosshairOpacity);
            set { PlayerPrefs.SetFloat(Prefix + "CrosshairOpacity", Mathf.Clamp(value, 0.2f, 1f)); Notify(); }
        }

        public static float CrosshairScale
        {
            get => PlayerPrefs.GetFloat(Prefix + "CrosshairScale", DefaultCrosshairScale);
            set { PlayerPrefs.SetFloat(Prefix + "CrosshairScale", Mathf.Clamp(value, 0.5f, 2f)); Notify(); }
        }

        public static bool CrosshairDot
        {
            get => GetBool("CrosshairDot", true);
            set { SetBool("CrosshairDot", value); Notify(); }
        }

        public static bool ShowMinimap
        {
            get => GetBool("ShowMinimap", true);
            set { SetBool("ShowMinimap", value); Notify(); }
        }

        public static float MinimapZoom
        {
            get => PlayerPrefs.GetFloat(Prefix + "MinimapZoom", DefaultMinimapZoom);
            set { PlayerPrefs.SetFloat(Prefix + "MinimapZoom", Mathf.Clamp(value, 20f, 90f)); Notify(); }
        }

        public static bool MinimapRotates
        {
            get => GetBool("MinimapRotates", true);
            set { SetBool("MinimapRotates", value); Notify(); }
        }

        public static bool ShowNotifications
        {
            get => GetBool("ShowNotifications", true);
            set { SetBool("ShowNotifications", value); Notify(); }
        }

        public static bool ShowDamageIndicators
        {
            get => GetBool("ShowDamageIndicators", true);
            set { SetBool("ShowDamageIndicators", value); Notify(); }
        }

        public static bool ShowPowerUps
        {
            get => GetBool("ShowPowerUps", true);
            set { SetBool("ShowPowerUps", value); Notify(); }
        }

        public static bool ShowGrenadePanel
        {
            get => GetBool("ShowGrenadePanel", true);
            set { SetBool("ShowGrenadePanel", value); Notify(); }
        }

        public static bool ShowScoreboard
        {
            get => GetBool("ShowScoreboard", true);
            set { SetBool("ShowScoreboard", value); Notify(); }
        }

        public static void ResetToDefaults()
        {
            GameSettings.UIScale = GameSettings.DefaultUIScale;
            string[] keys =
            {
                "ElementScale", "CrosshairSize", "CrosshairThickness", "CrosshairGap", "CrosshairColor",
                "CrosshairOpacity", "CrosshairScale", "CrosshairDot", "ShowMinimap", "MinimapZoom", "MinimapRotates",
                "ShowNotifications", "ShowDamageIndicators", "ShowPowerUps", "ShowGrenadePanel", "ShowScoreboard"
            };
            for (int i = 0; i < keys.Length; i++) PlayerPrefs.DeleteKey(Prefix + keys[i]);
            Save();
            Changed?.Invoke();
        }

        public static void Save() => PlayerPrefs.Save();

        private static bool GetBool(string key, bool fallback) => PlayerPrefs.GetInt(Prefix + key, fallback ? 1 : 0) == 1;
        private static void SetBool(string key, bool value) => PlayerPrefs.SetInt(Prefix + key, value ? 1 : 0);
        private static void Notify() => Changed?.Invoke();
    }
}
