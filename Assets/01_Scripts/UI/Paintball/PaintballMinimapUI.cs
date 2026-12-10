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
        private TextMeshProUGUI _zoneLabel;
        private Image _ring, _background, _grid, _mapTint, _north;
        private RectTransform _northPivot;
        private RectTransform _maskRect;
        private RawImage _mapView;

        private Camera _mapCamera;
        private RenderTexture _mapTexture;
        private Vector3 _mapCenter;
        private bool _mapReady;

        // El mapa se captura una vez (camara cenital -> RenderTexture) y luego solo se desplaza
        // el uvRect de la RawImage. Coste por frame: cero.
        private const int MapTextureSize = 1024;
        private const float MapWorldRadius = 80f;
        private const float MapViewScale = 1.55f;
        private const float MapRecaptureDistance = 45f;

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
            root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0f, 1f);
            root.anchoredPosition = new Vector2(24f, -16f);
            root.sizeDelta = new Vector2(236f, 248f);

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
            PaintballUI.Place(map, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(10f, -10f), new Vector2(216f, 216f));

            // Fondo oscuro (queda visible si el mapa no se pudo capturar)
            _background = PaintballUI.NewImage("Back", map, PaintballArt.Circle,
                PaintballPalette.NavyBlackDeep.WithAlpha(0.95f));
            PaintballUI.Stretch(_background.rectTransform);

            // Máscara circular
            _maskRect = PaintballUI.NewRect("Mask", map);
            PaintballUI.Stretch(_maskRect);
            Image maskImage = _maskRect.gameObject.AddComponent<Image>();
            maskImage.sprite = PaintballArt.Circle;
            maskImage.color = Color.white;
            maskImage.raycastTarget = false;
            var mask = _maskRect.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            // Vista del terreno (se rellena con la captura cenital real)
            var viewGo = new GameObject("MapView", typeof(RectTransform), typeof(RawImage));
            viewGo.transform.SetParent(_maskRect, false);
            _mapView = viewGo.GetComponent<RawImage>();
            _mapView.raycastTarget = false;
            _mapView.color = Color.white;
            RectTransform viewRect = (RectTransform)viewGo.transform;
            viewRect.anchorMin = viewRect.anchorMax = new Vector2(0.5f, 0.5f);
            viewRect.pivot = new Vector2(0.5f, 0.5f);
            viewRect.anchoredPosition = Vector2.zero;
            viewRect.sizeDelta = new Vector2(216f * MapViewScale, 216f * MapViewScale);

            // Tinte azulado para que la paleta del HUD domine sobre el terreno
            _mapTint = PaintballUI.NewImage("MapTint", _maskRect, PaintballArt.Circle,
                PaintballPalette.NavyBlack.WithAlpha(0.28f));
            PaintballUI.Stretch(_mapTint.rectTransform);

            // Rejilla sutil sobre el terreno (referencia tactica)
            _grid = PaintballUI.NewImage("Grid", _maskRect, PaintballArt.WhitePixel,
                PaintballPalette.Cyan.WithAlpha(0.06f), true);
            PaintballUI.Stretch(_grid.rectTransform);
            _grid.type = Image.Type.Tiled;
            _grid.pixelsPerUnitMultiplier = 1f;

            // Anillos de distancia (33% y 66% del radio visible)
            for (int i = 1; i <= 2; i++)
            {
                Image range = PaintballUI.NewImage("Range" + i, _maskRect, PaintballArt.Ring(0.012f),
                    PaintballPalette.Cyan.WithAlpha(0.16f));
                RectTransform rangeRect = range.rectTransform;
                rangeRect.anchorMin = rangeRect.anchorMax = new Vector2(0.5f, 0.5f);
                rangeRect.pivot = new Vector2(0.5f, 0.5f);
                rangeRect.anchoredPosition = Vector2.zero;
                float factor = i / 3f;
                rangeRect.sizeDelta = new Vector2(216f * factor, 216f * factor);
            }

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

            // Marcador de norte: triangulo que orbita el borde del circulo
            _northPivot = PaintballUI.NewRect("Compass", map);
            PaintballUI.Stretch(_northPivot);
            _northPivot.pivot = new Vector2(0.5f, 0.5f);
            _north = PaintballUI.NewIcon("North", _northPivot, PaintballArt.Icon.Triangle,
                PaintballPalette.CyanGlow, 12f);
            _north.rectTransform.anchorMin = _north.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _north.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _north.rectTransform.anchoredPosition = new Vector2(0f, -3f);
            _north.rectTransform.sizeDelta = new Vector2(12f, 9f);

            // Etiqueta de zona
            _zoneLabel = PaintballUI.NewLabel("Zone", Root, "ARENA", 9, PaintballPalette.TextMuted,
                TextAlignmentOptions.Center);
            PaintballUI.Place(_zoneLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 4f), new Vector2(120f, 14f));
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
            _mapReady = false;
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
                _targets = FindObjectsByType<PaintballTarget>(FindObjectsInactive.Exclude);
                _powerUps = FindObjectsByType<PaintballPowerUp>(FindObjectsInactive.Exclude);
            }

            _radius = Mathf.Max(40f, 102f);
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
            _northPivot.localEulerAngles = new Vector3(0f, 0f, rotates ? yaw : 0f);
            _ring.color = PaintballPalette.Cyan.WithAlpha(PaintballPalette.BorderAlpha);

            UpdateMapView(origin, zoom, rotates, yaw);
        }

        /// <summary>
        /// Captura (una sola vez por zona) el terreno desde una camara cenital y desplaza la vista
        /// mediante el uvRect de la RawImage. Sin coste por frame ni busquedas.
        /// </summary>
        private void UpdateMapView(Vector3 origin, float zoom, bool rotates, float yaw)
        {
            if (_mapView == null) return;

            if (!_mapReady ||
                (origin - _mapCenter).sqrMagnitude > MapRecaptureDistance * MapRecaptureDistance)
                CaptureMap(origin);

            float u = 0.5f + (origin.x - _mapCenter.x) / (2f * MapWorldRadius);
            float v = 0.5f + (origin.z - _mapCenter.z) / (2f * MapWorldRadius);
            float span = Mathf.Clamp(zoom * MapViewScale / MapWorldRadius, 0.02f, 1f);
            float half = span * 0.5f;
            u = Mathf.Clamp(u - half, 0f, Mathf.Max(0f, 1f - span));
            v = Mathf.Clamp(v - half, 0f, Mathf.Max(0f, 1f - span));

            _mapView.uvRect = new Rect(u, v, span, span);
            _mapView.rectTransform.localEulerAngles = new Vector3(0f, 0f, rotates ? yaw : 0f);
        }

        private void CaptureMap(Vector3 center)
        {
            if (_mapView == null) return;
            if (_mapCamera == null) CreateMapCamera();
            if (_mapCamera == null) return;

            _mapCenter = center;
            _mapCamera.transform.SetPositionAndRotation(center + Vector3.up * 140f, Quaternion.Euler(90f, 0f, 0f));
            _mapCamera.Render();
            _mapReady = true;
        }

        private void CreateMapCamera()
        {
            var go = new GameObject("PaintballMinimapCamera");
            go.hideFlags = HideFlags.DontSave;
            _mapCamera = go.AddComponent<Camera>();
            _mapCamera.orthographic = true;
            _mapCamera.orthographicSize = MapWorldRadius;
            _mapCamera.nearClipPlane = 0.5f;
            _mapCamera.farClipPlane = 400f;
            _mapCamera.clearFlags = CameraClearFlags.SolidColor;
            _mapCamera.backgroundColor = new Color(0.04f, 0.07f, 0.09f, 1f);
            _mapCamera.cullingMask = ~(1 << 5);
            _mapCamera.enabled = false;
            _mapCamera.allowHDR = false;
            _mapCamera.allowMSAA = false;
            _mapCamera.depth = -100f;

            _mapTexture = new RenderTexture(MapTextureSize, MapTextureSize, 16, RenderTextureFormat.ARGB32)
            {
                name = "PaintballMinimapRT",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false
            };
            _mapTexture.Create();
            _mapCamera.targetTexture = _mapTexture;
            _mapView.texture = _mapTexture;
        }

        private void OnDestroy()
        {
            if (_mapCamera != null)
            {
                _mapCamera.targetTexture = null;
                Destroy(_mapCamera.gameObject);
                _mapCamera = null;
            }
            if (_mapTexture != null)
            {
                _mapTexture.Release();
                Destroy(_mapTexture);
                _mapTexture = null;
            }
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
