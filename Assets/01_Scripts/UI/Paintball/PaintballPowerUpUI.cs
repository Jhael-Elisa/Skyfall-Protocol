using Skyfall.Paintball;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>
    /// Indicador de mejoras activas (velocidad, fuego rápido y escudo de pintura). Los tiempos
    /// provienen de <see cref="PaintballShooter"/> y el escudo de <c>SurvivalStats</c>; no inventa
    /// duraciones. Se oculta solo cuando no hay ninguna mejora activa.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballPowerUpUI : MonoBehaviour
    {
        public RectTransform Root { get; private set; }

        private sealed class Row
        {
            public RectTransform Root;
            public Image Icon;
            public TextMeshProUGUI Label;
            public TextMeshProUGUI Time;
            public Image Fill;
            public Image Track;
        }

        private const int RowCount = 3;

        private PaintballHUDController _hud;
        private CanvasGroup _group;
        private readonly Row[] _rows = new Row[RowCount];
        private float _shown;

        public static PaintballPowerUpUI Build(Transform parent)
        {
            RectTransform root = PaintballUI.NewRect("PowerUps", parent);
            root.anchorMin = root.anchorMax = new Vector2(0f, 0f);
            root.pivot = new Vector2(0f, 0f);
            root.anchoredPosition = new Vector2(24f, 342f);
            root.sizeDelta = new Vector2(300f, 118f);

            var ui = root.gameObject.AddComponent<PaintballPowerUpUI>();
            ui.Root = root;
            ui.Construct();
            return ui;
        }

        private void Construct()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _group.alpha = 0f;

            for (int i = 0; i < RowCount; i++)
            {
                var row = new Row();
                row.Root = PaintballUI.NewRect("Row" + i, Root);
                PaintballUI.Place(row.Root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(0f, -i * 38f), new Vector2(300f, 34f));

                Image back = PaintballUI.NewImage("Back", row.Root, PaintballArt.PanelDark, Color.white, true);
                PaintballUI.Stretch(back.rectTransform);

                row.Icon = PaintballUI.NewIcon("Icon", row.Root, PaintballArt.Icon.Bolt,
                    PaintballPalette.Shield, 22f);
                PaintballUI.Place(row.Icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(10f, 0f), new Vector2(22f, 22f));

                row.Label = PaintballUI.NewLabel("Label", row.Root, "VELOCIDAD", 13, Color.white,
                    TextAlignmentOptions.Left, FontStyles.Bold);
                PaintballUI.Place(row.Label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(40f, 0f), new Vector2(170f, 20f));

                row.Time = PaintballUI.NewLabel("Time", row.Root, "8.0s", 13, PaintballPalette.Shield,
                    TextAlignmentOptions.Right, FontStyles.Bold);
                PaintballUI.Place(row.Time.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-12f, 0f), new Vector2(80f, 20f));

                row.Track = PaintballUI.NewImage("Track", row.Root, PaintballArt.Pill,
                    new Color(1f, 1f, 1f, 0.10f), true);
                PaintballUI.Place(row.Track.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(40f, 4f), new Vector2(248f, 4f));

                row.Fill = PaintballUI.NewImage("Fill", row.Track.transform, PaintballArt.Pill,
                    PaintballPalette.Shield, true);
                PaintballUI.Stretch(row.Fill.rectTransform, 0.4f);
                row.Fill.type = Image.Type.Filled;
                row.Fill.fillMethod = Image.FillMethod.Horizontal;
                row.Fill.fillOrigin = (int)Image.OriginHorizontal.Left;

                row.Root.gameObject.SetActive(false);
                _rows[i] = row;
            }
        }

        public void Bind(PaintballHUDController hud) => _hud = hud;
        public void Unbind() => _hud = null;

        public void SetVisible(bool visible)
        {
            if (Root != null) Root.gameObject.SetActive(visible);
        }

        private void Update()
        {
            if (_hud == null || _hud.Context == null) return;
            PaintballShooter shooter = _hud.Context.Shooter;
            var stats = _hud.Context.Stats;
            if (shooter == null) return;

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            int used = 0;

            float speed = shooter.SpeedBoostRemaining;
            if (speed > 0.01f)
                PaintRow(used++, "VELOCIDAD", "×1.45", speed, 8f, PaintballArt.Icon.Bolt,
                    PaintballPalette.Cyan);

            float rapid = shooter.RapidFireRemaining;
            if (rapid > 0.01f)
                PaintRow(used++, "FUEGO RÁPIDO", "INFINITO", rapid, 8f, PaintballArt.Icon.Infinity,
                    PaintballPalette.Warning);

            float shield = stats != null ? stats.Shield : 0f;
            if (shield > 0.05f)
            {
                float shieldMax = stats != null ? Mathf.Max(1f, stats.MaxShield) : 50f;
                PaintRow(used++, "ESCUDO", Mathf.CeilToInt(shield).ToString(), shield, shieldMax,
                    PaintballArt.Icon.Shield, PaintballPalette.Shield);
            }

            for (int i = used; i < RowCount; i++)
                if (_rows[i].Root.gameObject.activeSelf) _rows[i].Root.gameObject.SetActive(false);

            float target = used > 0 ? 1f : 0f;
            _shown = PaintballUI.Damp(_shown, target, 16f, dt);
            _group.alpha = _shown;
        }

        private void PaintRow(int index, string label, string suffix, float value, float max,
            PaintballArt.Icon icon, Color color)
        {
            if (index >= RowCount) return;
            Row row = _rows[index];
            if (!row.Root.gameObject.activeSelf) row.Root.gameObject.SetActive(true);

            row.Icon.sprite = PaintballArt.GetIcon(icon);
            row.Icon.color = color;
            row.Label.text = label;
            row.Label.color = color;
            row.Time.text = suffix;
            row.Time.color = color;
            row.Fill.color = color;
            row.Fill.fillAmount = Mathf.Clamp01(value / Mathf.Max(0.01f, max));
        }
    }
}
