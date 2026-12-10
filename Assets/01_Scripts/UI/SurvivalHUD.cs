using System;
using Skyfall.Core;
using Skyfall.Paintball;
using Skyfall.Survival;
using Skyfall.UI.PaintballHUD;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Skyfall.UI
{
    /// <summary>
    /// Interfaz del bucle de supervivencia: barras de salud, hambre y sed, barra rápida de cinco
    /// ranuras, objetivo, avisos, mochila (Tab), pausa (Esc) y pantalla de caída. Se construye en
    /// runtime para que la escena no dependa de un Canvas maquetado a mano.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SurvivalHUD : MonoBehaviour
    {
        private sealed class SlotView
        {
            public Image Accent;
            public Text Key;
            public Text Name;
            public Text Count;
        }

        private const float ToastDuration = 2.4f;

        private SurvivalController owner;
        private SurvivalStats stats;
        private Inventory inventory;
        private PaintballShooter paintShooter;

        private Image healthFill, hungerFill, thirstFill;
        private Text healthValue, hungerValue, thirstValue;
        private Text objectiveText;
        private Text toastText;
        private CanvasGroup toastGroup;
        private float toastTimer;
        private Image vignette;

        private GameObject crosshairRoot;
        private RectTransform legacyCombatLayer;

        public void UseModernPaintballPresentation()
        {
            if (legacyCombatLayer != null)
                legacyCombatLayer.gameObject.SetActive(false);
        }
        private readonly RectTransform[] crosshairPips = new RectTransform[4];
        private readonly RectTransform[] crosshairPipBorders = new RectTransform[4];
        private readonly Image[] crosshairPipImages = new Image[4];
        private Image crosshairCenterDot;
        private float crosshairDisplayedGap = 15f;
        private CanvasGroup hitmarkerGroup;
        private float hitmarkerTimer;

        private Image paintColorSwatch;
        private Image paintAmmoFill;
        private Text paintAmmoText;
        private Text paintGrenadeText;
        private Text paintBuffText;
        private Text paintStatusText;
        private Text paintScoreText;
        private bool tutorialCombatHud;
        private Image tutorialHealthFill, tutorialShieldFill;
        private Text tutorialHealthText, tutorialShieldText, tutorialScoreText, tutorialClockText;
        private Text tutorialGrenadeText, tutorialBoostText, tutorialShieldAbilityText;
        private Text tutorialAmmoText;
        private Image tutorialAmmoFill;
        private readonly Image[] radarBlips = new Image[24];
        private PaintballTarget[] radarTargets;
        private RectTransform radarCenter;

        private readonly SlotView[] hotbar = new SlotView[Inventory.HotbarSize];
        private readonly SlotView[] bag = new SlotView[Inventory.SlotCount];

        private GameObject bagPanel;
        private GameObject pausePanel;
        private GameObject deathPanel;
        private GameManualView manualView;
        private Action deathAction;

        private bool bagOpen;
        private bool pauseOpen;
        private bool manualOpen;
        private bool manualOpenedFromPause;
        private bool deathOpen;

        /// <summary>True si el HUD heredado tiene abierto un panel que bloquea el juego (pausa, bolsa, manual o muerte).</summary>
        public bool PanelOpen => bagOpen || pauseOpen || manualOpen || deathOpen;

        private int shownHealth = -1, shownHunger = -1, shownThirst = -1;
        private int lastWood = -1, lastStone = -1, lastStage = -1;

        public static SurvivalHUD Ensure(SurvivalController controller)        {
            SurvivalHUD existing = FindAnyObjectByType<SurvivalHUD>();
            if (existing != null)
            {
                existing.owner = controller;
                return existing;
            }

            var root = new GameObject("SurvivalHUD",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster),
                typeof(SurvivalHUD));

            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;

            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f) / Mathf.Clamp(GameSettings.UIScale, 0.8f, 1.25f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var hud = root.GetComponent<SurvivalHUD>();
            hud.owner = controller;
            hud.Build();
            return hud;
        }

        public void Bind(SurvivalStats survivalStats, Inventory bag)
        {
            if (inventory != null) inventory.Changed -= RefreshSlots;

            stats = survivalStats;
            inventory = bag;

            if (inventory != null) inventory.Changed += RefreshSlots;
            RefreshSlots();
        }

        public void BindPaintball(PaintballShooter shooter)
        {
            paintShooter = shooter;
            PaintballProjectile.LocalShotLanded -= OnLocalShotLanded;
            PaintballProjectile.LocalShotLanded += OnLocalShotLanded;
        }

        private void OnLocalShotLanded(bool hitTarget)
        {
            if (!hitTarget) return;
            hitmarkerTimer = 0.22f;
            if (hitmarkerGroup != null) hitmarkerGroup.alpha = 1f;
        }

        public void Toast(string message)
        {
            if (toastText == null || toastGroup == null) return;
            toastText.text = message;
            toastGroup.alpha = 1f;
            toastTimer = ToastDuration;
        }

        public void ShowDeath(Action respawn)
        {
            deathAction = respawn;
            deathOpen = true;
            if (deathPanel != null) deathPanel.SetActive(true);
            ApplyBlocking();
        }

        public void HideDeath()
        {
            deathOpen = false;
            if (deathPanel != null) deathPanel.SetActive(false);
            ApplyBlocking();
        }

        private void Build()
        {
            EnsureEventSystem();

            var root = (RectTransform)transform;
            tutorialCombatHud = SceneManager.GetActiveScene().name == PaintballTutorial.SceneName;

            vignette = NewImage("Vignette", root, UITheme.White, new Color(0.55f, 0.04f, 0.04f, 0f));
            FullScreen(vignette.rectTransform);

            legacyCombatLayer = NewRect("LegacyCombat", root);
            FullScreen(legacyCombatLayer);
            if (tutorialCombatHud)
                BuildTutorialCombatHUD(legacyCombatLayer);
            else
            {
                BuildVitals(legacyCombatLayer);
                BuildObjective(root);
                BuildHelpChip(root);
                BuildHotbar(root);
                BuildPaintballHUD(legacyCombatLayer);
            }
            BuildCrosshair(legacyCombatLayer);
            BuildToast(root);

            bagPanel = BuildBag(root);
            pausePanel = BuildPause(root);
            deathPanel = BuildDeath(root);
            manualView = GameManualUI.BuildModal(root, CloseManual);

            bagPanel.SetActive(false);
            pausePanel.SetActive(false);
            deathPanel.SetActive(false);
            manualView.Root.SetActive(false);
        }

        private void BuildVitals(RectTransform root)
        {
            Image panel = NewImage("Vitals", root, UITheme.Panel, Color.white, true);
            Place(panel.rectTransform, Vector2.zero, Vector2.zero, new Vector2(24f, 24f), new Vector2(352f, 148f));

            string[] labels = { "SALUD", "HAMBRE", "SED" };
            Color[] colors =
            {
                new Color(0.90f, 0.42f, 0.42f),
                UITheme.Gold,
                UITheme.Aether
            };
            var fills = new Image[3];
            var values = new Text[3];

            for (int i = 0; i < 3; i++)
            {
                float y = -16f - i * 42f;

                Text label = NewLabel($"Label{i}", panel.transform, labels[i], 14, UITheme.TextMuted, TextAnchor.MiddleLeft);
                Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, y), new Vector2(92f, 22f));

                Text value = NewLabel($"Value{i}", panel.transform, "100", 16, UITheme.TextPrimary, TextAnchor.MiddleRight);
                Place(value.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, y), new Vector2(50f, 22f));
                values[i] = value;

                Image track = NewImage($"Track{i}", panel.transform, UITheme.Track, Color.white, true);
                Place(track.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(112f, y - 3f), new Vector2(190f, 16f));

                Image fill = NewImage("Fill", track.transform, UITheme.White, colors[i]);
                Stretch(fill.rectTransform, 2f);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = (int)Image.OriginHorizontal.Left;
                fill.fillAmount = 1f;
                fills[i] = fill;
            }

            healthFill = fills[0];
            hungerFill = fills[1];
            thirstFill = fills[2];
            healthValue = values[0];
            hungerValue = values[1];
            thirstValue = values[2];
        }

        private void BuildObjective(RectTransform root)
        {
            Image panel = NewImage("Objective", root, UITheme.Panel, Color.white, true);
            Place(panel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -22f), new Vector2(900f, 58f));

            objectiveText = NewLabel("ObjectiveText", panel.transform, string.Empty, 19, UITheme.TextPrimary,
                TextAnchor.MiddleCenter);
            Stretch(objectiveText.rectTransform, 16f);
        }

        private void BuildHelpChip(RectTransform root)
        {
            Image chip = NewImage("HelpChip", root, UITheme.Panel, Color.white, true);
            Place(chip.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -22f), new Vector2(236f, 46f));

            Image keyBadge = NewImage("KeyBadge", chip.transform, UITheme.Button, Color.white, true);
            Place(keyBadge.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(12f, 0f), new Vector2(48f, 28f));

            Text keyText = NewLabel("Key", keyBadge.transform, "H / F1", 12, UITheme.Aether, TextAnchor.MiddleCenter);
            keyText.fontStyle = FontStyle.Bold;
            Stretch(keyText.rectTransform, 2f);

            Text label = NewLabel("HelpLabel", chip.transform, "Manual y controles", 14, UITheme.TextPrimary,
                TextAnchor.MiddleLeft);
            Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(70f, 0f), new Vector2(154f, 28f));
        }

        private void BuildHotbar(RectTransform root)
        {
            const float size = 88f;
            const float gap = 10f;
            float width = Inventory.HotbarSize * size + (Inventory.HotbarSize - 1) * gap;

            var bar = NewRect("Hotbar", root);
            Place(bar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(width, size));

            for (int i = 0; i < Inventory.HotbarSize; i++)
            {
                hotbar[i] = BuildSlot(bar, $"Slot{i + 1}", i * (size + gap), size, $"{i + 1}");
            }
        }

        private SlotView BuildSlot(Transform parent, string name, float x, float size, string key)
        {
            Image background = NewImage(name, parent, UITheme.Panel, Color.white, true);
            Place(background.rectTransform, Vector2.zero, Vector2.zero, new Vector2(x, 0f), new Vector2(size, size));

            var view = new SlotView();

            Image accent = NewImage("Accent", background.transform, UITheme.White, new Color(1f, 1f, 1f, 0.08f));
            accent.rectTransform.anchorMin = new Vector2(0f, 0f);
            accent.rectTransform.anchorMax = new Vector2(0f, 1f);
            accent.rectTransform.pivot = new Vector2(0f, 0.5f);
            accent.rectTransform.anchoredPosition = Vector2.zero;
            accent.rectTransform.sizeDelta = new Vector2(6f, -16f);
            view.Accent = accent;

            Text keyLabel = NewLabel("Key", background.transform, key, 13, UITheme.TextMuted, TextAnchor.UpperLeft);
            Place(keyLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -6f), new Vector2(28f, 20f));
            view.Key = keyLabel;

            Text itemName = NewLabel("Name", background.transform, "—", 13, UITheme.TextMuted, TextAnchor.MiddleCenter);
            itemName.rectTransform.anchorMin = Vector2.zero;
            itemName.rectTransform.anchorMax = Vector2.one;
            itemName.rectTransform.offsetMin = new Vector2(10f, 18f);
            itemName.rectTransform.offsetMax = new Vector2(-8f, -20f);
            itemName.horizontalOverflow = HorizontalWrapMode.Wrap;
            view.Name = itemName;

            Text count = NewLabel("Count", background.transform, string.Empty, 15, UITheme.TextPrimary, TextAnchor.LowerRight);
            Place(count.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-8f, 5f), new Vector2(48f, 20f));
            view.Count = count;

            return view;
        }

        private void BuildToast(RectTransform root)
        {
            Image panel = NewImage("Toast", root, UITheme.Panel, Color.white, true);
            Place(panel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 132f), new Vector2(640f, 46f));
            toastGroup = panel.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;

            toastText = NewLabel("ToastText", panel.transform, string.Empty, 18, UITheme.TextPrimary,
                TextAnchor.MiddleCenter);
            Stretch(toastText.rectTransform, 12f);
        }

        private void BuildPaintballHUD(RectTransform root)
        {
            Image panel = NewImage("PaintballWidget", root, UITheme.Panel, Color.white, true);
            Place(panel.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 24f), new Vector2(356f, 152f));

            paintColorSwatch = NewImage("ColorSwatch", panel.transform, UITheme.Pill, PaintSplatManager.Palette[0]);
            Place(paintColorSwatch.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -16f), new Vector2(22f, 22f));

            Text header = NewLabel("Header", panel.transform, "PAINTBALL ROYALE", 13, UITheme.TextMuted, TextAnchor.MiddleLeft);
            header.fontStyle = FontStyle.Bold;
            Place(header.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(46f, -16f), new Vector2(165f, 22f));

            paintScoreText = NewLabel("Score", panel.transform, "Dianas 0", 14, UITheme.Gold, TextAnchor.MiddleRight);
            Place(paintScoreText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-18f, -16f), new Vector2(140f, 22f));

            paintAmmoText = NewLabel("AmmoCount", panel.transform, "40 / 40", 25, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            Place(paintAmmoText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -44f), new Vector2(160f, 32f));

            paintGrenadeText = NewLabel("GrenadeCount", panel.transform, "[G] Granadas: 2/3", 13, UITheme.Aether, TextAnchor.MiddleRight);
            paintGrenadeText.fontStyle = FontStyle.Bold;
            Place(paintGrenadeText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-18f, -48f), new Vector2(175f, 24f));

            paintBuffText = NewLabel("BuffLabel", panel.transform, string.Empty, 12, UITheme.Gold, TextAnchor.MiddleLeft);
            paintBuffText.fontStyle = FontStyle.Bold;
            Place(paintBuffText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -80f), new Vector2(175f, 22f));

            paintStatusText = NewLabel("PaintHint", panel.transform, "[C] Color · [R] Recarga", 12, UITheme.TextMuted, TextAnchor.MiddleRight);
            Place(paintStatusText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-18f, -80f), new Vector2(175f, 22f));

            Image track = NewImage("AmmoTrack", panel.transform, UITheme.Track, Color.white, true);
            Place(track.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(18f, 16f), new Vector2(320f, 16f));

            paintAmmoFill = NewImage("AmmoFill", track.transform, UITheme.White, PaintSplatManager.Palette[0]);
            Stretch(paintAmmoFill.rectTransform, 2f);
            paintAmmoFill.type = Image.Type.Filled;
            paintAmmoFill.fillMethod = Image.FillMethod.Horizontal;
            paintAmmoFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            paintAmmoFill.fillAmount = 1f;
        }

        private void BuildTutorialCombatHUD(RectTransform root)
        {
            Color navy = new Color(0.025f, 0.07f, 0.15f, 0.88f);
            Color blue = new Color(0.16f, 0.68f, 1f);
            Color green = new Color(0.34f, 0.95f, 0.25f);

            Image radar = NewImage("ArenaRadar", root, UITheme.Pill, navy);
            Place(radar.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(32f, -30f), new Vector2(206f, 206f));
            Image radarRim = NewImage("RadarRim", radar.transform, UITheme.Pill, new Color(0.22f, 0.69f, 1f, 0.24f));
            Place(radarRim.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(188f, 188f));
            Image radarFace = NewImage("RadarFace", radar.transform, UITheme.Pill, new Color(0.02f, 0.055f, 0.11f, 0.93f));
            Place(radarFace.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(182f, 182f));
            for (int i = 0; i < 2; i++)
            {
                Image ring = NewImage("RangeRing", radarFace.transform, UITheme.Pill,
                    new Color(0.15f, 0.55f, 0.85f, 0.13f));
                float size = i == 0 ? 120f : 64f;
                Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(size, size));
            }
            radarCenter = NewRect("RadarBlips", radarFace.transform);
            Place(radarCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(176f, 176f));
            for (int i = 0; i < radarBlips.Length; i++)
            {
                radarBlips[i] = NewImage("TargetBlip", radarCenter, UITheme.Pill, new Color(1f, 0.30f, 0.39f));
                Place(radarBlips[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(7f, 7f));
                radarBlips[i].gameObject.SetActive(false);
            }
            Text north = NewLabel("North", radar.transform, "N", 17, Color.white, TextAnchor.MiddleCenter);
            north.fontStyle = FontStyle.Bold;
            Place(north.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -3f), new Vector2(32f, 22f));
            Text player = NewLabel("Player", radarCenter, "▲", 25, blue, TextAnchor.MiddleCenter);
            Place(player.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(30f, 30f));

            Image score = NewImage("TutorialScore", root, UITheme.Panel, navy, true);
            Place(score.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -20f), new Vector2(470f, 94f));
            Image leftAccent = NewImage("BlueAccent", score.transform, UITheme.White, blue);
            Place(leftAccent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0f), new Vector2(5f, 74f));
            Text label = NewLabel("ScoreLabel", score.transform, "ENTRENAMIENTO  ·  DIANAS", 18,
                new Color(0.67f, 0.82f, 1f), TextAnchor.MiddleLeft);
            label.fontStyle = FontStyle.Bold;
            Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -14f), new Vector2(290f, 27f));
            tutorialScoreText = NewLabel("ScoreValue", score.transform, "0 / 0", 38, Color.white, TextAnchor.MiddleLeft);
            tutorialScoreText.fontStyle = FontStyle.Bold;
            Place(tutorialScoreText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(24f, 12f), new Vector2(180f, 46f));
            tutorialClockText = NewLabel("PracticeClock", score.transform, "00:00", 36, Color.white, TextAnchor.MiddleCenter);
            tutorialClockText.fontStyle = FontStyle.Bold;
            Place(tutorialClockText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-18f, 0f), new Vector2(154f, 54f));

            Image help = NewImage("TutorialHelp", root, UITheme.Panel, navy, true);
            Place(help.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -28f), new Vector2(320f, 70f));
            Text helpText = NewLabel("Help", help.transform, "F  DESLIZAR    ·    ENTER  SALIR", 15,
                new Color(0.77f, 0.89f, 1f), TextAnchor.MiddleCenter);
            helpText.fontStyle = FontStyle.Bold;
            Stretch(helpText.rectTransform, 12f);

            Image vitals = NewImage("CombatVitals", root, UITheme.Panel, navy, true);
            Place(vitals.rectTransform, Vector2.zero, Vector2.zero, new Vector2(30f, 28f), new Vector2(340f, 124f));
            BuildCombatVitalRow(vitals.transform, "ESCUDO", blue, 66f, out tutorialShieldFill, out tutorialShieldText);
            BuildCombatVitalRow(vitals.transform, "SALUD", green, 16f, out tutorialHealthFill, out tutorialHealthText);

            RectTransform abilities = NewRect("CombatAbilities", root);
            Place(abilities, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 28f), new Vector2(342f, 112f));
            tutorialGrenadeText = BuildCombatAbility(abilities, -116f, "G", "GRANADA", blue);
            tutorialBoostText = BuildCombatAbility(abilities, 0f, "F", "DESLIZAR", blue);
            tutorialShieldAbilityText = BuildCombatAbility(abilities, 116f, "AUTO", "ESCUDO", new Color(0.72f, 0.86f, 1f));

            Image ammo = NewImage("CombatAmmo", root, UITheme.Panel, navy, true);
            Place(ammo.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-30f, 28f), new Vector2(340f, 126f));
            Image ammoAccent = NewImage("AmmoAccent", ammo.transform, UITheme.White, blue);
            Place(ammoAccent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(5f, 108f));
            Text ammoLabel = NewLabel("AmmoLabel", ammo.transform, "MARCADORA  ·  PAINTBALL", 14,
                new Color(0.69f, 0.82f, 1f), TextAnchor.MiddleLeft);
            ammoLabel.fontStyle = FontStyle.Bold;
            Place(ammoLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -12f), new Vector2(285f, 24f));
            tutorialAmmoText = NewLabel("AmmoValue", ammo.transform, "40 / 40", 40, Color.white, TextAnchor.MiddleRight);
            tutorialAmmoText.fontStyle = FontStyle.Bold;
            Place(tutorialAmmoText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-18f, 0f), new Vector2(230f, 52f));
            Image ammoTrack = NewImage("AmmoTrack", ammo.transform, UITheme.Track, Color.white, true);
            Place(ammoTrack.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(20f, 14f), new Vector2(300f, 8f));
            tutorialAmmoFill = NewImage("AmmoFill", ammoTrack.transform, UITheme.White, blue);
            Stretch(tutorialAmmoFill.rectTransform);
            tutorialAmmoFill.type = Image.Type.Filled;
            tutorialAmmoFill.fillMethod = Image.FillMethod.Horizontal;
        }

        private static void BuildCombatVitalRow(Transform parent, string label, Color color, float y,
            out Image fill, out Text value)
        {
            Text title = NewLabel(label + "Label", parent, label, 15, color, TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            Place(title.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(18f, y + 15f), new Vector2(100f, 24f));
            value = NewLabel(label + "Value", parent, "0", 25, Color.white, TextAnchor.MiddleRight);
            value.fontStyle = FontStyle.Bold;
            Place(value.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-18f, y + 13f), new Vector2(90f, 30f));
            Image track = NewImage(label + "Track", parent, UITheme.Track, Color.white, true);
            Place(track.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(18f, y), new Vector2(302f, 9f));
            fill = NewImage(label + "Fill", track.transform, UITheme.White, color);
            Stretch(fill.rectTransform);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
        }

        private static Text BuildCombatAbility(RectTransform parent, float x, string key, string name, Color color)
        {
            Image card = NewImage(name + "Card", parent, UITheme.Panel,
                new Color(0.025f, 0.07f, 0.15f, 0.9f), true);
            Place(card.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(x, 26f), new Vector2(96f, 86f));
            Image accent = NewImage("Accent", card.transform, UITheme.White, color);
            Place(accent.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(66f, 3f));
            Text value = NewLabel("Value", card.transform, "", 25, Color.white, TextAnchor.MiddleCenter);
            value.fontStyle = FontStyle.Bold;
            Place(value.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 5f), new Vector2(86f, 36f));
            Text caption = NewLabel("Caption", card.transform, name, 12, color, TextAnchor.MiddleCenter);
            caption.fontStyle = FontStyle.Bold;
            Place(caption.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 7f), new Vector2(88f, 18f));
            Text keyLabel = NewLabel("Key", parent, key, 15, Color.white, TextAnchor.MiddleCenter);
            keyLabel.fontStyle = FontStyle.Bold;
            Place(keyLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(x, 1f), new Vector2(32f, 22f));
            return value;
        }

        private void UpdateTutorialCombatHUD()
        {
            tutorialHealthFill.fillAmount = stats.Health01;
            tutorialHealthText.text = Mathf.CeilToInt(stats.Health).ToString();
            tutorialShieldFill.fillAmount = stats.MaxShield > 0f ? stats.Shield / stats.MaxShield : 0f;
            tutorialShieldText.text = Mathf.CeilToInt(stats.Shield).ToString();
            int totalTargets = radarTargets != null ? radarTargets.Length : 0;
            tutorialScoreText.text = $"{PaintballTarget.TotalTargetsHit} / {totalTargets}";
            int elapsed = Mathf.FloorToInt(Time.timeSinceLevelLoad);
            tutorialClockText.text = $"{elapsed / 60:00}:{elapsed % 60:00}";
            tutorialGrenadeText.text = paintShooter != null ? paintShooter.CurrentGrenades.ToString() : "0";
            tutorialBoostText.text = ">>";
            tutorialShieldAbilityText.text = stats.Shield > 0f ? Mathf.CeilToInt(stats.Shield).ToString() : "—";
            if (paintShooter != null)
            {
                tutorialAmmoText.text = paintShooter.IsReloading ? "RECARGA" :
                    $"{paintShooter.CurrentAmmo} / {paintShooter.MaxAmmo}";
                tutorialAmmoFill.fillAmount = paintShooter.IsReloading ? paintShooter.ReloadProgress01 :
                    (paintShooter.MaxAmmo > 0 ? (float)paintShooter.CurrentAmmo / paintShooter.MaxAmmo : 0f);
                tutorialAmmoFill.color = paintShooter.PaintColor;
            }
            if (radarTargets == null)
                radarTargets = FindObjectsByType<PaintballTarget>(FindObjectsInactive.Exclude);
            if (owner == null) return;
            Transform player = owner.transform;
            for (int i = 0; i < radarBlips.Length; i++)
            {
                bool show = i < radarTargets.Length && radarTargets[i] != null;
                radarBlips[i].gameObject.SetActive(show);
                if (!show) continue;
                Vector3 offset = radarTargets[i].transform.position - player.position;
                Vector3 relative = Quaternion.Inverse(player.rotation) * offset;
                Vector2 position = Vector2.ClampMagnitude(new Vector2(relative.x, relative.z) * 0.24f, 76f);
                radarBlips[i].rectTransform.anchoredPosition = position;
            }
        }

        private void BuildCrosshair(RectTransform root)
        {
            RectTransform center = NewRect("PaintCrosshair", root);
            Place(center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104f, 104f));
            crosshairRoot = center.gameObject;

            Image dotBorder = NewImage("DotBorder", center, UITheme.Pill, new Color(0.025f, 0.045f, 0.06f, 0.9f));
            Place(dotBorder.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(10f, 10f));
            Image dotInner = NewImage("DotInner", center, UITheme.Pill, new Color(1f, 1f, 1f, 0.95f));
            Place(dotInner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(6f, 6f));
            crosshairCenterDot = NewImage("Dot", center, UITheme.Pill, Color.white);
            Place(crosshairCenterDot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(3f, 3f));

            Vector2[] sizes =
            {
                new Vector2(3f, 13f), // Top
                new Vector2(3f, 13f), // Bottom
                new Vector2(13f, 3f), // Left
                new Vector2(13f, 3f)  // Right
            };

            for (int i = 0; i < 4; i++)
            {
                Image border = NewImage($"PipBorder{i}", center, UITheme.Pill,
                    new Color(0.025f, 0.045f, 0.06f, 0.9f));
                Place(border.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, sizes[i] + new Vector2(3f, 3f));
                crosshairPipBorders[i] = border.rectTransform;
                Image pip = NewImage($"Pip{i}", center, UITheme.Pill, Color.white);
                Place(pip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, sizes[i]);
                crosshairPips[i] = pip.rectTransform;
                crosshairPipImages[i] = pip;
            }

            RectTransform hitRoot = NewRect("Hitmarker", center);
            Place(hitRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36f, 36f));
            hitmarkerGroup = hitRoot.gameObject.AddComponent<CanvasGroup>();
            hitmarkerGroup.alpha = 0f;
            hitmarkerGroup.blocksRaycasts = false;

            float[] angles = { 45f, -45f, 135f, -135f };
            for (int i = 0; i < 4; i++)
            {
                Image tick = NewImage($"HitTick{i}", hitRoot, UITheme.White, UITheme.Gold);
                Place(tick.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3f, 10f));
                Quaternion rot = Quaternion.Euler(0f, 0f, angles[i]);
                tick.rectTransform.localRotation = rot;
                tick.rectTransform.anchoredPosition = (Vector2)(rot * Vector3.up * 11f);
            }
        }

        private GameObject BuildBag(RectTransform root)
        {
            Image backdrop = NewImage("BagBackdrop", root, UITheme.White, new Color(0f, 0f, 0f, 0.55f));
            FullScreen(backdrop.rectTransform);
            backdrop.raycastTarget = true;

            Image panel = NewImage("BagPanel", backdrop.transform, UITheme.Panel, Color.white, true);
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(900f, 600f));

            Text title = NewLabel("Title", panel.transform, "MOCHILA", 30, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -24f), new Vector2(400f, 40f));

            Text hint = NewLabel("Hint", panel.transform, "Tab para cerrar", 15, UITheme.TextMuted, TextAnchor.MiddleRight);
            Place(hint.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -24f), new Vector2(300f, 40f));

            var grid = NewRect("Grid", panel.transform);
            Place(grid, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -86f), new Vector2(838f, 420f));

            const float slotWidth = 158f;
            const float slotHeight = 96f;
            const float gapX = 12f;
            const float gapY = 12f;

            for (int i = 0; i < Inventory.SlotCount; i++)
            {
                int column = i % 5;
                int row = i / 5;

                Image background = NewImage($"BagSlot{i + 1}", grid, UITheme.Field, Color.white, true);
                Place(background.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(column * (slotWidth + gapX), -row * (slotHeight + gapY)),
                    new Vector2(slotWidth, slotHeight));

                var view = new SlotView();

                Image accent = NewImage("Accent", background.transform, UITheme.White, new Color(1f, 1f, 1f, 0.06f));
                accent.rectTransform.anchorMin = new Vector2(0f, 0f);
                accent.rectTransform.anchorMax = new Vector2(0f, 1f);
                accent.rectTransform.pivot = new Vector2(0f, 0.5f);
                accent.rectTransform.anchoredPosition = Vector2.zero;
                accent.rectTransform.sizeDelta = new Vector2(5f, -14f);
                view.Accent = accent;

                Text itemName = NewLabel("Name", background.transform, "—", 15, UITheme.TextMuted, TextAnchor.MiddleLeft);
                itemName.rectTransform.anchorMin = Vector2.zero;
                itemName.rectTransform.anchorMax = Vector2.one;
                itemName.rectTransform.offsetMin = new Vector2(16f, 26f);
                itemName.rectTransform.offsetMax = new Vector2(-10f, -10f);
                itemName.horizontalOverflow = HorizontalWrapMode.Wrap;
                itemName.verticalOverflow = VerticalWrapMode.Truncate;
                view.Name = itemName;

                Text count = NewLabel("Count", background.transform, string.Empty, 15, UITheme.TextPrimary, TextAnchor.LowerRight);
                Place(count.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f, 8f), new Vector2(60f, 20f));
                view.Count = count;

                bag[i] = view;
            }

            return backdrop.gameObject;
        }

        private GameObject BuildPause(RectTransform root)
        {
            Image backdrop = NewImage("PauseBackdrop", root, UITheme.White, new Color(0f, 0f, 0f, 0.62f));
            FullScreen(backdrop.rectTransform);
            backdrop.raycastTarget = true;

            Image panel = NewImage("PausePanel", backdrop.transform, UITheme.Panel, Color.white, true);
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(470f, 496f));

            Text title = NewLabel("Title", panel.transform, "PAUSA", 36, UITheme.TextPrimary, TextAnchor.MiddleCenter);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(320f, 50f));

            NewButton(panel.transform, "Reanudar", new Vector2(0f, -104f), new Vector2(340f, 54f), ClosePause);
            NewButton(panel.transform, "Manual y controles", new Vector2(0f, -174f), new Vector2(340f, 54f),
                () => OpenManual(fromPause: true));
            NewButton(panel.transform, "Guardar partida", new Vector2(0f, -244f), new Vector2(340f, 54f),
                () => { if (owner != null) owner.SaveGame(true); });
            NewButton(panel.transform, "Salir al menú", new Vector2(0f, -314f), new Vector2(340f, 54f),
                () => { if (owner != null) owner.ReturnToMainMenu(); });

            Text hint = NewLabel("Hint", panel.transform, "Esc para reanudar  ·  H para manual", 15, UITheme.TextMuted, TextAnchor.MiddleCenter);
            Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(360f, 24f));

            return backdrop.gameObject;
        }

        private GameObject BuildDeath(RectTransform root)
        {
            Image backdrop = NewImage("DeathBackdrop", root, UITheme.White, new Color(0f, 0f, 0f, 0.86f));
            FullScreen(backdrop.rectTransform);
            backdrop.raycastTarget = true;

            var panel = NewRect("DeathPanel", backdrop.transform);
            Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 460f));

            Text title = NewLabel("DeathTitle", panel, "HAS CAÍDO", 56, UITheme.Gold, TextAnchor.MiddleCenter);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -40f), new Vector2(880f, 80f));

            Text subtitle = NewLabel("DeathSubtitle", panel,
                "El valle reclama a sus huéspedes. Tus objetos siguen contigo.", 20, UITheme.TextMuted,
                TextAnchor.MiddleCenter);
            Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -130f), new Vector2(880f, 40f));

            NewButton(panel, "Volver al refugio", new Vector2(0f, -220f), new Vector2(320f, 56f),
                () => deathAction?.Invoke());

            return backdrop.gameObject;
        }

        private void Update()
        {
            if (stats == null) return;

            UpdateBars();
            UpdateObjective();
            UpdatePaintballHUD();
            if (tutorialCombatHud) UpdateTutorialCombatHUD();

            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f && toastGroup != null) toastGroup.alpha = 0f;
            }

            UpdateVignette();
            UpdateKeys();
        }

        private void UpdateBars()
        {
            if (healthFill == null) return;
            healthFill.fillAmount = stats.Health01;
            hungerFill.fillAmount = stats.Hunger01;
            thirstFill.fillAmount = stats.Thirst01;

            int health = Mathf.CeilToInt(stats.Health);
            int hunger = Mathf.CeilToInt(stats.Hunger);
            int thirst = Mathf.CeilToInt(stats.Thirst);

            if (health != shownHealth)
            {
                shownHealth = health;
                healthValue.text = health.ToString();
            }

            if (hunger != shownHunger)
            {
                shownHunger = hunger;
                hungerValue.text = hunger.ToString();
            }

            if (thirst != shownThirst)
            {
                shownThirst = thirst;
                thirstValue.text = thirst.ToString();
            }
        }

        private void UpdateObjective()
        {
            if (inventory == null || objectiveText == null) return;

            int wood = inventory.CountOf("madera");
            int stone = inventory.CountOf("piedra");
            int stage = wood >= 5 && stone >= 3 ? 1 : 0;
            if (stage == lastStage && wood == lastWood && stone == lastStone) return;

            lastWood = wood;
            lastStone = stone;
            lastStage = stage;

            objectiveText.text = stage == 0
                ? $"OBJETIVO  ·  Reúne materiales para el refugio      Madera {wood}/5   ·   Piedra {stone}/3"
                : "OBJETIVO  ·  Explora el valle y sobrevive al anochecer";
        }

        private void UpdateVignette()
        {
            if (vignette == null) return;

            float low = 1f - stats.Health01;
            float pulse = 0f;
            if (low > 0.65f)
            {
                float strength = Mathf.InverseLerp(0.65f, 1f, low);
                pulse = strength * (0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4.2f));
            }

            Color color = vignette.color;
            color.a = Mathf.Lerp(color.a, pulse * 0.30f, Time.unscaledDeltaTime * 6f);
            vignette.color = color;
        }

        private void UpdateKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || deathOpen) return;

            // El HUD moderno de paintball gestiona sus propios modales (resultados/ajustes).
            // Mientras esten abiertos, el HUD heredado no debe abrir la pausa con Esc.
            if (PaintballHUDController.ModalOpen) return;

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (manualOpen) CloseManual();
                else if (bagOpen) CloseBag();
                else if (pauseOpen) ClosePause();
                else OpenPause();
                return;
            }

            bool helpPressed = keyboard.hKey.wasPressedThisFrame || keyboard.f1Key.wasPressedThisFrame;
            if (helpPressed)
            {
                if (manualOpen) CloseManual();
                else OpenManual(fromPause: pauseOpen);
                return;
            }

            if (!pauseOpen && !manualOpen && keyboard.tabKey.wasPressedThisFrame)
            {
                if (bagOpen) CloseBag();
                else OpenBag();
            }
        }

        private void OpenManual(bool fromPause)
        {
            if (manualView == null) return;
            manualOpenedFromPause = fromPause;
            if (bagOpen)
            {
                bagOpen = false;
                bagPanel.SetActive(false);
            }
            if (pauseOpen)
            {
                pauseOpen = false;
                pausePanel.SetActive(false);
            }
            manualOpen = true;
            manualView.Root.SetActive(true);
            ApplyBlocking();
        }

        private void CloseManual()
        {
            if (manualView == null) return;
            manualOpen = false;
            manualView.Root.SetActive(false);
            if (manualOpenedFromPause)
            {
                manualOpenedFromPause = false;
                pauseOpen = true;
                pausePanel.SetActive(true);
            }
            ApplyBlocking();
        }

        private void OpenBag()
        {
            bagOpen = true;
            bagPanel.SetActive(true);
            ApplyBlocking();
        }

        private void CloseBag()
        {
            bagOpen = false;
            bagPanel.SetActive(false);
            ApplyBlocking();
        }

        private void OpenPause()
        {
            pauseOpen = true;
            pausePanel.SetActive(true);
            ApplyBlocking();
        }

        private void ClosePause()
        {
            pauseOpen = false;
            pausePanel.SetActive(false);
            ApplyBlocking();
        }

        private void ApplyBlocking()
        {
            bool blocked = bagOpen || pauseOpen || manualOpen || deathOpen;
            GameUIState.BlocksGameplay = blocked;
            Time.timeScale = blocked && !OnlineRoom.Active ? 0f : 1f;
            Cursor.lockState = blocked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = blocked;
        }

        private void RefreshSlots()
        {
            if (inventory == null) return;

            for (int i = 0; i < hotbar.Length; i++)
                ApplySlot(hotbar[i], inventory.GetSlot(i));

            for (int i = 0; i < bag.Length; i++)
                ApplySlot(bag[i], inventory.GetSlot(i));

            UpdateObjective();
        }

        private static void ApplySlot(SlotView view, InventorySlot slot)
        {
            if (view == null) return;

            if (slot.IsEmpty)
            {
                view.Accent.color = new Color(1f, 1f, 1f, 0.06f);
                view.Name.text = "—";
                view.Name.color = UITheme.TextMuted;
                view.Count.text = string.Empty;
                return;
            }

            view.Accent.color = slot.Item.Tint;
            view.Name.text = slot.Item.DisplayName;
            view.Name.color = UITheme.TextPrimary;
            view.Count.text = slot.Amount > 1 ? "×" + slot.Amount : string.Empty;
        }

        private void UpdatePaintballHUD()
        {
            if (paintShooter == null && owner != null)
                paintShooter = owner.GetComponent<PaintballShooter>();

            bool showCrosshair = !GameUIState.BlocksGameplay && paintShooter != null;
            if (crosshairRoot != null && crosshairRoot.activeSelf != showCrosshair)
                crosshairRoot.SetActive(showCrosshair);

            if (hitmarkerTimer > 0f)
            {
                hitmarkerTimer = Mathf.Max(0f, hitmarkerTimer - Time.unscaledDeltaTime);
                if (hitmarkerGroup != null)
                    hitmarkerGroup.alpha = Mathf.Clamp01(hitmarkerTimer / 0.22f);
            }

            if (paintShooter == null) return;

            Color c = paintShooter.PaintColor;
            if (paintColorSwatch != null) paintColorSwatch.color = c;
            if (crosshairCenterDot != null)
                crosshairCenterDot.color = tutorialCombatHud ? new Color(0.24f, 0.82f, 1f) : c;

            float targetGap = Mathf.Lerp(14f, 30f, paintShooter.SpreadNormalized);
            crosshairDisplayedGap = Mathf.Lerp(crosshairDisplayedGap, targetGap,
                1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            if (crosshairPips[0] != null)
            {
                Vector2[] positions =
                {
                    new Vector2(0f, crosshairDisplayedGap),
                    new Vector2(0f, -crosshairDisplayedGap),
                    new Vector2(-crosshairDisplayedGap, 0f),
                    new Vector2(crosshairDisplayedGap, 0f)
                };
                Color pipColor = tutorialCombatHud ? new Color(0.65f, 0.92f, 1f) : Color.Lerp(Color.white, c, 0.35f);
                for (int i = 0; i < 4; i++)
                {
                    crosshairPips[i].anchoredPosition = positions[i];
                    crosshairPipBorders[i].anchoredPosition = positions[i];
                    crosshairPipImages[i].color = pipColor;
                }
            }

            if (paintAmmoText != null)
            {
                if (paintShooter.IsReloading)
                    paintAmmoText.text = "RECARGANDO…";
                else if (paintShooter.RapidFireRemaining > 0f)
                    paintAmmoText.text = "∞  RÁFAGA";
                else
                    paintAmmoText.text = $"{paintShooter.CurrentAmmo} / {paintShooter.MaxAmmo}";
            }

            if (paintGrenadeText != null)
            {
                paintGrenadeText.text = $"[G/Q] Granadas: {paintShooter.CurrentGrenades}/{paintShooter.MaxGrenades}";
                paintGrenadeText.color = paintShooter.CurrentGrenades > 0 ? UITheme.Aether : UITheme.TextMuted;
            }

            if (paintBuffText != null)
            {
                string buff = paintShooter.ActivePowerUpLabel;
                paintBuffText.text = string.IsNullOrEmpty(buff) ? paintShooter.PaintColorName : buff;
                paintBuffText.color = string.IsNullOrEmpty(buff) ? UITheme.TextMuted : UITheme.Gold;
            }

            if (paintAmmoFill != null)
            {
                paintAmmoFill.color = c;
                paintAmmoFill.fillAmount = paintShooter.IsReloading
                    ? paintShooter.ReloadProgress01
                    : (paintShooter.MaxAmmo > 0 ? (float)paintShooter.CurrentAmmo / paintShooter.MaxAmmo : 0f);
            }

            if (paintStatusText != null)
            {
                paintStatusText.text = OnlineRoom.Active
                    ? "R: Recarga · G: Granada"
                    : "[C] Color · [R] Recarga";
            }

            if (paintScoreText != null)
            {
                if (OnlineRoom.Active && OnlinePlayer.ActivePlayers.Count > 0)
                {
                    int myScore = OnlinePlayer.Local != null ? OnlinePlayer.Local.PaintballScore.Value : 0;
                    int rivalScore = 0;
                    for (int i = 0; i < OnlinePlayer.ActivePlayers.Count; i++)
                    {
                        var p = OnlinePlayer.ActivePlayers[i];
                        if (p != null && p != OnlinePlayer.Local) rivalScore = p.PaintballScore.Value;
                    }
                    paintScoreText.text = $"Marcador {myScore} - {rivalScore}";
                }
                else
                {
                    paintScoreText.text = $"Dianas {PaintballTarget.TotalTargetsHit}";
                }
            }
        }

        private void OnDestroy()
        {
            PaintballProjectile.LocalShotLanded -= OnLocalShotLanded;
            if (inventory != null) inventory.Changed -= RefreshSlots;

            if (Time.timeScale == 0f) Time.timeScale = 1f;
            GameUIState.Reset();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private static Button NewButton(Transform parent, string label, Vector2 position, Vector2 size, Action onClick)
        {
            Image image = NewImage("Button_" + label, parent, UITheme.Button, Color.white, true);
            image.raycastTarget = true;
            Place(image.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), position, size);

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.82f, 0.97f, 0.96f, 1f);
            colors.pressedColor = new Color(0.62f, 0.82f, 0.82f, 1f);
            colors.selectedColor = new Color(0.82f, 0.97f, 0.96f, 1f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            Text text = NewLabel("Label", image.transform, label, 21, UITheme.TextPrimary, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform, 10f);

            button.onClick.AddListener(() => onClick?.Invoke());
            return button;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image NewImage(string name, Transform parent, Sprite sprite, Color color, bool sliced = false)
        {
            RectTransform rect = NewRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sliced && sprite != null) image.type = Image.Type.Sliced;
            return image;
        }

        private static Text NewLabel(string name, Transform parent, string content, int size, Color color,
            TextAnchor anchor)
        {
            RectTransform rect = NewRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = UITheme.Font;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.text = content;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect, float padding = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        private static void FullScreen(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void EnsureEventSystem()
        {
            EventSystem current = EventSystem.current;
            if (current == null)
            {
                var eventSystem = new GameObject("EventSystem", typeof(EventSystem),
                    typeof(InputSystemUIInputModule));
                DontDestroyOnLoad(eventSystem);
                return;
            }

            // Un EventSystem sin módulo de entrada deja los botones sin respuesta.
            if (current.GetComponent<BaseInputModule>() == null)
                current.gameObject.AddComponent<InputSystemUIInputModule>();
        }
    }
}
