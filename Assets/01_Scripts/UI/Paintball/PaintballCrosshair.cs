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
        private readonly Image[] _outlines = new Image[4];
        private readonly Image[] _tickImages = new Image[4];
        private Image _dot;
        private CanvasGroup _hitGroup;
        private RectTransform _hitRoot;
        private CanvasGroup _killGroup;
        private RectTransform _killRoot;

        private float _size = 11f;
        private float _thickness = 3f;
        private float _gapSetting = 9f;
        private float _scaleSetting = 1f;
        private float _opacity = 0.95f;
        private bool _dotEnabled = true;
        private Color _color = PaintballPalette.Cyan;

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

            for (int i = 0; i < 4; i++)
            {
                _outlines[i] = PaintballUI.NewImage("Outline" + i, Root, PaintballArt.WhitePixel,
                    new Color(1f, 1f, 1f, 0.28f));
                _segments[i] = PaintballUI.NewImage("Segment" + i, Root, PaintballArt.WhitePixel, _color);
            }

            _dot = PaintballUI.NewImage("Dot", Root, PaintballArt.Circle, Color.white);
            _dot.rectTransform.anchorMin = _dot.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _dot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _dot.rectTransform.anchoredPosition = Vector2.zero;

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
                tick.rectTransform.sizeDelta = new Vector2(11f, 2f);
                float x = i == 0 || i == 2 ? 9f : -9f;
                float y = i < 2 ? 9f : -9f;
                tick.rectTransform.anchoredPosition = new Vector2(x, y);
                tick.rectTransform.localEulerAngles = new Vector3(0f, 0f, i % 2 == 0 ? 45f : -45f);
                _tickImages[i] = tick;
            }

            _killRoot = PaintballUI.NewRect("KillMarker", Root);
            _killRoot.anchorMin = _killRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _killRoot.pivot = new Vector2(0.5f, 0.5f);
            _killRoot.anchoredPosition = Vector2.zero;
            _killRoot.sizeDelta = new Vector2(120f, 120f);
            _killGroup = _killRoot.gameObject.AddComponent<CanvasGroup>();
            _killGroup.blocksRaycasts = false;
            _killGroup.alpha = 0f;
            Image ring = PaintballUI.NewImage("Ring", _killRoot, PaintballArt.Ring(0.055f), PaintballPalette.Warning);
            PaintballUI.Stretch(ring.rectTransform);
            Image diamond = PaintballUI.NewImage("Diamond", _killRoot, PaintballArt.GetIcon(PaintballArt.Icon.Diamond),
                PaintballPalette.Warning);
            diamond.rectTransform.anchorMin = diamond.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            diamond.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            diamond.rectTransform.sizeDelta = new Vector2(26f, 26f);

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

            if (Root != null) Root.localScale = Vector3.one * _scaleSetting;
            if (_dot != null)
            {
                _dot.gameObject.SetActive(_dotEnabled);
                _dot.rectTransform.sizeDelta = Vector2.one * Mathf.Max(2.5f, _thickness * 1.15f);
                _dot.color = new Color(1f, 1f, 1f, _opacity);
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

                _outlines[i].rectTransform.sizeDelta = segmentSize + new Vector2(2f, 2f);
                _outlines[i].rectTransform.anchorMin = _outlines[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                _outlines[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
                _outlines[i].color = new Color(1f, 1f, 1f, 0.28f * _opacity);
            }

            _gap = _gapSetting;
            RefreshSegmentPositions();
        }

        private void OnShotFired() => _kick = Mathf.Min(_kick + 2.4f, 7.5f);

        private void OnHitConfirmed(PaintballHitKind kind)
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
                tint = _hitPlayer ? Color.white : PaintballPalette.Shield;
            }
            if (_killTimer > 0f)
            {
                _killTimer = Mathf.Max(0f, _killTimer - dt);
                tint = PaintballPalette.Warning;
            }

            float pulse = empty ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7f)) : 1f;
            float alpha = _opacity * (1f - _hide) * pulse;

            for (int i = 0; i < 4; i++)
            {
                if (_segments[i] == null) continue;
                Color segmentColor = new Color(tint.r, tint.g, tint.b, alpha);
                _segments[i].color = segmentColor;
                _outlines[i].color = new Color(1f, 1f, 1f, 0.28f * alpha);
            }
            if (_dot != null)
                _dot.color = new Color(tint.r, tint.g, tint.b, alpha);

            AnimateMarkers(dt);
        }

        private void AnimateMarkers(float dt)
        {
            float hitAlpha = _hitTimer > 0f ? Mathf.Clamp01(_hitTimer / HitDuration) : 0f;
            _hitGroup.alpha = hitAlpha;
            float hitT = 1f - hitAlpha;
            _hitRoot.localScale = Vector3.one * (1f + 0.25f * hitT);
            _hitRoot.localEulerAngles = new Vector3(0f, 0f, hitT * 12f);
            Color tickColor = _hitPlayer ? Color.white : PaintballPalette.Shield;
            for (int i = 0; i < _tickImages.Length; i++)
                if (_tickImages[i] != null) _tickImages[i].color = tickColor;

            float killAlpha = _killTimer > 0f ? Mathf.Clamp01(_killTimer / KillDuration) : 0f;
            _killGroup.alpha = killAlpha;
            float killT = 1f - killAlpha;
            _killRoot.localScale = Vector3.one * (0.75f + killT * 1.15f);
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
                if (_outlines[i] != null && _segments[i] != null)
                    _outlines[i].rectTransform.anchoredPosition = _segments[i].rectTransform.anchoredPosition;
            }
        }
    }
}
