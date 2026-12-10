using System;
using Skyfall.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>
    /// Men� de ajustes del HUD (F10): mira, escalas, minimapa y visibilidad de paneles. Todos los
    /// controles escriben en <see cref="PaintballHUDSettings"/>, que persiste en PlayerPrefs y
    /// notifica al controlador. El panel bloquea la entrada de juego mientras est� abierto.
    /// Redise�o visual AAA: panel modal, sliders estilizados, toggles, botones, swatch de color.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballSettingsUI : MonoBehaviour
    {
        public RectTransform Root { get; private set; }
        public bool IsOpen { get; private set; }

        private PaintballHUDController _hud;

        private CanvasGroup _group;
        private RectTransform _panel;
        private float _show;
        private bool _refreshing;

        private Slider _sizeSlider, _thicknessSlider, _gapSlider, _opacitySlider, _crosshairScaleSlider;
        private Slider _hudScaleSlider, _elementScaleSlider, _minimapZoomSlider;
        private TextMeshProUGUI _sizeValue, _thicknessValue, _gapValue, _opacityValue, _crosshairScaleValue;
        private TextMeshProUGUI _hudScaleValue, _elementScaleValue, _minimapZoomValue;
        private Toggle _dotToggle, _rotateToggle;
        private readonly Toggle[] _visibilityToggles = new Toggle[6];
        private Button _colorButton;
        private TextMeshProUGUI _colorLabel;
        private Image _colorSwatch;

        private static readonly string[] VisibilityLabels =
        {
            "MARCADOR", "MINIMAPA", "AVISOS", "DA�O", "MEJORAS", "GRANADAS"
        };

        public static PaintballSettingsUI Build(Transform parent)
        {
            RectTransform root = PaintballUI.NewRect("Settings", parent);
            PaintballUI.Stretch(root);

            var ui = root.gameObject.AddComponent<PaintballSettingsUI>();
            ui.Root = root;
            ui.Construct();
            root.gameObject.SetActive(false);
            return ui;
        }

        private void Construct()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;

            Image backdrop = PaintballUI.NewImage("Backdrop", Root, PaintballArt.WhitePixel,
                PaintballPalette.NavyBlackDeep.WithAlpha(0.88f));
            PaintballUI.Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = true;

            _panel = PaintballUI.NewRect("Panel", Root);
            _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 0.5f);
            _panel.pivot = new Vector2(0.5f, 0.5f);
            _panel.anchoredPosition = Vector2.zero;
            _panel.sizeDelta = new Vector2(860f, 720f);

            Image panel = PaintballUI.NewImage("PanelBg", _panel, PaintballArt.Panel(
                PaintballPalette.NavyBlack.WithAlpha(PaintballPalette.PanelAlphaBase),
                PaintballPalette.Cyan.WithAlpha(PaintballPalette.BorderAlpha)), Color.white, true);
            PaintballUI.Stretch(panel.rectTransform);

            Image stripe = PaintballUI.NewImage("Stripe", _panel, PaintballArt.WhitePixel, PaintballPalette.CyanGlow);
            PaintballUI.Place(stripe.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(860f, 4f));

            TextMeshProUGUI title = PaintballUI.NewLabel("Title", _panel, "AJUSTES DEL HUD", 32,
                PaintballPalette.TextPrimary, TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(32f, -24f), new Vector2(500f, 40f));

            TextMeshProUGUI hint = PaintballUI.NewLabel("Hint", _panel, "[F10] CERRAR � [ESC] CERRAR", 12,
                PaintballPalette.TextMuted, TextAlignmentOptions.Right, FontStyles.Bold);
            PaintballUI.Place(hint.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-88f, -34f), new Vector2(300f, 20f));

            Button close = PaintballUI.NewButton(_panel, "Close", "?", PaintballPalette.Danger,
                new Vector2(44f, 40f), Close, 22f);
            PaintballUI.Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -22f), new Vector2(44f, 40f));

            // ---------------- columna izquierda: mira
            RectTransform left = PaintballUI.NewRect("CrosshairColumn", _panel);
            PaintballUI.Place(left, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(32f, -92f), new Vector2(380f, 520f));

            AddSection(left, "MIRA", 0f);

            _sizeSlider = AddSlider(left, "Tama�o", 4f, 30f, PaintballHUDSettings.CrosshairSize,
                PaintballPalette.Cyan, 30f, v => PaintballHUDSettings.CrosshairSize = v, out _sizeValue, "0.0");
            _thicknessSlider = AddSlider(left, "Grosor", 1f, 8f, PaintballHUDSettings.CrosshairThickness,
                PaintballPalette.Cyan, 98f, v => PaintballHUDSettings.CrosshairThickness = v,
                out _thicknessValue, "0.0");
            _gapSlider = AddSlider(left, "Separaci�n", 0f, 30f, PaintballHUDSettings.CrosshairGap,
                PaintballPalette.Cyan, 166f, v => PaintballHUDSettings.CrosshairGap = v, out _gapValue, "0.0");
            _opacitySlider = AddSlider(left, "Opacidad", 0.2f, 1f, PaintballHUDSettings.CrosshairOpacity,
                PaintballPalette.Cyan, 234f, v => PaintballHUDSettings.CrosshairOpacity = v,
                out _opacityValue, "0%");
            _crosshairScaleSlider = AddSlider(left, "Escala", 0.5f, 2f, PaintballHUDSettings.CrosshairScale,
                PaintballPalette.Cyan, 302f, v => PaintballHUDSettings.CrosshairScale = v,
                out _crosshairScaleValue, "0.00");

            RectTransform colorRow = AddRow(left, "Color", out TextMeshProUGUI colorValue, 370f, 70f);
            colorValue.text = PaintballHUDSettings.CrosshairColorNames[PaintballHUDSettings.CrosshairColorIndex];
            _colorSwatch = PaintballUI.NewImage("Swatch", colorRow, PaintballArt.Circle,
                PaintballHUDSettings.CrosshairColor);
            PaintballUI.Place(_colorSwatch.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-120f, 0f), new Vector2(18f, 18f));
            _colorButton = PaintballUI.NewButton(colorRow, "CycleColor", "CAMBIAR",
                PaintballHUDSettings.CrosshairColor, new Vector2(108f, 32f), CycleColor, 15f);
            PaintballUI.Place((RectTransform)_colorButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(0f, -30f), new Vector2(108f, 32f));
            _colorLabel = _colorButton.GetComponentInChildren<TextMeshProUGUI>();

            RectTransform dotRow = AddRow(left, "Punto central", out _, 478f, 36f);
            _dotToggle = PaintballUI.NewToggle(dotRow, "DotToggle", PaintballHUDSettings.CrosshairDot,
                PaintballPalette.Cyan, v => PaintballHUDSettings.CrosshairDot = v);
            PaintballUI.Place((RectTransform)_dotToggle.transform, new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), Vector2.zero, new Vector2(54f, 28f));

            // ---------------- columna derecha: interfaz
            RectTransform right = PaintballUI.NewRect("HudColumn", _panel);
            PaintballUI.Place(right, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-32f, -92f), new Vector2(380f, 520f));

            AddSection(right, "INTERFAZ", 0f);

            _hudScaleSlider = AddSlider(right, "Escala general", 0.8f, 1.25f, PaintballHUDSettings.HudScale,
                PaintballPalette.Shield, 30f, v => PaintballHUDSettings.HudScale = v, out _hudScaleValue, "0.00");
            _elementScaleSlider = AddSlider(right, "Escala de paneles", 0.7f, 1.3f,
                PaintballHUDSettings.ElementScale, PaintballPalette.Shield, 98f,
                v => PaintballHUDSettings.ElementScale = v, out _elementScaleValue, "0.00");
            _minimapZoomSlider = AddSlider(right, "Zoom minimapa", 20f, 90f,
                PaintballHUDSettings.MinimapZoom, PaintballPalette.Shield, 166f,
                v => PaintballHUDSettings.MinimapZoom = v, out _minimapZoomValue, "0");

            RectTransform rotateRow = AddRow(right, "Minimapa giratorio", out _, 234f, 36f);
            _rotateToggle = PaintballUI.NewToggle(rotateRow, "RotateToggle", PaintballHUDSettings.MinimapRotates,
                PaintballPalette.Shield, v => PaintballHUDSettings.MinimapRotates = v);
            PaintballUI.Place((RectTransform)_rotateToggle.transform, new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), Vector2.zero, new Vector2(54f, 28f));

            RectTransform toggles = PaintballUI.NewRect("Visibility", right);
            PaintballUI.Place(toggles, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, -278f), new Vector2(380f, 230f));

            for (int i = 0; i < _visibilityToggles.Length; i++)
            {
                RectTransform row = PaintballUI.NewRect("Visibility" + i, toggles);
                PaintballUI.Place(row, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(0f, -i * 36f), new Vector2(380f, 32f));

                TextMeshProUGUI label = PaintballUI.NewLabel("Label", row, VisibilityLabels[i], 14,
                    PaintballPalette.TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
                PaintballUI.Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    Vector2.zero, new Vector2(280f, 20f));

                int index = i;
                _visibilityToggles[i] = PaintballUI.NewToggle(row, "Toggle",
                    VisibilityValue(index), PaintballPalette.Cyan, v => SetVisibility(index, v));
                PaintballUI.Place((RectTransform)_visibilityToggles[i].transform, new Vector2(1f, 0.5f),
                    new Vector2(1f, 0.5f), Vector2.zero, new Vector2(54f, 28f));
            }

            Button reset = PaintballUI.NewButton(_panel, "Reset", "RESTABLECER", PaintballPalette.Warning,
                new Vector2(190f, 44f), () => PaintballHUDSettings.ResetToDefaults(), 18f);
            PaintballUI.Place((RectTransform)reset.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-110f, 28f), new Vector2(190f, 44f));

            Button done = PaintballUI.NewButton(_panel, "Done", "LISTO", PaintballPalette.Cyan,
                new Vector2(190f, 44f), Close, 18f);
            PaintballUI.Place((RectTransform)done.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(110f, 28f), new Vector2(190f, 44f));

            PaintballHUDSettings.Changed += RefreshValues;
        }

        private void OnDestroy()
        {
            PaintballHUDSettings.Changed -= RefreshValues;
        }

        private static void AddSection(Transform parent, string title, float y)
        {
            TextMeshProUGUI label = PaintballUI.NewLabel("Section", parent, title, 15,
                PaintballPalette.CyanGlow, TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, y), new Vector2(340f, 20f));
        }

        private static RectTransform AddRow(Transform parent, string label, out TextMeshProUGUI value,
            float top, float height = 34f)
        {
            RectTransform row = PaintballUI.NewRect("Row", parent);
            PaintballUI.Place(row, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, -top), new Vector2(380f, height));

            TextMeshProUGUI text = PaintballUI.NewLabel("Label", row, label, 14,
                PaintballPalette.TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(text.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(240f, 20f));

            value = PaintballUI.NewLabel("Value", row, string.Empty, 13, PaintballPalette.TextPrimary,
                TextAlignmentOptions.Right, FontStyles.Bold);
            PaintballUI.Place(value.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-64f, 0f), new Vector2(90f, 20f));
            return row;
        }

        private static Slider AddSlider(Transform parent, string label, float min, float max, float value,
            Color accent, float top, Action<float> onChanged, out TextMeshProUGUI valueLabel,
            string format)
        {
            RectTransform row = PaintballUI.NewRect("Row_" + label, parent);
            PaintballUI.Place(row, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, -top), new Vector2(380f, 58f));

            TextMeshProUGUI text = PaintballUI.NewLabel("Label", row, label, 14,
                PaintballPalette.TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(text.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(240f, 20f));

            valueLabel = PaintballUI.NewLabel("Value", row, Format(value, min, max, format), 13, PaintballPalette.TextPrimary,
                TextAlignmentOptions.Right, FontStyles.Bold);
            PaintballUI.Place(valueLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                Vector2.zero, new Vector2(90f, 20f));

            // Capturar valueLabel en una variable local para evitar CS1628
            var valueLabelRef = valueLabel;

            Slider slider = PaintballUI.NewSlider(row, "Slider", min, max, value, accent,
                new Vector2(380f, 22f), v =>
                {
                    onChanged?.Invoke(v);
                    valueLabelRef.text = Format(v, min, max, format);
                });
            PaintballUI.Place((RectTransform)slider.transform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 8f), new Vector2(380f, 22f));
            return slider;
        }

        private static string Format(float value, float min, float max, string format)
        {
            if (format == "0%") return Mathf.RoundToInt(value * 100f) + "%";
            if (format == "0") return Mathf.RoundToInt(value).ToString();
            return value.ToString(format);
        }

        private static bool VisibilityValue(int index)
        {
            switch (index)
            {
                case 0: return PaintballHUDSettings.ShowScoreboard;
                case 1: return PaintballHUDSettings.ShowMinimap;
                case 2: return PaintballHUDSettings.ShowNotifications;
                case 3: return PaintballHUDSettings.ShowDamageIndicators;
                case 4: return PaintballHUDSettings.ShowPowerUps;
                default: return PaintballHUDSettings.ShowGrenadePanel;
            }
        }

        private static void SetVisibility(int index, bool value)
        {
            switch (index)
            {
                case 0: PaintballHUDSettings.ShowScoreboard = value; break;
                case 1: PaintballHUDSettings.ShowMinimap = value; break;
                case 2: PaintballHUDSettings.ShowNotifications = value; break;
                case 3: PaintballHUDSettings.ShowDamageIndicators = value; break;
                case 4: PaintballHUDSettings.ShowPowerUps = value; break;
                default: PaintballHUDSettings.ShowGrenadePanel = value; break;
            }
        }

        public void Bind(PaintballHUDController hud) => _hud = hud;
        public void Unbind() => _hud = null;

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            Root.gameObject.SetActive(true);
            _show = 0f;
            _group.alpha = 0f;
            _group.blocksRaycasts = true;
            _group.interactable = true;
            RefreshValues();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _group.blocksRaycasts = false;
            _group.interactable = false;
            Root.gameObject.SetActive(false);

            bool results = _hud != null && _hud.Results != null && _hud.Results.IsShowing;
            if (!results)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void CycleColor()
        {
            int next = (PaintballHUDSettings.CrosshairColorIndex + 1) %
                       PaintballHUDSettings.CrosshairColors.Length;
            PaintballHUDSettings.CrosshairColorIndex = next;
            RefreshValues();
        }

        private void RefreshValues()
        {
            if (_panel == null) return;
            _refreshing = true;

            _sizeSlider.SetValueWithoutNotify(PaintballHUDSettings.CrosshairSize);
            _thicknessSlider.SetValueWithoutNotify(PaintballHUDSettings.CrosshairThickness);
            _gapSlider.SetValueWithoutNotify(PaintballHUDSettings.CrosshairGap);
            _opacitySlider.SetValueWithoutNotify(PaintballHUDSettings.CrosshairOpacity);
            _crosshairScaleSlider.SetValueWithoutNotify(PaintballHUDSettings.CrosshairScale);
            _hudScaleSlider.SetValueWithoutNotify(PaintballHUDSettings.HudScale);
            _elementScaleSlider.SetValueWithoutNotify(PaintballHUDSettings.ElementScale);
            _minimapZoomSlider.SetValueWithoutNotify(PaintballHUDSettings.MinimapZoom);

            _sizeValue.text = PaintballHUDSettings.CrosshairSize.ToString("0.0");
            _thicknessValue.text = PaintballHUDSettings.CrosshairThickness.ToString("0.0");
            _gapValue.text = PaintballHUDSettings.CrosshairGap.ToString("0.0");
            _opacityValue.text = Mathf.RoundToInt(PaintballHUDSettings.CrosshairOpacity * 100f) + "%";
            _crosshairScaleValue.text = PaintballHUDSettings.CrosshairScale.ToString("0.00");
            _hudScaleValue.text = PaintballHUDSettings.HudScale.ToString("0.00");
            _elementScaleValue.text = PaintballHUDSettings.ElementScale.ToString("0.00");
            _minimapZoomValue.text = Mathf.RoundToInt(PaintballHUDSettings.MinimapZoom).ToString();

            _dotToggle.SetIsOnWithoutNotify(PaintballHUDSettings.CrosshairDot);
            _rotateToggle.SetIsOnWithoutNotify(PaintballHUDSettings.MinimapRotates);
            for (int i = 0; i < _visibilityToggles.Length; i++)
                _visibilityToggles[i].SetIsOnWithoutNotify(VisibilityValue(i));

            Color color = PaintballHUDSettings.CrosshairColor;
            _colorSwatch.color = color;
            _colorLabel.text = PaintballHUDSettings.CrosshairColorNames[PaintballHUDSettings.CrosshairColorIndex];
            _colorLabel.color = color;
            _colorButton.targetGraphic.color = color.WithAlpha(0.25f);

            _refreshing = false;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.f10Key.wasPressedThisFrame)
                {
                    if (IsOpen) Close();
                    else if (!PaintballHUDController.ModalOpen)
                        Open();
                }
                else if (IsOpen && keyboard.escapeKey.wasPressedThisFrame)
                {
                    Close();
                }
            }

            if (!IsOpen) return;
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            _show = Mathf.Min(1f, _show + dt / 0.18f);
            _group.alpha = _show;
            _panel.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, PaintballUI.EaseOutBack(_show));
        }
    }
}
