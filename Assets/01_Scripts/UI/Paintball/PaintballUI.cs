using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>Utilidades para construir y animar la interfaz del HUD (RectTransform, TMP, sliders, botones).</summary>
    public static class PaintballUI
    {
        private static TMP_FontAsset _font;

        /// <summary>Tipografía deportiva (Oswald Bold) si está disponible; si no, la fuente TMP por defecto.</summary>
        public static TMP_FontAsset Font
        {
            get
            {
                if (_font != null) return _font;
                _font = Resources.Load<TMP_FontAsset>("Fonts & Materials/Oswald Bold SDF");
                if (_font == null) _font = TMP_Settings.defaultFontAsset;
                return _font;
            }
        }

        // ---------------------------------------------------------------- creación

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static Image NewImage(string name, Transform parent, Sprite sprite, Color color, bool sliced = false)
        {
            RectTransform rect = NewRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sliced && sprite != null) image.type = Image.Type.Sliced;
            return image;
        }

        public static Image NewIcon(string name, Transform parent, PaintballArt.Icon icon, Color color, float size)
        {
            Image image = NewImage(name, parent, PaintballArt.GetIcon(icon), color);
            image.preserveAspect = true;
            image.rectTransform.sizeDelta = new Vector2(size, size);
            return image;
        }

        public static TextMeshProUGUI NewLabel(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal)
        {
            RectTransform rect = NewRect(name, parent);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = Font;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.fontStyle = style;
            label.text = text;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.richText = false;
            return label;
        }

        public static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static void Stretch(RectTransform rect, float padding = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        public static Canvas NewCanvas(string name, int sortingOrder, bool raycaster, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (raycaster) go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>Referencia de resolución del Canvas Scaler según la escala global de UI (GameSettings.UIScale).</summary>
        public static void ApplyCanvasScale(Canvas canvas, float uiScale, Vector2 safeFraction, Vector2 referenceSize)
        {
            if (canvas == null) return;
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                // Expand fits the entire reference layout inside the usable screen area.
                float scale = Mathf.Clamp(uiScale, 0.5f, 1.25f);
                scaler.referenceResolution = new Vector2(
                    referenceSize.x / Mathf.Max(0.01f, safeFraction.x),
                    referenceSize.y / Mathf.Max(0.01f, safeFraction.y)) / scale;
            }
        }

        /// <summary>Garantiza un EventSystem con módulo de entrada del Input System (no pisa el existente).</summary>
        public static void EnsureEventSystem()
        {
            EventSystem current = EventSystem.current;
            if (current == null)
            {
                var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                UnityEngine.Object.DontDestroyOnLoad(go);
                return;
            }
            if (current.GetComponent<BaseInputModule>() == null)
                current.gameObject.AddComponent<InputSystemUIInputModule>();
        }

        // ---------------------------------------------------------------- widgets interactivos

        public static Button NewButton(Transform parent, string name, string label, Color accent, Vector2 size,
            Action onClick, float fontSize = 24f)
        {
            Image image = NewImage(name, parent, PaintballArt.Panel(new Color(0.063f, 0.094f, 0.125f, 0.92f), accent), Color.white, true);
            image.raycastTarget = true;
            image.rectTransform.sizeDelta = size;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;

            TextMeshProUGUI text = NewLabel("Label", image.transform, label, fontSize, accent, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, 6f);
            button.onClick.AddListener(() => onClick?.Invoke());
            return button;
        }

        public static Slider NewSlider(Transform parent, string name, float min, float max, float value, Color accent,
            Vector2 size, Action<float> onChanged, bool wholeNumbers = false)
        {
            RectTransform root = NewRect(name, parent);
            root.sizeDelta = size;

            Image track = NewImage("Track", root, PaintballArt.Pill, new Color(1f, 1f, 1f, 0.12f), true);
            track.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(0f, 8f);

            RectTransform fillArea = NewRect("FillArea", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(-16f, 8f);
            Image fill = NewImage("Fill", fillArea, PaintballArt.Pill, accent, true);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.sizeDelta = Vector2.zero;

            RectTransform handleArea = NewRect("HandleArea", root);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(8f, 0f);
            handleArea.offsetMax = new Vector2(-8f, 0f);
            Image handle = NewImage("Handle", handleArea, PaintballArt.Circle, Color.white);
            handle.rectTransform.sizeDelta = new Vector2(20f, 20f);
            handle.raycastTarget = true;

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = wholeNumbers;
            slider.SetValueWithoutNotify(value);
            var nav = slider.navigation;
            nav.mode = Navigation.Mode.None;
            slider.navigation = nav;
            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));
            return slider;
        }

        public static Toggle NewToggle(Transform parent, string name, bool value, Color accent, Action<bool> onChanged)
        {
            RectTransform root = NewRect(name, parent);
            root.sizeDelta = new Vector2(54f, 28f);
            Image back = NewImage("Back", root, PaintballArt.Pill, new Color(1f, 1f, 1f, 0.14f), true);
            back.raycastTarget = true;
            Stretch(back.rectTransform);
            Image knob = NewImage("Knob", root, PaintballArt.Circle, Color.white);
            knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            knob.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            knob.rectTransform.sizeDelta = new Vector2(22f, 22f);

            var toggle = root.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = back;
            toggle.isOn = value;
            var nav = toggle.navigation;
            nav.mode = Navigation.Mode.None;
            toggle.navigation = nav;

            void Refresh(bool on)
            {
                back.color = on ? accent.WithAlpha(0.85f) : new Color(1f, 1f, 1f, 0.14f);
                knob.rectTransform.anchoredPosition = new Vector2(on ? 41f : 13f, 0f);
            }

            Refresh(value);
            toggle.onValueChanged.AddListener(on =>
            {
                Refresh(on);
                onChanged?.Invoke(on);
            });
            return toggle;
        }

        // ---------------------------------------------------------------- animación

        public static float EaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - Mathf.Pow(1f - t, 3f);
        }

        public static float EaseOutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        /// <summary>Escala "punch": sube a (1+amount) y vuelve a 1 durante la animación. t = 0..1.</summary>
        public static float Punch(float t, float amount)
        {
            if (t >= 1f) return 1f;
            return 1f + amount * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * (1f - t * 0.35f);
        }

        /// <summary>Suavizado exponencial independiente del framerate.</summary>
        public static float Damp(float current, float target, float sharpness, float dt)
        {
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-sharpness * dt));
        }

        public static string FormatClock(float seconds)
        {
            int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return string.Concat((total / 60).ToString("00"), ":", (total % 60).ToString("00"));
        }
    }
}
