using System;
using Skyfall.Core;
using Skyfall.Paintball;
using Skyfall.Player.CameraRig;
using Skyfall.Player.Movement;
using Skyfall.Survival;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>Referencias del jugador local que comparten todos los módulos del HUD.</summary>
    public sealed class PaintballHUDContext
    {
        public PaintballShooter Shooter;
        public SurvivalStats Stats;
        public PlayerMotor Motor;
        public SurvivalController Controller;
        public SurvivalHUD LegacyHud;
        public bool IsTrainingScene;

        private Camera _camera;
        private ThirdPersonCameraRig _rig;

        public Camera MainCamera
        {
            get
            {
                if (_camera == null) _camera = Camera.main;
                return _camera;
            }
        }

        public ThirdPersonCameraRig Rig
        {
            get
            {
                if (_rig == null && MainCamera != null) _rig = MainCamera.GetComponent<ThirdPersonCameraRig>();
                return _rig;
            }
        }

        public Transform PlayerTransform => Motor != null ? Motor.transform : (Stats != null ? Stats.transform : null);
    }

    /// <summary>Estadísticas de la partida actual del jugador local, calculadas con eventos reales del tirador.</summary>
    public sealed class PaintballSessionStats
    {
        public int ShotsFired;
        public int ShotsHit;
        public int GrenadesThrown;
        public int PowerUpsCollected;

        /// <summary>Precisión de disparos directos (0-1) o -1 si todavía no se disparó.</summary>
        public float Accuracy => ShotsFired > 0 ? Mathf.Clamp01((float)ShotsHit / ShotsFired) : -1f;

        public void Reset()
        {
            ShotsFired = 0;
            ShotsHit = 0;
            GrenadesThrown = 0;
            PowerUpsCollected = 0;
        }
    }

    /// <summary>
    /// Orquestador del HUD de Paintball Royale. Se crea una única vez por escena de juego (práctica o sala online),
    /// construye los módulos, los enlaza con el jugador local y reenvía los eventos reales del juego a la interfaz.
    /// No contiene lógica de juego ni escribe estado de red.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballHUDController : MonoBehaviour
    {
        public static PaintballHUDController Instance { get; private set; }
        public static bool IsActive => Instance != null;

        /// <summary>True mientras un panel modal del HUD (resultados/ajustes) está abierto; el HUD legacy debe ignorar Esc.</summary>
        public static bool ModalOpen =>
            Instance != null && ((Instance.results != null && Instance.results.IsShowing) ||
                                 (Instance.settings != null && Instance.settings.IsOpen));

        /// <summary>El HUD moderno se usa en la práctica de paintball y en cualquier sala online.</summary>
        public static bool ShouldUseModernHud()
        {
            return SceneManager.GetActiveScene().name == PaintballTutorial.SceneName || OnlineRoom.Active;
        }

        // Eventos reenviados (un único punto de suscripción a los eventos estáticos del juego)
        public event Action<PaintballHitKind> HitConfirmed;
        public event Action KillConfirmed;
        public event Action LocalPlayerDied;
        public event Action<float, ulong> DirectionalDamage;
        public event Action<PaintballMatchPhase> PhaseChanged;

        public PaintballHUDContext Context { get; private set; }
        public PaintballSessionStats Stats { get; } = new PaintballSessionStats();
        public PaintballMatchPhase Phase { get; private set; } = PaintballMatchPhase.Offline;

        public PaintballCrosshair Crosshair => crosshair;
        public PaintballScoreboard Scoreboard => scoreboard;
        public PaintballHealthUI Health => health;
        public PaintballWeaponUI Weapon => weapon;
        public PaintballGrenadeUI Grenades => grenades;
        public PaintballPowerUpUI PowerUps => powerUps;
        public PaintballMinimapUI Minimap => minimap;
        public PaintballNotificationUI Notifications => notifications;
        public PaintballDamageIndicator DamageIndicators => damageIndicators;
        public PaintballResultsUI Results => results;
        public PaintballSettingsUI Settings => settings;

        private Canvas hudCanvas;
        private RectTransform safeHudRoot;
        private RectTransform safeOverlayRoot;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private Canvas overlayCanvas;
        private CanvasGroup hudGroup;

        private PaintballCrosshair crosshair;
        private PaintballScoreboard scoreboard;
        private PaintballHealthUI health;
        private PaintballWeaponUI weapon;
        private PaintballGrenadeUI grenades;
        private PaintballPowerUpUI powerUps;
        private PaintballMinimapUI minimap;
        private PaintballNotificationUI notifications;
        private PaintballDamageIndicator damageIndicators;
        private PaintballResultsUI results;
        private PaintballSettingsUI settings;

        private bool countdownLock;
        private bool bound;
        private bool settingsWasOpen;
        private float lastUiScale = -1f;

        /// <summary>Crea (o reutiliza) el HUD si la escena actual es de paintball. Devuelve null en otros modos.</summary>
        public static PaintballHUDController EnsureFor(SurvivalController controller, SurvivalHUD legacyHud, PaintballShooter shooter)
        {
            if (!ShouldUseModernHud() || controller == null) return null;

            if (Instance != null)
            {
                Instance.Rebind(controller, legacyHud, shooter);
                return Instance;
            }

            var go = new GameObject("PaintballHUD");
            var hud = go.AddComponent<PaintballHUDController>();
            try
            {
                hud.Build(controller, legacyHud, shooter);
            }
            catch (Exception exception)
            {
                go.SetActive(false);
                Destroy(go);
                Debug.LogException(exception, controller);
                return null;
            }
            Instance = hud;
            legacyHud?.UseModernPaintballPresentation();
            return hud;
        }

        // ------------------------------------------------------------------ construcción

        private void Build(SurvivalController controller, SurvivalHUD legacyHud, PaintballShooter shooter)
        {
            PaintballUI.EnsureEventSystem();

            Context = new PaintballHUDContext
            {
                Shooter = shooter,
                Stats = controller.Stats,
                Motor = controller.GetComponent<PlayerMotor>(),
                Controller = controller,
                LegacyHud = legacyHud,
                IsTrainingScene = SceneManager.GetActiveScene().name == PaintballTutorial.SceneName
            };

            hudCanvas = PaintballUI.NewCanvas("PaintballHUD_Canvas", 35, false, transform);
            hudGroup = hudCanvas.gameObject.AddComponent<CanvasGroup>();
            hudGroup.blocksRaycasts = false;
            hudGroup.interactable = false;
            Transform root = hudCanvas.transform;
            safeHudRoot = PaintballUI.NewRect("SafeHUD", root);

            // Sobre el hotbar del modo supervivencia (Valle) el bloque central sube para no solaparse.
            float lift = !Context.IsTrainingScene && legacyHud != null ? 124f : 0f;

            crosshair = PaintballCrosshair.Build(root);
            scoreboard = PaintballScoreboard.Build(safeHudRoot);
            health = PaintballHealthUI.Build(safeHudRoot, !Context.IsTrainingScene);
            weapon = PaintballWeaponUI.Build(safeHudRoot);
            grenades = PaintballGrenadeUI.Build(safeHudRoot, lift);
            powerUps = PaintballPowerUpUI.Build(safeHudRoot);
            minimap = PaintballMinimapUI.Build(safeHudRoot);
            notifications = PaintballNotificationUI.Build(safeHudRoot);
            damageIndicators = PaintballDamageIndicator.Build(root);

            overlayCanvas = PaintballUI.NewCanvas("PaintballHUD_Overlay", 60, true, transform);
            safeOverlayRoot = PaintballUI.NewRect("SafeOverlay", overlayCanvas.transform);
            results = PaintballResultsUI.Build(safeOverlayRoot);
            settings = PaintballSettingsUI.Build(safeOverlayRoot);

            Bind();
            ApplySettings();
            PaintballHUDSettings.Changed += ApplySettings;
        }

        private void Rebind(SurvivalController controller, SurvivalHUD legacyHud, PaintballShooter shooter)
        {
            Unbind();
            Context.Shooter = shooter;
            Context.Stats = controller.Stats;
            Context.Motor = controller.GetComponent<PlayerMotor>();
            Context.Controller = controller;
            Context.LegacyHud = legacyHud;
            Bind();
            legacyHud?.UseModernPaintballPresentation();
        }

        private void Bind()
        {
            if (bound) return;
            bound = true;

            PaintballProjectile.LocalDirectHit += OnDirectHit;
            OnlinePlayer.EliminationConfirmed += OnEliminationConfirmed;
            OnlinePlayer.LocalPlayerDamaged += OnLocalPlayerDamaged;
            PaintballTarget.ScoreChanged += OnTargetScoreChanged;
            if (Context.Shooter != null)
            {
                Context.Shooter.ShotFired += OnShotFired;
                Context.Shooter.GrenadeThrown += OnGrenadeThrown;
                Context.Shooter.PowerUpGranted += OnPowerUpGranted;
            }
            if (Context.Stats != null) Context.Stats.Died += OnStatsDied;

            crosshair.Bind(this);
            scoreboard.Bind(this);
            health.Bind(this);
            weapon.Bind(this);
            grenades.Bind(this);
            powerUps.Bind(this);
            minimap.Bind(this);
            notifications.Bind(this);
            damageIndicators.Bind(this);
            results.Bind(this);
            settings.Bind(this);
        }

        private void Unbind()
        {
            if (!bound) return;
            bound = false;

            PaintballProjectile.LocalDirectHit -= OnDirectHit;
            OnlinePlayer.EliminationConfirmed -= OnEliminationConfirmed;
            OnlinePlayer.LocalPlayerDamaged -= OnLocalPlayerDamaged;
            PaintballTarget.ScoreChanged -= OnTargetScoreChanged;
            if (Context != null && Context.Shooter != null)
            {
                Context.Shooter.ShotFired -= OnShotFired;
                Context.Shooter.GrenadeThrown -= OnGrenadeThrown;
                Context.Shooter.PowerUpGranted -= OnPowerUpGranted;
            }
            if (Context != null && Context.Stats != null) Context.Stats.Died -= OnStatsDied;

            crosshair.Unbind();
            scoreboard.Unbind();
            health.Unbind();
            weapon.Unbind();
            grenades.Unbind();
            powerUps.Unbind();
            minimap.Unbind();
            notifications.Unbind();
            damageIndicators.Unbind();
            results.Unbind();
            settings.Unbind();
        }

        private void OnDestroy()
        {
            Unbind();
            PaintballHUDSettings.Changed -= ApplySettings;
            if (Instance == this) Instance = null;
            if (countdownLock) GameUIState.BlocksGameplay = false;
        }

        // ------------------------------------------------------------------ actualización

        private void Update()
        {
            PollMatchPhase();

            // Mantiene el bloqueo de entrada durante la cuenta atrás, los resultados y los ajustes.
            bool resultsOpen = results != null && results.IsShowing;
            bool settingsOpen = settings != null && settings.IsOpen;
            if (countdownLock || resultsOpen || settingsOpen) GameUIState.BlocksGameplay = true;
            else if (settingsWasOpen)
            {
                GameUIState.BlocksGameplay = Context.LegacyHud != null && Context.LegacyHud.PanelOpen;
            }
            settingsWasOpen = settingsOpen;

            hudGroup.alpha = resultsOpen ? 0f : 1f;

            float uiScale = PaintballHUDSettings.HudScale;
            if (!Mathf.Approximately(uiScale, lastUiScale) || lastSafeArea != Screen.safeArea ||
                lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                ApplyCanvasScale(uiScale);
        }

        private void PollMatchPhase()
        {
            PaintballMatchPhase phase = PaintballMatch.Phase;
            if (phase == Phase) return;

            PaintballMatchPhase previous = Phase;
            Phase = phase;

            if (phase == PaintballMatchPhase.Countdown) Stats.Reset();

            bool wantLock = phase == PaintballMatchPhase.Countdown;
            if (wantLock && !countdownLock)
            {
                countdownLock = true;
                GameUIState.BlocksGameplay = true;
            }
            else if (!wantLock && countdownLock)
            {
                countdownLock = false;
                bool resultsOpen = results != null && results.IsShowing;
                if (!resultsOpen) GameUIState.BlocksGameplay = Context.LegacyHud != null && Context.LegacyHud.PanelOpen;
            }

            PhaseChanged?.Invoke(phase);
            if (previous != phase && phase == PaintballMatchPhase.Ended) results.ShowFromMatch();
            if (previous == PaintballMatchPhase.Ended && phase != PaintballMatchPhase.Ended) results.Hide();
        }

        // ------------------------------------------------------------------ ajustes

        private void ApplySettings()
        {
            ApplyCanvasScale(PaintballHUDSettings.HudScale);

            float element = PaintballHUDSettings.ElementScale;
            scoreboard.Root.localScale = Vector3.one * element;
            health.Root.localScale = Vector3.one * element;
            weapon.Root.localScale = Vector3.one * element;
            grenades.Root.localScale = Vector3.one * element;
            powerUps.Root.localScale = Vector3.one * element;
            minimap.Root.localScale = Vector3.one * element;
            notifications.Root.localScale = Vector3.one * element;

            scoreboard.SetVisible(PaintballHUDSettings.ShowScoreboard);
            grenades.SetVisible(PaintballHUDSettings.ShowGrenadePanel);
            powerUps.SetVisible(PaintballHUDSettings.ShowPowerUps);
            minimap.SetVisible(PaintballHUDSettings.ShowMinimap);
            notifications.SetVisible(PaintballHUDSettings.ShowNotifications);
            damageIndicators.SetVisible(PaintballHUDSettings.ShowDamageIndicators);
            crosshair.ApplySettings();
        }

        private void ApplyCanvasScale(float uiScale)
        {
            lastUiScale = uiScale;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            lastSafeArea = Screen.safeArea;
            if (lastScreenSize.x <= 0 || lastScreenSize.y <= 0) return;

            Vector2 screenSize = new Vector2(lastScreenSize.x, lastScreenSize.y);
            Rect area = lastSafeArea;
            if (area.width <= 0f || area.height <= 0f) area = new Rect(Vector2.zero, screenSize);
            Vector2 min = new Vector2(area.xMin / screenSize.x, area.yMin / screenSize.y);
            Vector2 max = new Vector2(area.xMax / screenSize.x, area.yMax / screenSize.y);
            SetSafeAnchors(safeHudRoot, min, max);
            SetSafeAnchors(safeOverlayRoot, min, max);
            bool compact = area.width < area.height * 1.35f;
            // On narrow screens, give the scoreboard its own row and stack abilities above the bottom row.
            Vector2 reference = compact ? new Vector2(1160f, 1200f) : new Vector2(1920f, 1080f);
            PaintballUI.ApplyCanvasScale(hudCanvas, uiScale, max - min, reference);
            PaintballUI.ApplyCanvasScale(overlayCanvas, uiScale, max - min, reference);
            float element = PaintballHUDSettings.ElementScale;
            float top = compact ? 32f + scoreboard.Root.sizeDelta.y * element : 16f;
            PlacePanel(minimap.Root, new Vector2(0f, 1f), new Vector2(24f, -top));
            PlacePanel(notifications.Root, Vector2.one, new Vector2(-24f, -top));

            float bottom = Context.IsTrainingScene ? 24f : 148f;
            PlacePanel(health.Root, Vector2.zero, new Vector2(24f, bottom));
            PlacePanel(weapon.Root, new Vector2(1f, 0f), new Vector2(-24f, bottom));
            PlacePanel(grenades.Root, new Vector2(0.5f, 0f),
                new Vector2(0f, bottom + (compact ? 16f + weapon.Root.sizeDelta.y * element : 0f)));
            PlacePanel(powerUps.Root, Vector2.zero,
                new Vector2(24f, bottom + 16f + health.Root.sizeDelta.y * element));
        }

        private static void PlacePanel(RectTransform panel, Vector2 anchor, Vector2 offset)
        {
            panel.anchorMin = panel.anchorMax = anchor;
            panel.pivot = anchor;
            panel.anchoredPosition = offset;
        }

        private static void SetSafeAnchors(RectTransform root, Vector2 min, Vector2 max)
        {
            root.anchorMin = min;
            root.anchorMax = max;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
        }

        // ------------------------------------------------------------------ eventos reales del juego

        private void OnShotFired() => Stats.ShotsFired++;

        private void OnGrenadeThrown() => Stats.GrenadesThrown++;

        private void OnPowerUpGranted(PaintPowerUpType type, float value) => Stats.PowerUpsCollected++;

        private void OnDirectHit(PaintballHitKind kind)
        {
            Stats.ShotsHit++;
            HitConfirmed?.Invoke(kind);
        }

        private void OnEliminationConfirmed(ulong attacker, ulong victim)
        {
            if (!TryGetLocalClientId(out ulong localId)) return;
            if (attacker == localId && victim != localId) KillConfirmed?.Invoke();
        }

        private void OnLocalPlayerDamaged(float damage, ulong attacker) => DirectionalDamage?.Invoke(damage, attacker);

        private void OnStatsDied() => LocalPlayerDied?.Invoke();

        private void OnTargetScoreChanged(int total) => notifications.PostObjective(total);

        public static bool TryGetLocalClientId(out ulong id)
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening)
            {
                id = nm.LocalClientId;
                return true;
            }
            id = 0;
            return false;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Solo QA: abre la pantalla de resultados con las estadísticas reales actuales y un resultado forzado.</summary>
        [ContextMenu("Preview Results (QA)")]
        public void PreviewResults() => results.ShowPreview();
#endif
    }
}
