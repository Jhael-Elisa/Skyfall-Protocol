$content = @"
using Skyfall.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.Interaction
{
    /// <summary>
    /// HUD mínimo para la interacción: muestra "[E] Nombre" al apuntar a un objeto y un aviso
    /// breve al recogerlo. Se construye en runtime para no depender de un Canvas en la escena.
    /// </summary>
    public sealed class InteractionPromptUI : MonoBehaviour
    {
        private const float ToastDuration = 1.6f;

        private static InteractionPromptUI instance;

        private CanvasGroup _group;
        private Text _label;
        private float _toastTimer;

        public static InteractionPromptUI Ensure()
        {
            if (instance != null) return instance;
            instance = FindAnyObjectByType<InteractionPromptUI>();
            if (instance != null) return instance;

            var root = new GameObject("InteractionPrompt",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(InteractionPromptUI));

            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            panel.transform.SetParent(root.transform, false);

            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.11f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(480f, 74f);

            var background = panel.GetComponent<Image>();
            background.sprite = UITheme.Panel;
            background.type = Image.Type.Sliced;
            background.raycastTarget = false;

            var group = panel.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(panel.transform, false);
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(18f, 6f);
            labelRect.offsetMax = new Vector2(-18f, -6f);

            var label = labelGo.GetComponent<Text>();
            label.font = UITheme.Font;
            label.fontSize = 30;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = UITheme.TextPrimary;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            label.supportRichText = true;

            var ui = root.GetComponent<InteractionPromptUI>();
            ui._group = group;
            ui._label = label;
            return ui;
        }

        public void Show(string itemName, bool pickable = true)
        {
            if (_label == null) return;
            string accent = ColorUtility.ToHtmlStringRGB(UITheme.Aether);
            _label.text = pickable ? $"<color=#{accent}>[E]</color> {itemName}" : itemName;
            _toastTimer = 0f;
            SetVisible(true);
        }

        public void Hide()
        {
            _toastTimer = 0f;
            SetVisible(false);
        }

        public void Toast(string message)
        {
            if (_label == null) return;
            _label.text = message;
            _toastTimer = ToastDuration;
            SetVisible(true);
        }

        private void Update()
        {
            if (_toastTimer <= 0f) return;
            _toastTimer -= Time.unscaledDeltaTime;
            if (_toastTimer <= 0f) SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            if (_group == null) return;
            _group.alpha = visible ? 1f : 0f;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
"@
Set-Content "Assets\01_Scripts\Interaction\InteractionPromptUI.cs" -Value $content -Encoding UTF8
Write-Host "Fixed InteractionPromptUI.cs"
