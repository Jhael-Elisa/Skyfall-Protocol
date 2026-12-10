using Skyfall.Survival;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>
    /// Salud y escudo del jugador local (esquina inferior izquierda). Usa los valores reales de
    /// <see cref="SurvivalStats"/> sin modificarlos: barra de salud con estela de daño, escudo
    /// verde, cifras exactas y advertencia pulsante cuando la salud es crítica.
    /// Rediseño visual AAA: barras modernas con gradiente, estela de daño, indicador de escudo superpuesto.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballHealthUI : MonoBehaviour
    {
        public RectTransform Root { get; private set; }

        private PaintballHUDController _hud;
        private CanvasGroup _group;

        private Image _healthFill, _healthTrail, _shieldFill, _shieldTrail, _panelAccent;
        private TextMeshProUGUI _healthValue, _shieldValue, _warning;
        private RectTransform _healthRow, _shieldRow;

        private float _healthShown = 1f, _healthTrailValue = 1f;
        private float _shieldShown = 1f, _shieldTrailValue = 1f;
        private float _damageFlash;
        private float _lowPulse;

        public static PaintballHealthUI Build(Transform parent, bool liftAboveLegacyVitals)
        {
            RectTransform root = PaintballUI.NewRect("HealthPanel", parent);
            root.anchorMin = root.anchorMax = Vector2.zero;
            root.pivot = Vector2.zero;
            root.anchoredPosition = new Vector2(24f, liftAboveLegacyVitals ? 190f : 24f);
            root.sizeDelta = new Vector2(340f, 132f);

            var health = root.gameObject.AddComponent<PaintballHealthUI>();
            health.Root = root;
            health.Construct();
            return health;
        }

        private void Construct()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;

            // Panel con estilo profesional
            Image panel = PaintballUI.NewImage("Panel", Root, PaintballArt.Panel(
                PaintballPalette.NavyBlack.WithAlpha(PaintballPalette.PanelAlphaBase),
                PaintballPalette.Cyan.WithAlpha(PaintballPalette.BorderAlpha)), Color.white, true);
            PaintballUI.Stretch(panel.rectTransform);

            // Acento vertical cian
            _panelAccent = PaintballUI.NewImage("Accent", Root, PaintballArt.WhitePixel, PaintballPalette.Cyan.WithAlpha(PaintballPalette.AccentAlpha));
            PaintballUI.Place(_panelAccent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0f), new Vector2(4f, 104f));

            // Icono de salud
            PaintballUI.NewIcon("HealthIcon", Root, PaintballArt.Icon.Health, PaintballPalette.Cyan, 20f)
                .rectTransform.anchoredPosition = Vector2.zero;

            _healthRow = PaintballUI.NewRect("HealthRow", Root);
            PaintballUI.Place(_healthRow, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -14f), new Vector2(300f, 54f));

            TextMeshProUGUI healthLabel = PaintballUI.NewLabel("HealthLabel", _healthRow, "SALUD", 13,
                PaintballPalette.TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(healthLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(120f, 18f));

            _healthValue = PaintballUI.NewLabel("HealthValue", _healthRow, "100", 22, Color.white,
                TextAlignmentOptions.Right, FontStyles.Bold);
            PaintballUI.Place(_healthValue.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, 0f), new Vector2(120f, 24f));

            // Track de salud con gradiente visual
            Image healthTrack = PaintballUI.NewImage("HealthTrack", _healthRow, PaintballArt.Pill,
                new Color(1f, 1f, 1f, 0.08f), true);
            PaintballUI.Place(healthTrack.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 6f), new Vector2(300f, 14f));

            // Estela de daño (roja, se queda atrás)
            _healthTrail = PaintballUI.NewImage("HealthTrail", healthTrack.transform, PaintballArt.Pill,
                new Color(PaintballPalette.Danger.r, PaintballPalette.Danger.g, PaintballPalette.Danger.b, 0.65f), true);
            PaintballUI.Stretch(_healthTrail.rectTransform, 1f);
            _healthTrail.type = Image.Type.Filled;
            _healthTrail.fillMethod = Image.FillMethod.Horizontal;
            _healthTrail.fillOrigin = (int)Image.OriginHorizontal.Left;

            // Fill principal de salud (cian con gradiente visual via color)
            _healthFill = PaintballUI.NewImage("HealthFill", healthTrack.transform, PaintballArt.Pill,
                PaintballPalette.Cyan, true);
            PaintballUI.Stretch(_healthFill.rectTransform, 1f);
            _healthFill.type = Image.Type.Filled;
            _healthFill.fillMethod = Image.FillMethod.Horizontal;
            _healthFill.fillOrigin = (int)Image.OriginHorizontal.Left;

            // ESCUDO
            _shieldRow = PaintballUI.NewRect("ShieldRow", Root);
            PaintballUI.Place(_shieldRow, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(20f, 14f), new Vector2(300f, 46f));

            TextMeshProUGUI shieldLabel = PaintballUI.NewLabel("ShieldLabel", _shieldRow, "ESCUDO", 12,
                PaintballPalette.ShieldGlow, TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(shieldLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(120f, 16f));

            _shieldValue = PaintballUI.NewLabel("ShieldValue", _shieldRow, "0", 18, PaintballPalette.ShieldGlow,
                TextAlignmentOptions.Right, FontStyles.Bold);
            PaintballUI.Place(_shieldValue.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, 0f), new Vector2(100f, 20f));

            Image shieldTrack = PaintballUI.NewImage("ShieldTrack", _shieldRow, PaintballArt.Pill,
                new Color(1f, 1f, 1f, 0.08f), true);
            PaintballUI.Place(shieldTrack.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 4f), new Vector2(300f, 10f));

            _shieldTrail = PaintballUI.NewImage("ShieldTrail", shieldTrack.transform, PaintballArt.Pill,
                new Color(PaintballPalette.ShieldGlow.r, PaintballPalette.ShieldGlow.g, PaintballPalette.ShieldGlow.b, 0.5f), true);
            PaintballUI.Stretch(_shieldTrail.rectTransform, 1f);
            _shieldTrail.type = Image.Type.Filled;
            _shieldTrail.fillMethod = Image.FillMethod.Horizontal;
            _shieldTrail.fillOrigin = (int)Image.OriginHorizontal.Left;

            _shieldFill = PaintballUI.NewImage("ShieldFill", shieldTrack.transform, PaintballArt.Pill,
                PaintballPalette.ShieldGlow, true);
            PaintballUI.Stretch(_shieldFill.rectTransform, 1f);
            _shieldFill.type = Image.Type.Filled;
            _shieldFill.fillMethod = Image.FillMethod.Horizontal;
            _shieldFill.fillOrigin = (int)Image.OriginHorizontal.Left;

            // Advertencia de salud crítica
            _warning = PaintballUI.NewLabel("Warning", Root, "¡SALUD CRÍTICA!", 12, PaintballPalette.DangerGlow,
                TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(_warning.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, -18f), new Vector2(240f, 18f));
            _warning.gameObject.SetActive(false);
        }

        public void Bind(PaintballHUDController hud)
        {
            if (_hud != null) Unbind();
            _hud = hud;
            if (_hud.Context != null && _hud.Context.Stats != null)
            {
                _hud.Context.Stats.Damaged += OnDamaged;
                _hud.Context.Stats.Died += OnDied;
            }
            _damageFlash = 1f;
        }

        public void Unbind()
        {
            if (_hud == null) return;
            if (_hud.Context != null && _hud.Context.Stats != null)
            {
                _hud.Context.Stats.Damaged -= OnDamaged;
                _hud.Context.Stats.Died -= OnDied;
            }
            _hud = null;
        }

        public void SetVisible(bool visible)
        {
            if (Root != null) Root.gameObject.SetActive(visible);
        }

        private void OnDamaged(float amount)
        {
            _damageFlash = 1f;
            _healthTrailValue = Mathf.Max(_healthTrailValue, _healthShown);
        }

        private void OnDied() => _damageFlash = 1f;

        private void Update()
        {
            if (_hud == null || _hud.Context == null) return;
            SurvivalStats stats = _hud.Context.Stats;
            if (stats == null) return;

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            float health01 = stats.Health01;
            float shield01 = stats.MaxShield > 0f ? Mathf.Clamp01(stats.Shield / stats.MaxShield) : 0f;

            AnimateBar(ref _healthShown, health01, 26f, dt);
            AnimateBar(ref _shieldShown, shield01, 26f, dt);
            AnimateBar(ref _healthTrailValue, _healthShown, 6f, dt);
            AnimateBar(ref _shieldTrailValue, _shieldShown, 6f, dt);

            _healthFill.fillAmount = _healthShown;
            _healthTrail.fillAmount = Mathf.Max(_healthShown, _healthTrailValue);
            _shieldFill.fillAmount = _shieldShown;
            _shieldTrail.fillAmount = Mathf.Max(_shieldShown, _shieldTrailValue);

            int health = Mathf.CeilToInt(stats.Health);
            int maxHealth = Mathf.CeilToInt(stats.MaxHealth);
            _healthValue.text = health + " / " + maxHealth;
            _shieldValue.text = Mathf.CeilToInt(stats.Shield).ToString();

            bool low = health01 <= 0.3f && !stats.IsDead;
            _warning.gameObject.SetActive(low);
            _lowPulse = low ? 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) : 0f;
            _warning.color = new Color(PaintballPalette.DangerGlow.r, PaintballPalette.DangerGlow.g,
                PaintballPalette.DangerGlow.b, 0.55f + 0.45f * _lowPulse);

            Color healthColor = low
                ? Color.Lerp(PaintballPalette.Danger, PaintballPalette.Warning, _lowPulse * 0.5f)
                : PaintballPalette.CyanGlow;
            _healthFill.color = healthColor;
            _healthValue.color = low ? Color.Lerp(Color.white, PaintballPalette.DangerGlow, _lowPulse) : Color.white;

            _damageFlash = Mathf.Max(0f, _damageFlash - dt * 2.6f);
            Color accent = Color.Lerp(PaintballPalette.Cyan, PaintballPalette.Danger, _damageFlash);
            _panelAccent.color = accent.WithAlpha(PaintballPalette.AccentAlpha);

            bool hasShield = stats.Shield > 0.05f;
            _shieldRow.gameObject.SetActive(true);
            float shieldAlpha = hasShield ? 1f : 0.55f;
            _shieldFill.color = new Color(PaintballPalette.ShieldGlow.r, PaintballPalette.ShieldGlow.g,
                PaintballPalette.ShieldGlow.b, shieldAlpha);
            _shieldValue.color = new Color(PaintballPalette.ShieldGlow.r, PaintballPalette.ShieldGlow.g,
                PaintballPalette.ShieldGlow.b, shieldAlpha);
            _shieldTrail.color = new Color(PaintballPalette.ShieldGlow.r, PaintballPalette.ShieldGlow.g,
                PaintballPalette.ShieldGlow.b, shieldAlpha * 0.5f);
        }

        private static void AnimateBar(ref float current, float target, float sharpness, float dt)
        {
            current = PaintballUI.Damp(current, target, sharpness, dt);
        }
    }
}



