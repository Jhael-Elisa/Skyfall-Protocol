using Skyfall.Paintball;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>
    /// Panel de granadas de pintura: cantidad real, progreso de regeneracion y estado del lanzamiento.
    /// Se coloca sobre el panel de arma o, en Valle, por encima del hotbar heredado.
    /// Rediseno visual AAA: pips hexagonales, arco de regeneracion, animacion de lanzamiento.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballGrenadeUI : MonoBehaviour
    {
        public RectTransform Root { get; private set; }

        private PaintballHUDController _hud;
        private CanvasGroup _group;

        private readonly Image[] _pips = new Image[6];
        private readonly Image[] _pipGlows = new Image[6];
        private Image _regenFill, _regenTrack;
        private TextMeshProUGUI _count, _label;
        private Image _accent, _icon;
        private RectTransform _row;

        private int _lastCount = -1;
        private float _punch;

        public static PaintballGrenadeUI Build(Transform parent, float lift)
        {
            RectTransform root = PaintballUI.NewRect("GrenadePanel", parent);
            root.anchorMin = root.anchorMax = new Vector2(1f, 0f);
            root.pivot = new Vector2(1f, 0f);
            root.anchoredPosition = new Vector2(-24f, 190f + lift);
            root.sizeDelta = new Vector2(320f, 90f);

            var ui = root.gameObject.AddComponent<PaintballGrenadeUI>();
            ui.Root = root;
            ui.Construct();
            return ui;
        }

        private void Construct()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;

            // Panel principal
            Image panel = PaintballUI.NewImage("Panel", Root, PaintballArt.Panel(
                PaintballPalette.NavyBlack.WithAlpha(PaintballPalette.PanelAlphaBase),
                PaintballPalette.Warning.WithAlpha(PaintballPalette.BorderAlpha)), Color.white, true);
            PaintballUI.Stretch(panel.rectTransform);

            // Acento vertical naranja
            _accent = PaintballUI.NewImage("Accent", Root, PaintballArt.WhitePixel, PaintballPalette.Warning.WithAlpha(PaintballPalette.AccentAlpha));
            PaintballUI.Place(_accent.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                Vector2.zero, new Vector2(4f, 62f));

            // Icono de granada
            _icon = PaintballUI.NewIcon("Icon", Root, PaintballArt.Icon.Grenade, PaintballPalette.WarningGlow, 32f);
            PaintballUI.Place(_icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(16f, 8f), new Vector2(32f, 32f));

            _label = PaintballUI.NewLabel("Label", Root, "GRANADAS", 12, PaintballPalette.TextMuted,
                TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(_label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(56f, -12f), new Vector2(180f, 16f));

            // Fila de pips hexagonales
            _row = PaintballUI.NewRect("Pips", Root);
            PaintballUI.Place(_row, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(56f, 14f), new Vector2(180f, 26f));

            for (int i = 0; i < _pips.Length; i++)
            {
                // Glow detras
                _pipGlows[i] = PaintballUI.NewImage("PipGlow" + i, _row, PaintballArt.Hexagon(true),
                    PaintballPalette.Warning.WithAlpha(0.25f));
                _pipGlows[i].rectTransform.anchorMin = _pipGlows[i].rectTransform.anchorMax = new Vector2(0f, 0.5f);
                _pipGlows[i].rectTransform.pivot = new Vector2(0f, 0.5f);
                _pipGlows[i].rectTransform.anchoredPosition = new Vector2(i * 30f, 0f);
                _pipGlows[i].rectTransform.sizeDelta = new Vector2(28f, 28f);
                _pipGlows[i].gameObject.SetActive(false);

                // Pip principal
                _pips[i] = PaintballUI.NewImage("Pip" + i, _row, PaintballArt.Hexagon(false),
                    PaintballPalette.Warning);
                _pips[i].rectTransform.anchorMin = _pips[i].rectTransform.anchorMax = new Vector2(0f, 0.5f);
                _pips[i].rectTransform.pivot = new Vector2(0f, 0.5f);
                _pips[i].rectTransform.anchoredPosition = new Vector2(i * 30f, 0f);
                _pips[i].rectTransform.sizeDelta = new Vector2(24f, 24f);
            }

            // Contador numerico
            _count = PaintballUI.NewLabel("Count", Root, "0", 32, PaintballPalette.TextPrimary,
                TextAlignmentOptions.Right, FontStyles.Bold);
            PaintballUI.Place(_count.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-24f, 6f), new Vector2(70f, 42f));

            // Track de regeneracion
            _regenTrack = PaintballUI.NewImage("RegenTrack", Root, PaintballArt.Pill,
                new Color(1f, 1f, 1f, 0.08f), true);
            PaintballUI.Place(_regenTrack.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(56f, 5f), new Vector2(240f, 6f));

            _regenFill = PaintballUI.NewImage("RegenFill", _regenTrack.transform, PaintballArt.Pill,
                PaintballPalette.ShieldGlow, true);
            PaintballUI.Stretch(_regenFill.rectTransform, 0.6f);
            _regenFill.type = Image.Type.Filled;
            _regenFill.fillMethod = Image.FillMethod.Horizontal;
            _regenFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        }

        public void Bind(PaintballHUDController hud)
        {
            if (_hud != null) Unbind();
            _hud = hud;
            if (_hud.Context != null && _hud.Context.Shooter != null)
                _hud.Context.Shooter.GrenadeThrown += OnThrown;
            _lastCount = -1;
        }

        public void Unbind()
        {
            if (_hud == null) return;
            if (_hud.Context != null && _hud.Context.Shooter != null)
                _hud.Context.Shooter.GrenadeThrown -= OnThrown;
            _hud = null;
        }

        public void SetVisible(bool visible)
        {
            if (Root != null) Root.gameObject.SetActive(visible);
        }

        private void OnThrown() => _punch = 1f;

        private void Update()
        {
            if (_hud == null || _hud.Context == null) return;
            PaintballShooter shooter = _hud.Context.Shooter;
            if (shooter == null) return;

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            int count = shooter.CurrentGrenades;
            int max = Mathf.Max(1, shooter.MaxGrenades);

            if (count != _lastCount)
            {
                if (_lastCount >= 0 && count > _lastCount) _punch = 0.6f;
                else if (_lastCount >= 0 && count < _lastCount) _punch = 1f;
                _lastCount = count;
            }

            _count.text = count + " / " + max;
            _count.color = count > 0 ? PaintballPalette.TextPrimary : PaintballPalette.TextMuted;

            bool hasAny = count > 0;
            if (_accent != null) _accent.color = hasAny ? PaintballPalette.Warning.WithAlpha(PaintballPalette.AccentAlpha) : PaintballPalette.TextMuted.WithAlpha(PaintballPalette.AccentAlpha);
            if (_icon != null) _icon.color = hasAny ? PaintballPalette.WarningGlow : PaintballPalette.TextMuted;

            for (int i = 0; i < _pips.Length; i++)
            {
                bool active = i < max;
                _pips[i].gameObject.SetActive(active);
                _pipGlows[i].gameObject.SetActive(active);
                if (!active) continue;
                bool filled = i < count;
                _pips[i].color = filled
                    ? PaintballPalette.WarningGlow
                    : new Color(1f, 1f, 1f, 0.12f);
                _pipGlows[i].color = filled
                    ? PaintballPalette.Warning.WithAlpha(0.35f)
                    : new Color(1f, 1f, 1f, 0f);
            }

            bool regenerating = count < max && shooter.GrenadeRegenProgress01 < 1f;
            _regenFill.fillAmount = count >= max ? 1f : shooter.GrenadeRegenProgress01;
            _regenFill.color = regenerating ? PaintballPalette.ShieldGlow : new Color(1f, 1f, 1f, 0.12f);

            _punch = Mathf.Max(0f, _punch - dt / 0.26f);
            float scale = PaintballUI.Punch(1f - _punch, 0.12f);
            _row.localScale = Vector3.one * (1f + (scale - 1f) * 0.6f);
            _count.rectTransform.localScale = Vector3.one * scale;
        }
    }
}
