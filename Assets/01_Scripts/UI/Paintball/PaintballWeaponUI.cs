using Skyfall.Paintball;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>
    /// Panel de arma (esquina inferior derecha): color de pintura activo, munición real del hopper,
    /// recarga en curso, munición infinita temporal y aviso de hopper vacío. No altera el arma.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballWeaponUI : MonoBehaviour
    {
        public RectTransform Root { get; private set; }

        private PaintballHUDController _hud;
        private CanvasGroup _group;

        private Image _swatch, _accent, _ammoFill;
        private TextMeshProUGUI _colorName, _ammoText, _statusText;
        private RectTransform _ammoRow;
        private Image _infiniteIcon;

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
            root.sizeDelta = new Vector2(320f, 142f);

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

            Image panel = PaintballUI.NewImage("Panel", Root, PaintballArt.PanelDark, Color.white, true);
            PaintballUI.Stretch(panel.rectTransform);

            _accent = PaintballUI.NewImage("Accent", Root, PaintballArt.WhitePixel, PaintballPalette.Cyan);
            PaintballUI.Place(_accent.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                Vector2.zero, new Vector2(4f, 112f));

            _swatch = PaintballUI.NewImage("Swatch", Root, PaintballArt.Circle, PaintballPalette.Cyan);
            PaintballUI.Place(_swatch.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -16f), new Vector2(26f, 26f));

            _colorName = PaintballUI.NewLabel("ColorName", Root, "CIAN", 14, PaintballPalette.Cyan,
                TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(_colorName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(52f, -16f), new Vector2(180f, 24f));

            _ammoRow = PaintballUI.NewRect("AmmoRow", Root);
            PaintballUI.Place(_ammoRow, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(18f, 20f), new Vector2(284f, 74f));

            _ammoText = PaintballUI.NewLabel("Ammo", _ammoRow, "0 / 0", 40, Color.white,
                TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(_ammoText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(220f, 46f));

            _infiniteIcon = PaintballUI.NewIcon("Infinite", _ammoRow, PaintballArt.Icon.Infinity,
                PaintballPalette.Shield, 28f);
            PaintballUI.Place(_infiniteIcon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 4f), new Vector2(28f, 28f));
            _infiniteIcon.gameObject.SetActive(false);

            _statusText = PaintballUI.NewLabel("Status", _ammoRow, "LISTO", 12, PaintballPalette.TextMuted,
                TextAlignmentOptions.Right, FontStyles.Bold);
            PaintballUI.Place(_statusText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, 10f), new Vector2(140f, 18f));

            Image track = PaintballUI.NewImage("Track", _ammoRow, PaintballArt.Pill,
                new Color(1f, 1f, 1f, 0.10f), true);
            PaintballUI.Place(track.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 4f), new Vector2(284f, 10f));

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

        private void OnStateChanged()
        {
            _punch = 1f;
        }

        private void Update()
        {
            if (_hud == null || _hud.Context == null) return;
            PaintballShooter shooter = _hud.Context.Shooter;
            if (shooter == null) return;

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            int ammo = shooter.CurrentAmmo;
            int max = Mathf.Max(1, shooter.MaxAmmo);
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
            _accent.color = shooter.PaintColor;
            _ammoFill.color = _empty ? PaintballPalette.Danger : shooter.PaintColor;
            _ammoText.color = _empty ? PaintballPalette.Danger : Color.white;

            if (infinite)
            {
                _infiniteIcon.gameObject.SetActive(true);
                _ammoText.gameObject.SetActive(false);
                _ammoFill.fillAmount = 1f;
                _statusText.text = "ILIMITADO";
                _statusText.color = PaintballPalette.Shield;
            }
            else
            {
                _infiniteIcon.gameObject.SetActive(false);
                _ammoText.gameObject.SetActive(true);
                _ammoText.text = ammo + " / " + max;
                _ammoFill.fillAmount = reloading ? shooter.ReloadProgress01 : Mathf.Clamp01((float)ammo / max);

                if (reloading)
                {
                    _statusText.text = "RECARGANDO";
                    _statusText.color = PaintballPalette.Warning;
                }
                else if (_empty)
                {
                    _statusText.text = "SIN PINTURA";
                    _statusText.color = PaintballPalette.Danger;
                }
                else
                {
                    _statusText.text = "LISTO";
                    _statusText.color = PaintballPalette.TextMuted;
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
        }
    }
}
