using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Skyfall.UI.PaintballHUD;

namespace Skyfall.Editor.GameModes
{
    public static class GameModeHUDPanelsCreator
    {
        [MenuItem("Skyfall/Game Modes/Create CTF HUD Panel")]
        public static void CreateCTFPanel()
        {
            GameObject panel = new GameObject("CTFPanel");
            var canvas = panel.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            panel.AddComponent<GraphicRaycaster>();
            
            // Add CanvasScaler for responsive UI
            var scaler = panel.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -120f);
            rt.sizeDelta = new Vector2(400f, 80f);

            // Background
            Image bg = PaintballUI.NewImage("Background", rt, PaintballArt.WhitePixel, PaintballPalette.NavyBlack.WithAlpha(PaintballPalette.PanelAlphaBase));
            PaintballUI.Stretch(bg.rectTransform);

            // Blue flag status
            var blueStatus = PaintballUI.NewLabel("BlueFlagStatus", rt, "EN BASE", 14, PaintballPalette.ShieldGlow, TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(blueStatus.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -10f), new Vector2(150f, 20f));

            var blueCaptures = PaintballUI.NewLabel("BlueCaptures", rt, "0", 24, PaintballPalette.TeamBlue, TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(blueCaptures.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, -5f), new Vector2(80f, 30f));

            var blueIcon = PaintballUI.NewImage("BlueFlagIcon", rt, PaintballArt.WhitePixel, PaintballPalette.TeamBlue);
            PaintballUI.Place(blueIcon.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(180f, 0f), new Vector2(24f, 24f));

            // Red flag status
            var redStatus = PaintballUI.NewLabel("RedFlagStatus", rt, "EN BASE", 14, PaintballPalette.ShieldGlow, TextAlignmentOptions.Right, FontStyles.Bold);
            PaintballUI.Place(redStatus.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -10f), new Vector2(150f, 20f));

            var redCaptures = PaintballUI.NewLabel("RedCaptures", rt, "0", 24, PaintballPalette.TeamRed, TextAlignmentOptions.Right, FontStyles.Bold);
            PaintballUI.Place(redCaptures.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, -5f), new Vector2(80f, 30f));

            var redIcon = PaintballUI.NewImage("RedFlagIcon", rt, PaintballArt.WhitePixel, PaintballPalette.TeamRed);
            PaintballUI.Place(redIcon.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-180f, 0f), new Vector2(24f, 24f));

            // Save prefab
            string prefabPath = "Assets/01_Prefabs/UI/HUD/PF_CTFPanel.prefab";
            if (!AssetDatabase.IsValidFolder("Assets/01_Prefabs/UI/HUD")) 
            {
                if (!AssetDatabase.IsValidFolder("Assets/01_Prefabs/UI")) AssetDatabase.CreateFolder("Assets/01_Prefabs", "UI");
                AssetDatabase.CreateFolder("Assets/01_Prefabs/UI", "HUD");
            }
            PrefabUtility.SaveAsPrefabAsset(panel, prefabPath);
            UnityEngine.Object.DestroyImmediate(panel);
            Debug.Log("Created CTF Panel prefab at " + prefabPath);
        }

        [MenuItem("Skyfall/Game Modes/Create Domination HUD Panel")]
        public static void CreateDominationPanel()
        {
            GameObject panel = new GameObject("DominationPanel");
            var canvas = panel.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            panel.AddComponent<GraphicRaycaster>();
            
            // Add CanvasScaler for responsive UI
            var scaler = panel.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -120f);
            rt.sizeDelta = new Vector2(600f, 80f);

            // Background
            Image bg = PaintballUI.NewImage("Background", rt, PaintballArt.WhitePixel, PaintballPalette.NavyBlack.WithAlpha(PaintballPalette.PanelAlphaBase));
            PaintballUI.Stretch(bg.rectTransform);

            // Point A
            CreatePointUI(rt, "A", -200f, 0f);
            // Point B
            CreatePointUI(rt, "B", 0f, 0f);
            // Point C
            CreatePointUI(rt, "C", 200f, 0f);

            // Scores
            var blueScore = PaintballUI.NewLabel("BlueScore", rt, "0", 20, PaintballPalette.TeamBlue, TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(blueScore.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -10f), new Vector2(80f, 30f));

            var redScore = PaintballUI.NewLabel("RedScore", rt, "0", 20, PaintballPalette.TeamRed, TextAlignmentOptions.Right, FontStyles.Bold);
            PaintballUI.Place(redScore.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -10f), new Vector2(80f, 30f));

            // Save prefab
            string prefabPath = "Assets/01_Prefabs/UI/HUD/PF_DominationPanel.prefab";
            PrefabUtility.SaveAsPrefabAsset(panel, prefabPath);
            UnityEngine.Object.DestroyImmediate(panel);
            Debug.Log("Created Domination Panel prefab at " + prefabPath);
        }

        private static void CreatePointUI(RectTransform parent, string pointId, float xOffset, float yOffset)
        {
            var status = PaintballUI.NewLabel("Point" + pointId + "Status", parent, "NEUTRAL", 12, PaintballPalette.TextMuted, TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(status.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(xOffset, yOffset - 10f), new Vector2(120f, 20f));

            var icon = PaintballUI.NewImage("Point" + pointId + "Icon", parent, PaintballArt.WhitePixel, PaintballPalette.TextMuted);
            PaintballUI.Place(icon.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(xOffset, yOffset + 10f), new Vector2(32f, 32f));
        }

        [MenuItem("Skyfall/Game Modes/Create Last Survivor HUD Panel")]
        public static void CreateLastSurvivorPanel()
        {
            GameObject panel = new GameObject("LastSurvivorPanel");
            var canvas = panel.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            panel.AddComponent<GraphicRaycaster>();
            
            // Add CanvasScaler for responsive UI
            var scaler = panel.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-20f, -120f);
            rt.sizeDelta = new Vector2(280f, 160f);

            // Background
            Image bg = PaintballUI.NewImage("Background", rt, PaintballArt.WhitePixel, PaintballPalette.NavyBlack.WithAlpha(PaintballPalette.PanelAlphaBase));
            PaintballUI.Stretch(bg.rectTransform);

            // Round info
            var roundInfo = PaintballUI.NewLabel("RoundInfo", rt, "RONDA 1 / 1", 16, PaintballPalette.TextPrimary, TextAlignmentOptions.Right, FontStyles.Bold);
            PaintballUI.Place(roundInfo.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -10f), new Vector2(260f, 24f));

            // Blue alive
            var blueAlive = PaintballUI.NewLabel("BlueAlive", rt, "AZUL: 4 VIVOS", 14, PaintballPalette.TeamBlue, TextAlignmentOptions.Right);
            PaintballUI.Place(blueAlive.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 20f), new Vector2(260f, 20f));

            // Red alive
            var redAlive = PaintballUI.NewLabel("RedAlive", rt, "ROJO: 4 VIVOS", 14, PaintballPalette.TeamRed, TextAlignmentOptions.Right);
            PaintballUI.Place(redAlive.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(260f, 20f));

            // Blue rounds
            var blueRounds = PaintballUI.NewLabel("BlueRounds", rt, "RONDAS AZUL: 0", 12, PaintballPalette.TeamBlue, TextAlignmentOptions.Right);
            PaintballUI.Place(blueRounds.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f, -10f), new Vector2(260f, 20f));

            // Red rounds
            var redRounds = PaintballUI.NewLabel("RedRounds", rt, "RONDAS ROJO: 0", 12, PaintballPalette.TeamRed, TextAlignmentOptions.Right);
            PaintballUI.Place(redRounds.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f, -30f), new Vector2(260f, 20f));

            // Spectator status
            var spectatorStatus = PaintballUI.NewLabel("SpectatorStatus", rt, "EN JUEGO", 14, PaintballPalette.ShieldGlow, TextAlignmentOptions.Right, FontStyles.Bold);
            PaintballUI.Place(spectatorStatus.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f, -55f), new Vector2(260f, 20f));

            // Save prefab
            string prefabPath = "Assets/01_Prefabs/UI/HUD/PF_LastSurvivorPanel.prefab";
            PrefabUtility.SaveAsPrefabAsset(panel, prefabPath);
            UnityEngine.Object.DestroyImmediate(panel);
            Debug.Log("Created Last Survivor Panel prefab at " + prefabPath);
        }

        [MenuItem("Skyfall/Game Modes/Create All HUD Panels")]
        public static void CreateAllPanels()
        {
            CreateCTFPanel();
            CreateDominationPanel();
            CreateLastSurvivorPanel();
            Debug.Log("All HUD panels created!");
        }
    }
}
