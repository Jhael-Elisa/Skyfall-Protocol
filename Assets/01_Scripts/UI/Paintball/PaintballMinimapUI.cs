using Skyfall.Paintball;
using Skyfall.Player.Movement;
using Skyfall.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>
    /// Minimapa circular con jugador, rival, dianas y power-ups. Usa posiciones reales del mundo y
    /// solo se refresca con objetos cacheados (sin búsquedas por frame). El zoom y la rotación
    /// provienen de <see cref="PaintballHUDSettings"/>.
    /// Rediseño visual AAA: circular, fondo con grid, blips diferenciados, borde cian, rotación suave.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballMinimapUI : MonoBehaviour
    {
        public RectTransform Root { get; private set; }

        private PaintballHUDController _hud;
        private RectTransform _blips;
        private RectTransform _arrow;
        private TextMeshProUGUI _north;
        private TextMeshProUGUI _zoneLabel;
        private Image _ring, _background, _grid;
        private RectTransform _maskRect;

        private Image[] _enemyBlips;
        private Image[] _targetBlips;
        private Image[] _pickupBlips;

        private PaintballTarget[] _targets;
        private PaintballPowerUp[] _powerUps;
        private float _refreshTimer;
        private float _radius = 112f;

        public static PaintballMinimapUI Build(Transform parent)
        {
            RectTransform root = PaintballUI.NewRect("Minimap", parent);
            root.anchorMin = root.anchorMax = new Vector2(1f, 1f);
            root.pivot = new Vector2(1f, 1f);
            root.anchoredPosition = new Vector2(-24f, -16f);
            root.sizeDelta = new Vector2(240f, 236f);

            var ui = root.gameObject.AddComponent<PaintballMinimapUI>();
            ui.Root = root;
            ui.Construct();
            return ui;
        }

        private void Construct()
        {
            var group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            RectTransform map = PaintballUI.NewRect("Map", Root);
            PaintballUI.Place(map, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, 0f), new Vector2(224f, 224f));

            // Fondo oscuro
            _background = PaintballUI.NewImage("Back", map, PaintballArt.Circle,
                PaintballPalette.NavyBlackDeep.WithAlpha(0.95f));
            PaintballUI.Stretch(_background.rectTransform);

            // Grid sutil
            _grid = PaintballUI.NewImage("Grid", map, PaintballArt.WhitePixel,
                PaintballPalette.Metal.WithAlpha(0.06f), true);
            PaintballUI.Stretch(_grid.rectTransform);
            _grid.type = Image.Type.Tiled;

            // Máscara circular
            _maskRect = PaintballUI.NewRect("Mask", map);
            PaintballUI.Stretch(_maskRect);
            Image maskImage = _maskRect.gameObject.AddComponent<Image>();
            maskImage.sprite = PaintballArt.Circle;
            maskImage.color = Color.white;
            maskImage.raycastTarget = false;
            var mask = _maskRect.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            _blips = PaintballUI.NewRect("Blips", _maskRect);
            PaintballUI.Stretch(_blips);

            // Blips pre-creados
            _enemyBlips = CreateBlips("Enemy", 8, PaintballPalette.DangerGlow, new Vector2(12f, 12f));
            _targetBlips = CreateBlips("Target", 16, PaintballPalette.WarningGlow, new Vector2(8f, 8f));
            _pickupBlips = CreateBlips("Pickup", 16, PaintballPalette.ShieldGlow, new Vector2(9f, 9f));

            // Flecha del jugador
            _arrow = PaintballUI.NewIcon("Player", map, PaintballArt.Icon.PlayerArrow,
                PaintballPalette.CyanGlow, 24f).rectTransform;
            _arrow.anchorMin = _arrow.anchorMax = new Vector2(0.5f, 0.5f);
            _arrow.pivot = new Vector2(0.5f, 0.5f);
            _arrow.anchoredPosition = Vector2.zero;
            _arrow.sizeDelta = new Vector2(24f, 24f);

            // Anillo exterior
            _ring = PaintballUI.NewImage("Ring", map, PaintballArt.Ring(0.04f), PaintballPalette.Cyan.WithAlpha(PaintballPalette.BorderAlpha));
            PaintballUI.Stretch(_ring.rectTransform);

            // Norte
            _north = PaintballUI.NewLabel("North", Root, "N", 12, PaintballPalette.CyanGlow,
                TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(_north.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -6f), new Vector2(24f, 16f));

            // Etiqueta de zona
            _zoneLabel = PaintballUI.NewLabel("Zone", Root, "ARENA", 9, PaintballPalette.TextMuted,
                TextAlignmentOptions.Center);
            PaintballUI.Place(_zoneLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 2f), new Vector2(120f, 14f));
        }

        private Image[] CreateBlips(string prefix, int count, Color color, Vector2 size)
        {
            var result = new Image[count];
            for (int i = 0; i < count; i++)
            {
                Image blip = PaintballUI.NewImage(prefix + i, _blips, PaintballArt.Circle, color);
                blip.rectTransform.anchorMin = blip.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                blip.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                blip.rectTransform.sizeDelta = size;
                blip.gameObject.SetActive(false);
                result[i] = blip;
            }
            return result;
        }

        public void Bind(PaintballHUDController hud)
        {
            _hud = hud;
            _refreshTimer = 0f;
            _targets = null;
            _powerUps = null;
        }

        public void Unbind() => _hud = null;

        public void SetVisible(bool visible)
        {
            if (Root != null) Root.gameObject.SetActive(visible);
        }

        private void Update()
        {
            if (_hud == null || _hud.Context == null) return;
            Transform player = _hud.Context.PlayerTransform;
            if (player == null) return;

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            _refreshTimer -= dt;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 3f;
                _targets = FindObjectsByType<PaintballTarget>(FindObjectsSortMode.None);
                _powerUps = FindObjectsByType<PaintballPowerUp>(FindObjectsSortMode.None);
            }

            _radius = Mathf.Max(40f, 112f);
            float zoom = Mathf.Max(20f, PaintballHUDSettings.MinimapZoom);
            bool rotates = PaintballHUDSettings.MinimapRotates;
            Vector3 origin = player.position;
            Vector3 forward = Vector3.ProjectOnPlane(player.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            // Enemigos (rojo)
            int enemyIndex = 0;
            var players = OnlinePlayer.ActivePlayers;
            for (int i = 0; i < players.Count; i++)
            {
                OnlinePlayer p = players[i];
                if (p == null || p == OnlinePlayer.Local || !p.IsSpawned) continue;
                if (enemyIndex >= _enemyBlips.Length) break;
                Plot(_enemyBlips[enemyIndex++], p.transform.position, origin, forward, right, rotates, zoom, 1f);
            }
            for (int i = enemyIndex; i < _enemyBlips.Length; i++)
                if (_enemyBlips[i].gameObject.activeSelf) _enemyBlips[i].gameObject.SetActive(false);

            // Dianas (naranja)
            int targetIndex = 0;
            if (_targets != null)
            {
                for (int i = 0; i < _targets.Length && targetIndex < _targetBlips.Length; i++)
                {
                    PaintballTarget target = _targets[i];
                    if (target == null) continue;
                    Plot(_targetBlips[targetIndex++], target.transform.position, origin, forward, right,
                        rotates, zoom, 0.75f);
                }
            }
            for (int i = targetIndex; i < _targetBlips.Length; i++)
                if (_targetBlips[i].gameObject.activeSelf) _targetBlips[i].gameObject.SetActive(false);

            // Power-ups (verde, color según tipo)
            int pickupIndex = 0;
            if (_powerUps != null)
            {
                for (int i = 0; i < _powerUps.Length && pickupIndex < _pickupBlips.Length; i++)
                {
                    PaintballPowerUp pickup = _powerUps[i];
                    if (pickup == null || !pickup.IsAvailable) continue;
                    Image blip = _pickupBlips[pickupIndex++];
                    blip.color = PaintballPowerUp.ColorFor(pickup.Type);
                    Plot(blip, pickup.transform.position, origin, forward, right, rotates, zoom, 0.9f);
                }
            }
            for (int i = pickupIndex; i < _pickupBlips.Length; i++)
                if (_pickupBlips[i].gameObject.activeSelf) _pickupBlips[i].gameObject.SetActive(false);

            // Rotación de flecha y norte
            float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            _arrow.localEulerAngles = new Vector3(0f, 0f, rotates ? 0f : -yaw);
            _north.rectTransform.localEulerAngles = new Vector3(0f, 0f, rotates ? yaw : 0f);
            _ring.color = PaintballPalette.Cyan.WithAlpha(PaintballPalette.BorderAlpha);
        }

        private void Plot(Image blip, Vector3 world, Vector3 origin, Vector3 forward, Vector3 right,
            bool rotates, float zoom, float scale)
        {
            Vector3 delta = world - origin;
            float x, y;
            if (rotates)
            {
                x = Vector3.Dot(delta, right);
                y = Vector3.Dot(delta, forward);
            }
            else
            {
                x = delta.x;
                y = delta.z;
            }

            Vector2 normalized = new Vector2(x, y) / zoom;
            float distance = normalized.magnitude;
            if (distance > 1f)
            {
                if (blip.gameObject.activeSelf) blip.gameObject.SetActive(false);
                return;
            }

            if (!blip.gameObject.activeSelf) blip.gameObject.SetActive(true);
            blip.rectTransform.anchoredPosition = normalized * _radius;
            blip.rectTransform.localScale = Vector3.one * scale;
        }
    }
}
