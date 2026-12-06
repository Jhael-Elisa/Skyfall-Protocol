using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.Environment
{
    public static class DayNightCycleUISetup
    {
        [MenuItem("Tools/Skyfall/Crear UI Reloj Día/Noche", false, 100)]
        public static void CreateDayNightClockUI()
        {
            // Buscar o crear DayNightCycle
            var cycle = Object.FindAnyObjectByType<DayNightCycle>();
            if (cycle == null)
            {
                var go = new GameObject("TimeOfDayManager");
                cycle = go.AddComponent<DayNightCycle>();
                Debug.Log("[DayNightCycleUISetup] Creado TimeOfDayManager con DayNightCycle.");
            }

            // Crear Canvas para el reloj
            var canvasGO = new GameObject("DayNightClockCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            // Panel contenedor (esquina superior izquierda)
            var panelGO = new GameObject("ClockPanel", typeof(RectTransform), typeof(Image));
            panelGO.transform.SetParent(canvasGO.transform, false);
            var panelRect = panelGO.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0, 1);
            panelRect.anchorMax = new Vector2(0, 1);
            panelRect.pivot = new Vector2(0, 1);
            panelRect.anchoredPosition = new Vector2(20, -20);
            panelRect.sizeDelta = new Vector2(220, 100);
            var panelImg = panelGO.GetComponent<Image>();
            panelImg.color = new Color(0, 0, 0, 0.5f);
            panelImg.type = Image.Type.Sliced;

            // Layout vertical
            var layout = panelGO.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 4;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            // Fila 1: Hora grande
            var timeGO = CreateText(panelGO.transform, "TimeText", "08:00", 36, FontStyle.Bold, TextAnchor.MiddleCenter);
            timeGO.GetComponent<RectTransform>().sizeDelta = new Vector2(200, 44);

            // Fila 2: Fase
            var phaseGO = CreateText(panelGO.transform, "PhaseText", "Amanecer", 14, FontStyle.Normal, TextAnchor.MiddleCenter);
            phaseGO.GetComponent<RectTransform>().sizeDelta = new Vector2(200, 20);
            
            // Fila 3: Día
            var dayGO = CreateText(panelGO.transform, "DayText", "Día 1", 14, FontStyle.Normal, TextAnchor.MiddleCenter);
            dayGO.GetComponent<RectTransform>().sizeDelta = new Vector2(200, 20);

            // Fila 4: Barra de progreso
            var sliderGO = new GameObject("DayProgress", typeof(RectTransform), typeof(Slider), typeof(Image));
            sliderGO.transform.SetParent(panelGO.transform, false);
            var slider = sliderGO.GetComponent<Slider>();
            sliderGO.GetComponent<RectTransform>().sizeDelta = new Vector2(200, 8);
            slider.minValue = 0f; slider.maxValue = 1f; slider.value = 0f;
            slider.transition = Selectable.Transition.None;

            // Background del slider
            var bgImg = sliderGO.GetComponent<Image>();
            bgImg.color = new Color(1, 1, 1, 0.2f);
            bgImg.type = Image.Type.Filled;
            bgImg.fillMethod = Image.FillMethod.Horizontal;

            // Fill area
            var fillArea = new GameObject("Fill Area", typeof(RectTransform), typeof(Image));
            fillArea.transform.SetParent(sliderGO.transform, false);
            var fillImg = fillArea.GetComponent<Image>();
            fillImg.color = new Color(1f, 0.8f, 0.2f, 0.9f); // Dorado
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            slider.fillRect = fillArea.GetComponent<RectTransform>();

            // Handle area (oculto)
            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGO.transform, false);
            handleArea.GetComponent<RectTransform>().sizeDelta = new Vector2(-20, 0);
            slider.handleRect = handleArea.GetComponent<RectTransform>();

            // Añadir componente UI al canvas
            var ui = canvasGO.AddComponent<DayNightCycleUI_Legacy>();

            // Asignar referencias via SerializedObject
            var so = new SerializedObject(ui);
            so.FindProperty("dayNightCycle").objectReferenceValue = cycle;
            so.FindProperty("timeText").objectReferenceValue = timeGO.GetComponent<Text>();
            so.FindProperty("phaseText").objectReferenceValue = phaseGO.GetComponent<Text>();
            so.FindProperty("dayText").objectReferenceValue = dayGO.GetComponent<Text>();
            so.FindProperty("dayProgressSlider").objectReferenceValue = slider;
            so.ApplyModifiedProperties();

            // Seleccionar en hierarchy
            Selection.activeGameObject = canvasGO;
            Debug.Log("[DayNightCycleUISetup] UI del reloj creada en DayNightClockCanvas. Asigna los Materials y la luz en TimeOfDayManager.");
        }

        private static GameObject CreateText(Transform parent, string name, string text, int fontSize, FontStyle style, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.text = text;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.alignment = anchor;
            t.color = Color.white;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 10;
            t.resizeTextMaxSize = 40;
            return go;
        }
    }
}