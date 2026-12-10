using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Skyfall.UI.PaintballHUD;

namespace Skyfall.Editor.GameModes
{
    public static class GameModeSelectionUIPrefabCreator
    {
        [MenuItem("Skyfall/Game Modes/Create GameModeSelectionUI Prefab Complete")]
        public static void CreateGameModeSelectionUIPrefab()
        {
            GameObject selectionUI = new GameObject("GameModeSelectionUI");
            var canvas = selectionUI.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            selectionUI.AddComponent<GraphicRaycaster>();
            
            var rt = selectionUI.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1280f, 720f);

            // Background overlay
            Image overlay = PaintballUI.NewImage("Overlay", rt, PaintballArt.WhitePixel, new Color(0f, 0f, 0f, 0.8f));
            PaintballUI.Stretch(overlay.rectTransform);

            // Title
            var title = PaintballUI.NewLabel("Title", rt, "SELECCIONAR MODO DE JUEGO", 32, PaintballPalette.TextPrimary,
                TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -40f), new Vector2(800f, 40f));

            // Cards container
            var cardsContainer = PaintballUI.NewRect("CardsContainer", rt);
            PaintballUI.Place(cardsContainer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -40f), new Vector2(1100f, 300f));
            
            var layoutGroup = cardsContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
            layoutGroup.spacing = 20f;
            layoutGroup.padding = new RectOffset(20, 20, 20, 20);
            layoutGroup.childAlignment = TextAnchor.MiddleCenter;
            layoutGroup.childControlWidth = true;
            layoutGroup.childControlHeight = true;
            layoutGroup.childForceExpandWidth = true;
            layoutGroup.childForceExpandHeight = true;

            // Details panel
            var detailsPanel = PaintballUI.NewRect("DetailsPanel", rt);
            PaintballUI.Place(detailsPanel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 80f), new Vector2(1100f, 200f));
            
            Image detailsBg = PaintballUI.NewImage("DetailsBg", detailsPanel, PaintballArt.Panel(
                PaintballPalette.NavyBlackElevated.WithAlpha(PaintballPalette.PanelAlphaBase),
                PaintballPalette.Metal.WithAlpha(PaintballPalette.BorderAlpha)), Color.white, true);
            PaintballUI.Stretch(detailsBg.rectTransform);

            // Selected mode title
            var selectedModeTitle = PaintballUI.NewLabel("SelectedModeTitle", detailsPanel, "TEAM DEATHMATCH", 24, PaintballPalette.TextPrimary,
                TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(selectedModeTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -20f), new Vector2(500f, 30f));

            // Selected mode description
            var selectedModeDescription = PaintballUI.NewLabel("SelectedModeDescription", detailsPanel, "Dos equipos compiten por el mayor numero de eliminaciones.", 14, PaintballPalette.TextSecondary,
                TextAlignmentOptions.Center);
            PaintballUI.Place(selectedModeDescription.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -55f), new Vector2(500f, 40f));

            // Config panel
            var configPanel = PaintballUI.NewRect("ConfigPanel", detailsPanel);
            PaintballUI.Place(configPanel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 20f), new Vector2(800f, 120f));
            
            Image configBg = PaintballUI.NewImage("ConfigBg", configPanel, PaintballArt.Panel(
                PaintballPalette.NavyBlack.WithAlpha(PaintballPalette.PanelAlphaOverlay),
                PaintballPalette.MetalDark.WithAlpha(PaintballPalette.BorderAlphaSubtle)), Color.white, true);
            PaintballUI.Stretch(configBg.rectTransform);

            var configLayout = configPanel.gameObject.AddComponent<HorizontalLayoutGroup>();
            configLayout.spacing = 20f;
            configLayout.padding = new RectOffset(30, 30, 20, 20);
            configLayout.childAlignment = TextAnchor.MiddleCenter;
            configLayout.childControlWidth = true;
            configLayout.childForceExpandWidth = true;

            // Duration slider
            CreateSliderRow(configPanel, "Duración", 1f, 20f, 5f, "MIN", out Slider durationSlider, out TextMeshProUGUI durationValue);
            
            // Score limit slider
            CreateSliderRow(configPanel, "Límite Puntos", 5f, 100f, 30f, "", out Slider scoreLimitSlider, out TextMeshProUGUI scoreLimitValue);
            
            // Team size slider
            CreateSliderRow(configPanel, "Tamaño Equipo", 1f, 8f, 4f, " VS", out Slider teamSizeSlider, out TextMeshProUGUI teamSizeValue);

            // Buttons container
            var buttonsContainer = PaintballUI.NewRect("ButtonsContainer", rt);
            PaintballUI.Place(buttonsContainer, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 40f), new Vector2(600f, 60f));
            
            var btnLayout = buttonsContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
            btnLayout.spacing = 20f;
            btnLayout.childAlignment = TextAnchor.MiddleCenter;
            btnLayout.childControlWidth = true;
            btnLayout.childForceExpandWidth = true;

            // Start match button
            var startButton = PaintballUI.NewButton(buttonsContainer.transform, "StartMatchButton", "INICIAR PARTIDA", PaintballPalette.ShieldGlow, new Vector2(240f, 50f), null, 20f);
            
            // Back button
            var backButton = PaintballUI.NewButton(buttonsContainer.transform, "BackButton", "VOLVER", PaintballPalette.Danger, new Vector2(160f, 50f), null, 18f);

            // Add GameModeSelectionUI component
            var component = selectionUI.AddComponent<Skyfall.GameModes.GameModeSelectionUI>();
            
            // Set fields via reflection
            var containerField = typeof(Skyfall.GameModes.GameModeSelectionUI).GetField("_cardsContainer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            containerField?.SetValue(component, cardsContainer);
            
            var cardPrefabField = typeof(Skyfall.GameModes.GameModeSelectionUI).GetField("_cardPrefab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            cardPrefabField?.SetValue(component, AssetDatabase.LoadAssetAtPath<GameObject>("Assets/01_Prefabs/UI/GameModeCard.prefab"));
            
            var titleField = typeof(Skyfall.GameModes.GameModeSelectionUI).GetField("_selectedModeTitle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            titleField?.SetValue(component, selectedModeTitle);
            
            var descField = typeof(Skyfall.GameModes.GameModeSelectionUI).GetField("_selectedModeDescription", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            descField?.SetValue(component, selectedModeDescription);
            
            var playersField = typeof(Skyfall.GameModes.GameModeSelectionUI).GetField("_selectedModePlayers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            playersField?.SetValue(component, PaintballUI.NewLabel("SelectedModePlayers", detailsPanel, "8 JUGADORES (4 VS 4)", 16, PaintballPalette.Cyan, TextAlignmentOptions.Center, FontStyles.Bold));
            
            var durationField = typeof(Skyfall.GameModes.GameModeSelectionUI).GetField("_selectedModeDuration", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            durationField?.SetValue(component, PaintballUI.NewLabel("SelectedModeDuration", detailsPanel, "5 MINUTOS", 16, PaintballPalette.Cyan, TextAlignmentOptions.Center, FontStyles.Bold));
            
            var objField = typeof(Skyfall.GameModes.GameModeSelectionUI).GetField("_selectedModeObjective", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            objField?.SetValue(component, PaintballUI.NewLabel("SelectedModeObjective", detailsPanel, "ALCANZAR 30 ELIMINACIONES", 16, PaintballPalette.WarningGlow, TextAlignmentOptions.Center, FontStyles.Bold));
            
            var startBtnField = typeof(Skyfall.GameModes.GameModeSelectionUI).GetField("_startMatchButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            startBtnField?.SetValue(component, startButton);
            
            var backBtnField = typeof(Skyfall.GameModes.GameModeSelectionUI).GetField("_backButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            backBtnField?.SetValue(component, backButton);
            
            var configPanelField = typeof(Skyfall.GameModes.GameModeSelectionUI).GetField("_configPanel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            configPanelField?.SetValue(component, configPanel);
            
            var durationSliderField = typeof(Skyfall.GameModes.GameModeSelectionUI).GetField("_durationSlider", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            durationSliderField?.SetValue(component, durationSlider);
            
            var durationValueField = typeof(Skyfall.GameModes.GameModeSelectionUI).GetField("_durationValue", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            durationValueField?.SetValue(component, durationValue);
            
            var scoreLimitSliderField = typeof(Skyfall.GameModes.GameModeSelectionUI).GetField("_scoreLimitSlider", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            scoreLimitSliderField?.SetValue(component, scoreLimitSlider);
            
            var scoreLimitValueField = typeof(Skyfall.GameModes.GameModeSelectionUI).GetField("_scoreLimitValue", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            scoreLimitValueField?.SetValue(component, scoreLimitValue);
            
            var teamSizeSliderField = typeof(Skyfall.GameModes.GameModeSelectionUI).GetField("_teamSizeSlider", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            teamSizeSliderField?.SetValue(component, teamSizeSlider);
            
            var teamSizeValueField = typeof(Skyfall.GameModes.GameModeSelectionUI).GetField("_teamSizeValue", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            teamSizeValueField?.SetValue(component, teamSizeValue);

            // Save prefab
            string prefabPath = "Assets/01_Prefabs/UI/GameModeSelectionUI.prefab";
            PrefabUtility.SaveAsPrefabAsset(selectionUI, prefabPath);
            UnityEngine.Object.DestroyImmediate(selectionUI);
            Debug.Log("Created GameModeSelectionUI prefab at " + prefabPath);
        }

        private static void CreateSliderRow(Transform parent, string label, float min, float max, float defaultValue, string suffix, out Slider slider, out TextMeshProUGUI valueText)
        {
            var row = PaintballUI.NewRect(label + "Row", parent);
            row.sizeDelta = new Vector2(240f, 80f);
            
            var vLayout = row.gameObject.AddComponent<VerticalLayoutGroup>();
            vLayout.spacing = 5f;
            vLayout.childAlignment = TextAnchor.UpperCenter;
            vLayout.childControlWidth = true;
            vLayout.childForceExpandWidth = true;

            var labelText = PaintballUI.NewLabel("Label", row, label, 12, PaintballPalette.TextSecondary, TextAlignmentOptions.Center);
            
            slider = PaintballUI.NewSlider(row, "Slider", min, max, defaultValue, PaintballPalette.Cyan, new Vector2(200f, 20f), null, false);
            
            valueText = PaintballUI.NewLabel("Value", row, defaultValue.ToString("F0") + suffix, 14, PaintballPalette.Cyan, TextAlignmentOptions.Center, FontStyles.Bold);
        }
    }
}
