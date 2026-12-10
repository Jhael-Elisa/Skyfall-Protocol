using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Skyfall.UI.PaintballHUD;

namespace Skyfall.Editor.GameModes
{
    public static class GameModeCardPrefabCreator
    {
        [MenuItem("Skyfall/Game Modes/Create GameModeCard Prefab")]
        public static void CreateGameModeCardPrefab()
        {
            GameObject card = new GameObject("GameModeCard");
            var canvas = card.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            card.AddComponent<GraphicRaycaster>();
            
            var rt = card.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(320f, 200f);

            // Background panel
            Image background = PaintballUI.NewImage("Background", rt, PaintballArt.Panel(
                PaintballPalette.NavyBlackElevated.WithAlpha(PaintballPalette.PanelAlphaBase),
                PaintballPalette.Metal.WithAlpha(PaintballPalette.BorderAlpha)), Color.white, true);
            PaintballUI.Stretch(background.rectTransform);

            // Icon
            Image icon = PaintballUI.NewImage("Icon", rt, PaintballArt.GetIcon(PaintballArt.Icon.Star), PaintballPalette.Cyan);
            PaintballUI.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -30f), new Vector2(64f, 64f));

            // Title
            var title = PaintballUI.NewLabel("Title", rt, "TEAM DEATHMATCH", 18, PaintballPalette.TextPrimary,
                TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -100f), new Vector2(280f, 24f));

            // Description
            var description = PaintballUI.NewLabel("Description", rt, "Dos equipos compiten por eliminaciones.", 12, PaintballPalette.TextSecondary,
                TextAlignmentOptions.Center);
            PaintballUI.Place(description.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -20f), new Vector2(280f, 40f));

            // Players
            var players = PaintballUI.NewLabel("Players", rt, "8 JUGADORES", 14, PaintballPalette.Cyan,
                TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(players.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(-80f, 30f), new Vector2(140f, 20f));

            // Duration
            var duration = PaintballUI.NewLabel("Duration", rt, "5 MIN", 14, PaintballPalette.Cyan,
                TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(duration.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(80f, 30f), new Vector2(140f, 20f));

            // Objective
            var objective = PaintballUI.NewLabel("Objective", rt, "30 ELIMINACIONES", 14, PaintballPalette.WarningGlow,
                TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(objective.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 55f), new Vector2(280f, 20f));

            // Select button
            var button = PaintballUI.NewButton(rt, "SelectButton", "SELECCIONAR", PaintballPalette.Cyan, new Vector2(160f, 40f), null, 16f);
            PaintballUI.Place((button.transform as RectTransform), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, -100f), new Vector2(160f, 40f));

            // Selected border
            Image selectedBorder = PaintballUI.NewImage("SelectedBorder", rt, PaintballArt.WhitePixel, PaintballPalette.Cyan);
            PaintballUI.Stretch(selectedBorder.rectTransform, 2f);
            selectedBorder.rectTransform.SetAsFirstSibling();
            selectedBorder.enabled = false;

            // Add GameModeCard component
            var cardComponent = card.AddComponent<Skyfall.GameModes.GameModeCard>();
            
            // Use reflection to set private fields
            var bgField = typeof(Skyfall.GameModes.GameModeCard).GetField("_background", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            bgField?.SetValue(cardComponent, background);
            
            var iconField = typeof(Skyfall.GameModes.GameModeCard).GetField("_icon", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            iconField?.SetValue(cardComponent, icon);
            
            var titleField = typeof(Skyfall.GameModes.GameModeCard).GetField("_title", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            titleField?.SetValue(cardComponent, title);
            
            var descField = typeof(Skyfall.GameModes.GameModeCard).GetField("_description", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            descField?.SetValue(cardComponent, description);
            
            var playersField = typeof(Skyfall.GameModes.GameModeCard).GetField("_players", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            playersField?.SetValue(cardComponent, players);
            
            var durationField = typeof(Skyfall.GameModes.GameModeCard).GetField("_duration", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            durationField?.SetValue(cardComponent, duration);
            
            var objField = typeof(Skyfall.GameModes.GameModeCard).GetField("_objective", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            objField?.SetValue(cardComponent, objective);
            
            var selectBtnField = typeof(Skyfall.GameModes.GameModeCard).GetField("_selectButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            selectBtnField?.SetValue(cardComponent, button);
            
            var borderField = typeof(Skyfall.GameModes.GameModeCard).GetField("_selectedBorder", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            borderField?.SetValue(cardComponent, selectedBorder);
            
            var modeTypeField = typeof(Skyfall.GameModes.GameModeCard).GetField("_modeType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            modeTypeField?.SetValue(cardComponent, Skyfall.GameModes.GameModeType.TeamDeathmatch);

            // Save prefab
            string prefabPath = "Assets/01_Prefabs/UI/GameModeCard.prefab";
            if (!AssetDatabase.IsValidFolder("Assets/01_Prefabs")) AssetDatabase.CreateFolder("Assets", "01_Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/01_Prefabs/UI")) AssetDatabase.CreateFolder("Assets/01_Prefabs", "UI");
            
            PrefabUtility.SaveAsPrefabAsset(card, prefabPath);
            UnityEngine.Object.DestroyImmediate(card);
            Debug.Log("Created GameModeCard prefab at " + prefabPath);
        }
    }
}
