using System.Collections.Generic;
using Skyfall.Core;
using Skyfall.Paintball;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>
    /// Indicadores de daño direccional: arcos alrededor de la mira orientados hacia el atacante real
    /// (posición del <see cref="OnlinePlayer"/>) y una viñeta roja para daño sin dirección conocida.
    /// Rediseño visual AAA: arcos más delgados y elegantes, viñeta suave, animación de entrada/salida.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballDamageIndicator : MonoBehaviour
    {
        public RectTransform Root { get; private set; }

        private const int MaxArcs = 4;
        private const float Life = 1.25f;

        private sealed class Arc
        {
            public Image Image;
            public RectTransform Rect;
            public CanvasGroup Group;
            public float Timer;
            public bool Active;
        }

        private PaintballHUDController _hud;
        private readonly Arc[] _arcs = new Arc[MaxArcs];
        private Image _vignette;
        private float _flash;

        public static PaintballDamageIndicator Build(Transform parent)
        {
            RectTransform root = PaintballUI.NewRect("DamageIndicators", parent);
            PaintballUI.Stretch(root);

            var ui = root.gameObject.AddComponent<PaintballDamageIndicator>();
            ui.Root = root;
            ui.Construct();
            return ui;
        }

        private void Construct()
        {
            var group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            // Viñeta de bordes suave
            _vignette = PaintballUI.NewImage("Vignette", Root, PaintballArt.EdgeVignette,
                new Color(PaintballPalette.DangerGlow.r, PaintballPalette.DangerGlow.g, PaintballPalette.DangerGlow.b, 0f));
            PaintballUI.Stretch(_vignette.rectTransform);

            // Arcos direccionales
            for (int i = 0; i < MaxArcs; i++)
            {
                var arc = new Arc();
                arc.Rect = PaintballUI.NewRect("Arc" + i, Root);
                arc.Rect.anchorMin = arc.Rect.anchorMax = new Vector2(0.5f, 0.5f);
                arc.Rect.pivot = new Vector2(0.5f, 0.5f);
                arc.Rect.anchoredPosition = Vector2.zero;
                arc.Rect.sizeDelta = new Vector2(380f, 380f);

                arc.Image = PaintballUI.NewImage("Image", arc.Rect, PaintballArt.DamageArc,
                    PaintballPalette.DangerGlow);
                PaintballUI.Stretch(arc.Image.rectTransform);

                arc.Group = arc.Rect.gameObject.AddComponent<CanvasGroup>();
                arc.Group.blocksRaycasts = false;
                arc.Group.interactable = false;
                arc.Group.alpha = 0f;
                _arcs[i] = arc;
            }
        }

        public void Bind(PaintballHUDController hud)
        {
            if (_hud != null) Unbind();
            _hud = hud;
            _hud.DirectionalDamage += OnDamage;
        }

        public void Unbind()
        {
            if (_hud == null) return;
            _hud.DirectionalDamage -= OnDamage;
            _hud = null;
        }

        public void SetVisible(bool visible)
        {
            if (Root != null) Root.gameObject.SetActive(visible);
        }

        private void OnDamage(float damage, ulong attacker)
        {
            _flash = Mathf.Clamp01(_flash + Mathf.Clamp(damage / 30f, 0.25f, 0.9f));

            Arc arc = FindArc();
            arc.Active = true;
            arc.Timer = Life;
            arc.Rect.localEulerAngles = new Vector3(0f, 0f, -AttackerAngle(attacker));
        }

        private Arc FindArc()
        {
            Arc oldest = _arcs[0];
            for (int i = 0; i < MaxArcs; i++)
            {
                if (!_arcs[i].Active) return _arcs[i];
                if (_arcs[i].Timer < oldest.Timer) oldest = _arcs[i];
            }
            return oldest;
        }

        private float AttackerAngle(ulong attacker)
        {
            if (_hud == null || _hud.Context == null) return 0f;
            Camera camera = _hud.Context.MainCamera;
            if (camera == null) return 0f;

            OnlinePlayer source = null;
            var players = OnlinePlayer.ActivePlayers;
            for (int i = 0; i < players.Count; i++)
            {
                OnlinePlayer p = players[i];
                if (p != null && p.OwnerClientId == attacker) { source = p; break; }
            }
            if (source == null)
            {
                // Sin posición del atacante (p. ej. daño ambiental): se usa un ángulo neutro.
                _flash = Mathf.Max(_flash, 0.5f);
                return 0f;
            }

            Vector3 direction = source.transform.position - camera.transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return 0f;

            Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up);
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            return Mathf.Atan2(Vector3.Dot(direction, right), Vector3.Dot(direction, forward)) * Mathf.Rad2Deg;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            _flash = Mathf.Max(0f, _flash - dt * 1.8f);
            _vignette.color = new Color(PaintballPalette.DangerGlow.r, PaintballPalette.DangerGlow.g, PaintballPalette.DangerGlow.b, _flash * 0.45f);

            for (int i = 0; i < MaxArcs; i++)
            {
                Arc arc = _arcs[i];
                if (!arc.Active) continue;

                arc.Timer -= dt;
                if (arc.Timer <= 0f)
                {
                    arc.Active = false;
                    arc.Group.alpha = 0f;
                    continue;
                }

                float t = Mathf.Clamp01(arc.Timer / Life);
                arc.Group.alpha = t;
                float scale = Mathf.Lerp(1.1f, 1f, t);
                arc.Rect.localScale = Vector3.one * scale;
                // Transición de color: naranja -> rojo
                arc.Image.color = Color.Lerp(
                    new Color(PaintballPalette.WarningGlow.r, PaintballPalette.WarningGlow.g, PaintballPalette.WarningGlow.b, t),
                    new Color(PaintballPalette.DangerGlow.r, PaintballPalette.DangerGlow.g, PaintballPalette.DangerGlow.b, t), t);
            }
        }
    }
}
