using Skyfall.Core;
using Skyfall.Paintball;
using Skyfall.Player.Movement;
using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>
    /// Mira central del HUD: cuatro segmentos cian con contorno sutil y punto opcional.
    /// Se abre con la dispersión real del arma, la carrera y el salto; se cierra al apuntar.
    /// Confirma impactos y eliminaciones con animaciones propias y avisa cuando no hay munición.
    /// Solo se alimenta de datos reales de <see cref="PaintballShooter"/> y de los eventos del HUD.
    /// Rediseño visual AAA: segmentos cónicos, glow sutil, animaciones suaves.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballCrosshair : MonoBehaviour
    {
        private const float HitDuration = 0.18f;
        private const float KillDuration = 0.55f;

        public RectTransform Root { get; private set; }

        private PaintballHUDController _hud;
        private CanvasGroup _group;
        private readonly Image[] _segments = new Image[4];
        private readonly Image[] _segmentGlows = new Image[4];
        private readonly Image[] _segmentOutlines = new Image[4];
        private Image _dot;
        private Image _dotShadow;
        private CanvasGroup _hitGroup;
        private RectTransform _hitRoot;
        private readonly Image[] _hitTicks = new Image[4];
        private CanvasGroup _killGroup;
        private RectTransform _killRoot;
        private Image _killRing;
        private Image _killDiamond;

        private float _size = 16f;
        private float _thickness = 3.2f;
        private float _gapSetting = 7f;
        private float _scaleSetting = 1f;
        private float _opacity = 0.95f;
        private bool _dotEnabled = true;
        private Color _color = PaintballPalette.Cyan;

        private Canvas _canvas;
        private float _compensation = -1f;

        private float _gap;
        private float _kick;
        private float _hitTimer;
        private float _killTimer;
        private float _hide;
        private bool _hitPlayer;

        public static PaintballCrosshair Build(Transform parent)
        {
            RectTransform root = PaintballUI.NewRect("Crosshair", parent);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = new Vector2(280f, 280f);

            var crosshair = root.gameObject.AddComponent<PaintballCrosshair>();
            crosshair.Root = root;
            crosshair.Construct();
            return crosshair;
        }

        private void Construct()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;

            // Segmentos: 4 direcciones (arriba, abajo, izq, der) con forma cónica profesional
            for (int i = 0; i < 4; i++)
            {
                // Contorno oscuro para que la mira se lea sobre cualquier fondo
                _segmentOutlines[i] = PaintballUI.NewImage("SegmentOutline" + i, Root, PaintballArt.WhitePixel,
                    new Color(0f, 0f, 0f, 0.78f));
                _segmentOutlines[i].rectTransform.anchorMin = _segmentOutlines[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                _segmentOutlines[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);

                // Glow externo sutil
                _segmentGlows[i] = PaintballUI.NewImage("SegmentGlow" + i, Root, PaintballArt.WhitePixel,
                    new Color(PaintballPalette.Cyan.r, PaintballPalette.Cyan.g, PaintballPalette.Cyan.b, 0.18f));
                _segmentGlows[i].rectTransform.anchorMin = _segmentGlows[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                _segmentGlows[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);

                // Segmento principal (usa WhitePixel escalado; luego en ApplySettings se ajusta tamaño)
                _segments[i] = PaintballUI.NewImage("Segment" + i, Root, PaintballArt.WhitePixel, _color);
                _segments[i].rectTransform.anchorMin = _segments[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                _segments[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
            }

            // Punto central
            _dotShadow = PaintballUI.NewImage("DotShadow", Root, PaintballArt.SoftCircle, new Color(0f, 0f, 0f, 0.5f));
            _dotShadow.rectTransform.anchorMin = _dotShadow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _dotShadow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _dotShadow.rectTransform.anchoredPosition = Vector2.zero;

            _dot = PaintballUI.NewImage("Dot", Root, PaintballArt.Circle, Color.white);
            _dot.rectTransform.anchorMin = _dot.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _dot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _dot.rectTransform.anchoredPosition = Vector2.zero;

            // Hit marker: 4 ticks en forma de X
            _hitRoot = PaintballUI.NewRect("HitMarker", Root);
            _hitRoot.anchorMin = _hitRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _hitRoot.pivot = new Vector2(0.5f, 0.5f);
            _hitRoot.anchoredPosition = Vector2.zero;
            _hitRoot.sizeDelta = new Vector2(80f, 80f);
            _hitGroup = _hitRoot.gameObject.AddComponent<CanvasGroup>();
            _hitGroup.blocksRaycasts = false;
            _hitGroup.alpha = 0f;
            for (int i = 0; i < 4; i++)
            {
                Image tick = PaintballUI.NewImage("Tick" + i, _hitRoot, PaintballArt.WhitePixel, Color.white);
                tick.rectTransform.anchorMin = tick.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                tick.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                tick.rectTransform.sizeDelta = new Vector2(14f, 2.5f);
                float x = i == 0 || i == 2 ? 11f : -11f;
                float y = i < 2 ? 11f : -11f;
                tick.rectTransform.anchoredPosition = new Vector2(x, y);
                tick.rectTransform.localEulerAngles = new Vector3(0f, 0f, i % 2 == 0 ? 45f : -45f);
                _hitTicks[i] = tick;
            }

            // Kill marker: anillo expansivo + diamante
            _killRoot = PaintballUI.NewRect("KillMarker", Root);
            _killRoot.anchorMin = _killRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _killRoot.pivot = new Vector2(0.5f, 0.5f);
            _killRoot.anchoredPosition = Vector2.zero;
            _killRoot.sizeDelta = new Vector2(140f, 140f);
            _killGroup = _killRoot.gameObject.AddComponent<CanvasGroup>();
            _killGroup.blocksRaycasts = false;
            _killGroup.alpha = 0f;

            _killRing = PaintballUI.NewImage("Ring", _killRoot, PaintballArt.Ring(0.045f), PaintballPalette.Warning);
            PaintballUI.Stretch(_killRing.rectTransform);

            _killDiamond = PaintballUI.NewImage("Diamond", _killRoot, PaintballArt.GetIcon(PaintballArt.Icon.Diamond),
                PaintballPalette.Warning);
            _killDiamond.rectTransform.anchorMin = _killDiamond.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _killDiamond.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _killDiamond.rectTransform.sizeDelta = new Vector2(30f, 30f);

            ApplySettings();
        }

        public void Bind(PaintballHUDController hud)
        {
            if (_hud != null) Unbind();
            _hud = hud;
            _hud.HitConfirmed += OnHitConfirmed;
            _hud.KillConfirmed += OnKillConfirmed;
            if (_hud.Context != null && _hud.Context.Shooter != null)
                _hud.Context.Shooter.ShotFired += OnShotFired;
            _gap = _gapSetting;
            _hide = 0f;
        }

        public void Unbind()
        {
            if (_hud == null) return;
            _hud.HitConfirmed -= OnHitConfirmed;
            _hud.KillConfirmed -= OnKillConfirmed;
            if (_hud.Context != null && _hud.Context.Shooter != null)
                _hud.Context.Shooter.ShotFired -= OnShotFired;
            _hud = null;
        }

        public void SetVisible(bool visible)
        {
            if (Root != null) Root.gameObject.SetActive(visible);
        }

        /// <summary>Relee la configuración de la mira (tamaño, grosor, separación, color, opacidad, escala).</summary>
        public void ApplySettings()
        {
            _size = PaintballHUDSettings.CrosshairSize;
            _thickness = PaintballHUDSettings.CrosshairThickness;
            _gapSetting = PaintballHUDSettings.CrosshairGap;
            _scaleSetting = PaintballHUDSettings.CrosshairScale;
            _opacity = PaintballHUDSettings.CrosshairOpacity;
            _color = PaintballHUDSettings.CrosshairColor;
            _dotEnabled = PaintballHUDSettings.CrosshairDot;

            if (Root != null) Root.localScale = Vector3.one * (_scaleSetting * Compensation());
            if (_dot != null)
            {
                _dot.gameObject.SetActive(_dotEnabled);
                float dotSize = Mathf.Max(3.5f, _thickness * 1.3f);
                _dot.rectTransform.sizeDelta = Vector2.one * dotSize;
                _dot.color = new Color(1f, 1f, 1f, _opacity);
                if (_dotShadow != null)
                {
                    _dotShadow.gameObject.SetActive(_dotEnabled);
                    _dotShadow.rectTransform.sizeDelta = Vector2.one * (dotSize + 9f);
                    _dotShadow.color = new Color(0f, 0f, 0f, 0.62f * _opacity);
                }
            }

            for (int i = 0; i < 4; i++)
            {
                if (_segments[i] == null) continue;
                bool vertical = i < 2;
                var segmentSize = vertical
                    ? new Vector2(_thickness, _size)
                    : new Vector2(_size, _thickness);
                _segments[i].rectTransform.sizeDelta = segmentSize;
                _segments[i].rectTransform.anchorMin = _segments[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                _segments[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);

                if (_segmentOutlines[i] != null)
                {
                    _segmentOutlines[i].rectTransform.sizeDelta = segmentSize + new Vector2(3.5f, 3.5f);
                    _segmentOutlines[i].rectTransform.anchorMin = _segmentOutlines[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    _segmentOutlines[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
                }

                // Glow ligeramente mayor
                _segmentGlows[i].rectTransform.sizeDelta = segmentSize + new Vector2(3f, 3f);
                _segmentGlows[i].rectTransform.anchorMin = _segmentGlows[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                _segmentGlows[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
                _segmentGlows[i].color = new Color(_color.r, _color.g, _color.b, 0.22f);
            }

            _gap = _gapSetting;
            RefreshSegmentPositions();
        }

        /// <summary>
        /// Compensacion de resolucion: el canvas reduce su escala en ventanas pequenas, lo que
        /// dejaria la mira en unos pocos pixeles. Mantenemos un tamano legible en pantalla.
        /// </summary>
        private float Compensation()
        {
            if (_canvas == null) _canvas = GetComponentInParent<Canvas>();
            float scaleFactor = _canvas != null ? _canvas.scaleFactor : 1f;
            return Mathf.Clamp(1f / Mathf.Max(0.35f, scaleFactor), 1f, 1.75f);
        }

        private void OnShotFired() => _kick = Mathf.Min(_kick + 2.4f, 7.5f);        private void OnHitConfirmed(PaintballHitKind kind)
        {
            _hitTimer = HitDuration;
            _hitPlayer = kind == PaintballHitKind.Player;
        }

        private void OnKillConfirmed()
        {
            _killTimer = KillDuration;
            _hitTimer = HitDuration;
            _hitPlayer = true;
        }

        private void Update()
        {
            if (_hud == null) return;

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            // La escala del canvas cambia con la ventana; recalculamos solo cuando difiere.
            float compensation = Compensation();
            if (Mathf.Abs(compensation - _compensation) > 0.02f)
            {
                _compensation = compensation;
                if (Root != null) Root.localScale = Vector3.one * (_scaleSetting * _compensation);
            }

            PaintballHUDContext context = _hud.Context;
            PaintballShooter shooter = context != null ? context.Shooter : null;
            PlayerMotor motor = context != null ? context.Motor : null;

            float targetGap = _gapSetting;
            float speed = motor != null ? motor.PlanarSpeed : 0f;

            if (shooter != null)
            {
                targetGap += Mathf.Clamp01(shooter.SpreadNormalized) * 16f;
                if (shooter.IsAiming) targetGap *= 0.55f;
                if (shooter.IsReloading) targetGap += 4f;
            }
            if (speed > 0.35f) targetGap += Mathf.Clamp01(speed / 6f) * 7f;
            if (motor != null && !motor.IsGrounded) targetGap += 9f;

            _kick = PaintballUI.Damp(_kick, 0f, 13f, dt);
            _gap = PaintballUI.Damp(_gap, targetGap + _kick, 18f, dt);
            RefreshSegmentPositions();

            bool blocked = GameUIState.BlocksGameplay || PaintballHUDController.ModalOpen;
            _hide = PaintballUI.Damp(_hide, blocked ? 1f : 0f, 20f, dt);

            bool empty = shooter != null && shooter.CurrentAmmo <= 0 && !shooter.IsReloading && !shooter.HasInfiniteAmmo;
            bool low = shooter != null && !shooter.HasInfiniteAmmo && shooter.CurrentAmmo > 0 &&
                       shooter.CurrentAmmo <= Mathf.Max(1, Mathf.RoundToInt(shooter.MaxAmmo * 0.2f));

            Color tint = _color;
            if (empty) tint = PaintballPalette.Danger;
            else if (low) tint = Color.Lerp(_color, PaintballPalette.Warning, 0.55f);

            if (_hitTimer > 0f)
            {
                _hitTimer = Mathf.Max(0f, _hitTimer - dt);
                tint = _hitPlayer ? Color.white : PaintballPalette.ShieldGlow;
            }
            if (_killTimer > 0f)
            {
                _killTimer = Mathf.Max(0f, _killTimer - dt);
                tint = PaintballPalette.WarningGlow;
            }

            float pulse = empty ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7f)) : 1f;
            float alpha = _opacity * (1f - _hide) * pulse;

            for (int i = 0; i < 4; i++)
            {
                if (_segments[i] == null) continue;
                Color segmentColor = new Color(tint.r, tint.g, tint.b, alpha);
                _segments[i].color = segmentColor;
                _segmentGlows[i].color = new Color(tint.r, tint.g, tint.b, alpha * 0.35f);
            }
            if (_dot != null)
                _dot.color = new Color(tint.r, tint.g, tint.b, alpha);

            AnimateMarkers(dt);
        }

        private void AnimateMarkers(float dt)
        {
            // Hit marker: escala y rotación suave
            float hitAlpha = _hitTimer > 0f ? Mathf.Clamp01(_hitTimer / HitDuration) : 0f;
            _hitGroup.alpha = hitAlpha;
            float hitT = 1f - hitAlpha;
            _hitRoot.localScale = Vector3.one * (1f + 0.3f * hitT);
            _hitRoot.localEulerAngles = new Vector3(0f, 0f, hitT * 15f);
            Color tickColor = _hitPlayer ? Color.white : PaintballPalette.ShieldGlow;
            for (int i = 0; i < _hitTicks.Length; i++)
                if (_hitTicks[i] != null) _hitTicks[i].color = tickColor;

            // Kill marker: anillo expansivo + diamante
            float killAlpha = _killTimer > 0f ? Mathf.Clamp01(_killTimer / KillDuration) : 0f;
            _killGroup.alpha = killAlpha;
            float killT = 1f - killAlpha;
            _killRoot.localScale = Vector3.one * (0.7f + killT * 1.3f);
            _killRing.color = new Color(PaintballPalette.WarningGlow.r, PaintballPalette.WarningGlow.g, PaintballPalette.WarningGlow.b, killAlpha);
            _killDiamond.color = new Color(PaintballPalette.WarningGlow.r, PaintballPalette.WarningGlow.g, PaintballPalette.WarningGlow.b, killAlpha);
        }

        private void RefreshSegmentPositions()
        {
            float offset = _gap + _size * 0.5f;
            if (_segments[0] != null) _segments[0].rectTransform.anchoredPosition = new Vector2(0f, offset);
            if (_segments[1] != null) _segments[1].rectTransform.anchoredPosition = new Vector2(0f, -offset);
            if (_segments[2] != null) _segments[2].rectTransform.anchoredPosition = new Vector2(-offset, 0f);
            if (_segments[3] != null) _segments[3].rectTransform.anchoredPosition = new Vector2(offset, 0f);
            for (int i = 0; i < 4; i++)
            {
                if (_segments[i] != null && _segmentGlows[i] != null)
                    _segmentGlows[i].rectTransform.anchoredPosition = _segments[i].rectTransform.anchoredPosition;
                if (_segments[i] != null && _segmentOutlines[i] != null)
                    _segmentOutlines[i].rectTransform.anchoredPosition = _segments[i].rectTransform.anchoredPosition;
            }
        }
    }
}
