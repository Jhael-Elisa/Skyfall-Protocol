using Skyfall.Paintball;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>
    /// Feed de avisos de combate (esquina superior izquierda): eliminaciones, muertes, dianas y
    /// mejoras recogidas. Se alimenta solo de eventos reales reenviados por el controlador.
    /// Redise�o visual AAA: filas con acento lateral, animaci�n de entrada/salida, colores por tipo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballNotificationUI : MonoBehaviour
    {
        public RectTransform Root { get; private set; }

        private const int MaxRows = 5;
        private const float Life = 3.4f;
        private const float Fade = 0.55f;

        private sealed class Entry
        {
            public CanvasGroup Group;
            public TextMeshProUGUI Text;
            public Image Accent;
            public Image Back;
            public float Timer;
            public bool Active;
        }

        private PaintballHUDController _hud;
        private readonly Entry[] _rows = new Entry[MaxRows];

        public static PaintballNotificationUI Build(Transform parent)
        {
            RectTransform root = PaintballUI.NewRect("Notifications", parent);
            root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0f, 1f);
            root.anchoredPosition = new Vector2(24f, -16f);
            root.sizeDelta = new Vector2(380f, 260f);

            var ui = root.gameObject.AddComponent<PaintballNotificationUI>();
            ui.Root = root;
            ui.Construct();
            return ui;
        }

        private void Construct()
        {
            var group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            for (int i = 0; i < MaxRows; i++)
            {
                var entry = new Entry();
                RectTransform row = PaintballUI.NewRect("Row" + i, Root);
                PaintballUI.Place(row, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(0f, -i * 52f), new Vector2(380f, 46f));

                // Fondo con panel profesional
                entry.Back = PaintballUI.NewImage("Back", row, PaintballArt.Panel(
                    PaintballPalette.NavyBlack.WithAlpha(PaintballPalette.PanelAlphaOverlay),
                    PaintballPalette.Metal.WithAlpha(PaintballPalette.BorderAlphaSubtle)), Color.white, true);
                PaintballUI.Stretch(entry.Back.rectTransform);

                // Acento lateral coloreado
                entry.Accent = PaintballUI.NewImage("Accent", row, PaintballArt.WhitePixel, PaintballPalette.Cyan);
                PaintballUI.Place(entry.Accent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    Vector2.zero, new Vector2(4f, 38f));

                // Texto
                entry.Text = PaintballUI.NewLabel("Text", row, string.Empty, 15, PaintballPalette.TextPrimary,
                    TextAlignmentOptions.Left, FontStyles.Bold);
                PaintballUI.Place(entry.Text.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(18f, 0f), new Vector2(340f, 38f));

                entry.Group = row.gameObject.AddComponent<CanvasGroup>();
                entry.Group.blocksRaycasts = false;
                entry.Group.interactable = false;
                entry.Group.alpha = 0f;

                _rows[i] = entry;
            }
        }

        public void Bind(PaintballHUDController hud)
        {
            if (_hud != null) Unbind();
            _hud = hud;
            _hud.KillConfirmed += OnKill;
            _hud.LocalPlayerDied += OnDied;
            if (_hud.Context != null && _hud.Context.Shooter != null)
                _hud.Context.Shooter.PowerUpGranted += OnPowerUp;
        }

        public void Unbind()
        {
            if (_hud == null) return;
            _hud.KillConfirmed -= OnKill;
            _hud.LocalPlayerDied -= OnDied;
            if (_hud.Context != null && _hud.Context.Shooter != null)
                _hud.Context.Shooter.PowerUpGranted -= OnPowerUp;
            _hud = null;
        }

        public void SetVisible(bool visible)
        {
            if (Root != null) Root.gameObject.SetActive(visible);
        }

        private void OnKill() => Post("ELIMINACI�N CONFIRMADA", PaintballPalette.WarningGlow);
        private void OnDied() => Post("HAS SIDO ELIMINADO", PaintballPalette.DangerGlow);
        private void OnPowerUp(PaintPowerUpType type, float value) =>
            Post("MEJORA � " + LabelFor(type), PaintballPowerUp.ColorFor(type));

        /// <summary>Llamado por el controlador cuando cambia el marcador de dianas de pr�ctica.</summary>
        public void PostObjective(int total) =>
            Post("DIANA ABATIDA � " + total.ToString("00"), PaintballPalette.CyanGlow);

        public void Post(string message, Color color)
        {
            if (string.IsNullOrEmpty(message)) return;
            int last = MaxRows - 1;
            for (int i = last; i > 0; i--)
            {
                _rows[i].Text.text = _rows[i - 1].Text.text;
                _rows[i].Text.color = _rows[i - 1].Text.color;
                _rows[i].Accent.color = _rows[i - 1].Accent.color;
                _rows[i].Timer = _rows[i - 1].Timer;
                _rows[i].Active = _rows[i - 1].Active;
            }

            Entry first = _rows[0];
            first.Text.text = message;
            first.Text.color = PaintballPalette.TextPrimary;
            first.Accent.color = color;
            first.Timer = Life;
            first.Active = true;
            first.Group.alpha = 1f;
            RectTransform rect = (RectTransform)first.Group.transform;
            rect.localScale = Vector3.one * 1.06f;
        }

        private static string LabelFor(PaintPowerUpType type)
        {
            switch (type)
            {
                case PaintPowerUpType.SpeedBoost: return "VELOCIDAD";
                case PaintPowerUpType.RapidFire: return "FUEGO R�PIDO";
                case PaintPowerUpType.GrenadePack: return "+2 GRANADAS";
                case PaintPowerUpType.PaintShield: return "ESCUDO";
                default: return type.ToString().ToUpperInvariant();
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < MaxRows; i++)
            {
                Entry entry = _rows[i];
                if (!entry.Active) continue;

                entry.Timer -= dt;
                if (entry.Timer <= 0f)
                {
                    entry.Active = false;
                    entry.Group.alpha = 0f;
                    continue;
                }

                float fade = entry.Timer < Fade ? entry.Timer / Fade : 1f;
                entry.Group.alpha = fade;
                RectTransform rect = (RectTransform)entry.Group.transform;
                float target = i == 0 ? 1f : 1f;
                rect.localScale = Vector3.one * PaintballUI.Damp(rect.localScale.x, target, 14f, dt);
            }
        }
    }
}
