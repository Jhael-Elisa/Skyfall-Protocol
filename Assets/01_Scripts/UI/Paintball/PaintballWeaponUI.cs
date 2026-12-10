using Skyfall.Paintball;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>
    /// Panel de arma (esquina inferior derecha): color de pintura activo, munición real del hopper,
    /// recarga en curso, munición infinita temporal y aviso de hopper vacío. No altera el arma.
    /// Rediseño visual AAA: números grandes, swatch de color, barra de recarga, estado infinito.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballWeaponUI : MonoBehaviour
    {
        public RectTransform Root { get; private set; }

        private PaintballHUDController _hud;
        private CanvasGroup _group;

        private Image _swatch, _accent, _ammoFill, _ammoTrail;
        private TextMeshProUGUI _colorName, _ammoText, _statusText, _reserveText;
        private RectTransform _ammoRow;
        private Image _infiniteIcon, _infiniteGlow;

        private int _lastAmmo = -1;
        private string _lastColor = string.Empty;
        private float _punch, _lowPulse;
        private bool _empty;

        public static PaintballWeaponUI Build(Transform parent)
        {
            RectTransform root = PaintballUI.NewRect("WeaponPanel", parent);
            root.anchorMin = root.anchorMax = new Vector2(1f, 0f);
            root.pivot = new Vector2(1f, 0f);
            root.anchoredPosition = new Vector2(-24f, 24f);
            root.sizeDelta = new Vector2(340f, 158f);

            var weapon = root.gameObject.AddComponent<PaintballWeaponUI>();
            weapon.Root = root;
            weapon.Construct();
            return weapon;
        }

        private void Construct()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;

            // Panel principal
            Image panel = PaintballUI.NewImage("Panel", Root, PaintballArt.Panel(
                PaintballPalette.NavyBlack.WithAlpha(PaintballPalette.PanelAlphaBase),
                PaintballPalette.Cyan.WithAlpha(PaintballPalette.BorderAlpha)), Color.white, true);
            PaintballUI.Stretch(panel.rectTransform);

            // Acento vertical con color de pintura
            _accent = PaintballUI.NewImage("Accent", Root, PaintballArt.WhitePixel, PaintballPalette.Cyan.WithAlpha(PaintballPalette.AccentAlpha));
            PaintballUI.Place(_accent.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                Vector2.zero, new Vector2(4f, 126f));

            // Swatch de color de pintura
            _swatch = PaintballUI.NewImage("Swatch", Root, PaintballArt.Circle, PaintballPalette.Cyan);
            PaintballUI.Place(_swatch.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -18f), new Vector2(26f, 26f));

            // Nombre del color
            _colorName = PaintballUI.NewLabel("ColorName", Root, "CIAN", 15, PaintballPalette.CyanGlow,
                TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(_colorName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(52f, -16f), new Vector2(150f, 26f));
            _colorName.overflowMode = TextOverflowModes.Ellipsis;

            // Texto de estado (parte superior derecha, fuera de la fila de municion)
            _statusText = PaintballUI.NewLabel("Status", Root, "LISTO", 11, PaintballPalette.TextMuted,
                TextAlignmentOptions.Right, FontStyles.Bold);
            PaintballUI.Place(_statusText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-18f, -18f), new Vector2(120f, 24f));
            _statusText.overflowMode = TextOverflowModes.Ellipsis;

            // Fila de municion
            _ammoRow = PaintballUI.NewRect("AmmoRow", Root);
            PaintballUI.Place(_ammoRow, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(18f, 18f), new Vector2(304f, 88f));

            // Municion principal (numero grande)
            _ammoText = PaintballUI.NewLabel("Ammo", _ammoRow, "0 / 0", 46, PaintballPalette.TextPrimary,
                TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(_ammoText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(240f, 56f));

            // Reserva / infinito
            _reserveText = PaintballUI.NewLabel("Reserve", _ammoRow, "", 13, PaintballPalette.TextSecondary,
                TextAlignmentOptions.Left);
            PaintballUI.Place(_reserveText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 20f), new Vector2(240f, 16f));

            // Icono infinito
            _infiniteIcon = PaintballUI.NewIcon("Infinite", _ammoRow, PaintballArt.Icon.Infinity,
                PaintballPalette.ShieldGlow, 32f);
            PaintballUI.Place(_infiniteIcon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(32f, 32f));
            _infiniteIcon.gameObject.SetActive(false);

            _infiniteGlow = PaintballUI.NewImage("InfiniteGlow", _ammoRow, PaintballArt.SoftCircle,
                PaintballPalette.Shield.WithAlpha(0.3f));
            PaintballUI.Place(_infiniteGlow.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(-4f, 4f), new Vector2(44f, 44f));
            _infiniteGlow.gameObject.SetActive(false);

            // Track de municion
            Image track = PaintballUI.NewImage("Track", _ammoRow, PaintballArt.Pill,
                new Color(1f, 1f, 1f, 0.08f), true);
            PaintballUI.Place(track.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 2f), new Vector2(304f, 12f));

            // Estela
            _ammoTrail = PaintballUI.NewImage("AmmoTrail", track.transform, PaintballArt.Pill,
                new Color(1f, 1f, 1f, 0.4f), true);
            PaintballUI.Stretch(_ammoTrail.rectTransform, 1f);
            _ammoTrail.type = Image.Type.Filled;
            _ammoTrail.fillMethod = Image.FillMethod.Horizontal;
            _ammoTrail.fillOrigin = (int)Image.OriginHorizontal.Left;

            // Fill principal
            _ammoFill = PaintballUI.NewImage("Fill", track.transform, PaintballArt.Pill,
                PaintballPalette.Cyan, true);
            PaintballUI.Stretch(_ammoFill.rectTransform, 1f);
            _ammoFill.type = Image.Type.Filled;
            _ammoFill.fillMethod = Image.FillMethod.Horizontal;
            _ammoFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        }

        public void Bind(PaintballHUDController hud)
        {
            if (_hud != null) Unbind();
            _hud = hud;
            if (_hud.Context != null && _hud.Context.Shooter != null)
                _hud.Context.Shooter.StateChanged += OnStateChanged;
            _lastAmmo = -1;
            _lastColor = string.Empty;
        }

        public void Unbind()
        {
            if (_hud == null) return;
            if (_hud.Context != null && _hud.Context.Shooter != null)
                _hud.Context.Shooter.StateChanged -= OnStateChanged;
            _hud = null;
        }

        public void SetVisible(bool visible)
        {
            if (Root != null) Root.gameObject.SetActive(visible);
        }

        private void OnStateChanged() => _punch = 1f;

        private void Update()
        {
            if (_hud == null || _hud.Context == null) return;
            PaintballShooter shooter = _hud.Context.Shooter;
            if (shooter == null) return;

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            int ammo = shooter.CurrentAmmo;
            int max = Mathf.Max(1, shooter.MaxAmmo);
                // No reserve ammo in hopper-only system
                int reserve = 0;
            bool infinite = shooter.HasInfiniteAmmo;
            bool reloading = shooter.IsReloading;
            _empty = ammo <= 0 && !infinite;

            if (ammo != _lastAmmo)
            {
                if (_lastAmmo >= 0 && ammo < _lastAmmo) _punch = 1f;
                _lastAmmo = ammo;
            }

            string colorName = string.IsNullOrEmpty(shooter.PaintColorName)
                ? "PINTURA"
                : shooter.PaintColorName.ToUpperInvariant();
            if (colorName != _lastColor)
            {
                _lastColor = colorName;
                _colorName.text = colorName;
            }

            _swatch.color = shooter.PaintColor;
            _colorName.color = shooter.PaintColor;
            _accent.color = shooter.PaintColor.WithAlpha(PaintballPalette.AccentAlpha);

            if (infinite)
            {
                _infiniteIcon.gameObject.SetActive(true);
                _infiniteGlow.gameObject.SetActive(true);
                _ammoText.gameObject.SetActive(false);
                _reserveText.gameObject.SetActive(false);
                _ammoFill.fillAmount = 1f;
                _ammoTrail.fillAmount = 1f;
                _ammoFill.color = PaintballPalette.ShieldGlow;
                _ammoTrail.color = PaintballPalette.Shield.WithAlpha(0.5f);
                _statusText.text = "MUNICIÓN INFINITA";
                _statusText.color = PaintballPalette.ShieldGlow;
            }
            else
            {
                _infiniteIcon.gameObject.SetActive(false);
                _infiniteGlow.gameObject.SetActive(false);
                _ammoText.gameObject.SetActive(true);
                _reserveText.gameObject.SetActive(reserve > 0);
                _ammoText.text = ammo + " / " + max;
                _reserveText.text = reserve > 0 ? "Reserva: " + reserve : "";
                _ammoFill.fillAmount = reloading ? shooter.ReloadProgress01 : Mathf.Clamp01((float)ammo / max);
                _ammoTrail.fillAmount = Mathf.Max(_ammoFill.fillAmount, _ammoTrail.fillAmount);
                _ammoTrail.color = _empty ? PaintballPalette.Danger.WithAlpha(0.4f) : shooter.PaintColor.WithAlpha(0.4f);

                if (reloading)
                {
                    _statusText.text = "RECARGANDO";
                    _statusText.color = PaintballPalette.WarningGlow;
                    _ammoFill.color = PaintballPalette.WarningGlow;
                }
                else if (_empty)
                {
                    _statusText.text = "SIN PINTURA";
                    _statusText.color = PaintballPalette.DangerGlow;
                    _ammoFill.color = PaintballPalette.DangerGlow;
                }
                else
                {
                    _statusText.text = "LISTO";
                    _statusText.color = PaintballPalette.TextMuted;
                    _ammoFill.color = shooter.PaintColor;
                }
            }

            float lowThreshold = Mathf.Max(1, Mathf.RoundToInt(max * 0.2f));
            bool low = !infinite && !reloading && ammo > 0 && ammo <= lowThreshold;
            _lowPulse = (_empty || low) ? 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7f)) : 0f;
            if (low)
            {
                float pulseScale = 1f + 0.06f * _lowPulse;
                _ammoText.rectTransform.localScale = Vector3.one * pulseScale;
            }
            else if (_empty)
            {
                _ammoText.rectTransform.localScale = Vector3.one * (1f + 0.08f * _lowPulse);
            }
            else
            {
                _ammoText.rectTransform.localScale = Vector3.one;
            }

            _punch = Mathf.Max(0f, _punch - dt / 0.22f);
            float scale = PaintballUI.Punch(1f - _punch, 0.16f);
            _ammoRow.localScale = Vector3.one * (1f + (scale - 1f) * 0.8f);

            // Animación de glow infinito
            if (infinite)
            {
                float glowPulse = 0.7f + 0.3f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2f));
                _infiniteGlow.color = PaintballPalette.Shield.WithAlpha(0.3f * glowPulse);
                _infiniteGlow.rectTransform.localScale = Vector3.one * (0.9f + 0.1f * glowPulse);
            }
        }
    }
}

