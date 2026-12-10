using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.UI
{
    /// <summary>
    /// Construye la jerarquía uGUI del menú principal. No conoce la lógica de navegación:
    /// solo crea elementos y devuelve sus referencias en <see cref="MainMenuView"/>.
    /// </summary>
    public static class MainMenuUIFactory
    {
        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;
        private const float SideMargin = 110f;
        private const float MainPanelWidth = 640f;
        private const float SecondaryPanelWidth = 780f;

        public static MainMenuView Build(Transform parent)
        {
            var view = new MainMenuView();

            var canvasGo = new GameObject("MainMenuCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = 1f;
            if (canvas.worldCamera == null)
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            // Expand escala por el eje más restrictivo: el diseño completo de 1920x1080
            // siempre cabe, sea cual sea la relación de aspecto de la ventana.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            view.Canvas = canvas;
            view.Scaler = scaler;

            var root = (RectTransform)canvasGo.transform;
            BuildVignette(root);
            view.ProfileChip = BuildProfileChip(root);
            BuildMainPanel(root, view);
            view.Settings = BuildSettings(root);
            view.Manual = BuildManual(root);
            view.Credits = BuildCredits(root);
            view.Coop = BuildCoop(root);

            return view;
        }

        public static CanvasGroup BuildFadeOverlay(Transform parent)
        {
            var go = new GameObject("MenuFade", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

            var image = go.AddComponent<Image>();
            image.color = UITheme.Ink;
            image.raycastTarget = true;

            var group = go.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
        }

        private static void BuildVignette(RectTransform root)
        {
            var left = CreateImage(root, "Left Scrim",
                UITheme.HorizontalGradient(UITheme.Ink.WithAlpha(0.95f), UITheme.Ink.WithAlpha(0f)), Color.white);
            Stretch(left.rectTransform);

            var bottom = CreateImage(root, "Bottom Scrim",
                UITheme.VerticalGradient(UITheme.Ink.WithAlpha(0.92f), UITheme.Ink.WithAlpha(0f)), Color.white);
            Stretch(bottom.rectTransform);
        }

        private static RectTransform BuildProfileChip(RectTransform root)
        {
            var chip = CreateImage(root, "Profile Chip", UITheme.Panel, Color.white);
            chip.type = Image.Type.Sliced;
            AnchorTopRight(chip.rectTransform, SideMargin, 54f, 300f, 64f);

            var dot = CreateImage(chip.rectTransform, "Status Dot", UITheme.HexPlate, UITheme.Aether);
            AnchorTopLeft(dot.rectTransform, 20f, 22f, 20f, 20f);

            var title = CreateLabel(chip.rectTransform, "Operator", "OPERADOR 01", 15, UITheme.TextPrimary,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            AnchorTopLeft(title.rectTransform, 48f, 12f, 230f, 20f);

            var resonance = CreateLabel(chip.rectTransform, "Loadout", "PINTURA  ·  LISTA", 12, UITheme.TextMuted,
                TextAnchor.MiddleLeft);
            AnchorTopLeft(resonance.rectTransform, 48f, 33f, 230f, 18f);

            return chip.rectTransform;
        }

        private static void BuildMainPanel(RectTransform root, MainMenuView view)
        {
            var panel = CreateRect(root, "Main Panel");
            panel.anchorMin = new Vector2(0f, 0f);
            panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(0f, 0.5f);
            panel.sizeDelta = new Vector2(MainPanelWidth, -160f);
            panel.anchoredPosition = new Vector2(SideMargin, 0f);

            var group = panel.gameObject.AddComponent<CanvasGroup>();
            view.MainPanel = panel;
            view.MainGroup = group;

            // El contenido vive en un rect de tamaño fijo y se escala para caber en el panel.
            var content = CreateRect(panel, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(620f, 896f);
            panel.gameObject.AddComponent<PanelFit>().Configure(content, new Vector2(640f, 900f));

            // Marca hexagonal de fondo (identidad Paintball Royale)
            var mark = CreateImage(content, "Hex Mark", UITheme.HexOutline, UITheme.Aether.WithAlpha(0.12f));
            Place(mark.rectTransform, 438f, 30f, 154f, 154f);

            var eyebrow = CreateLabel(content, "Eyebrow", "SKYFALL PROTOCOL   //   PAINTBALL ROYALE",
                13, UITheme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
            Place(eyebrow.rectTransform, 0f, 0f, 600f, 20f);
            eyebrow.color = UITheme.TextMuted;

            var accent = CreateImage(content, "Accent", UITheme.White, UITheme.Aether);
            Place(accent.rectTransform, 0f, 28f, 64f, 3f);

            var title = CreateLabel(content, "Title", "SKYFALL", 88, UITheme.TextPrimary,
                TextAnchor.UpperLeft, FontStyle.Bold);
            Place(title.rectTransform, 0f, 44f, 600f, 96f);

            var titleAccent = CreateLabel(content, "Title Accent", "PROTOCOL", 88, UITheme.Aether,
                TextAnchor.UpperLeft, FontStyle.Bold);
            Place(titleAccent.rectTransform, 0f, 132f, 600f, 96f);

            var tagline = CreateLabel(content, "Tagline",
                "Duelo de paintball competitivo en un planeta roto en miles de islas flotantes.",
                18, UITheme.TextPrimary.WithAlpha(0.8f), TextAnchor.UpperLeft);
            tagline.lineSpacing = 1.15f;
            Place(tagline.rectTransform, 0f, 252f, 540f, 64f);

            var divider = CreateImage(content, "Divider", UITheme.White, UITheme.Line);
            Place(divider.rectTransform, 0f, 332f, 540f, 1f);

            view.NewGameButton = MenuButton(content, "01", "JUGAR", 352f);
            view.CoopButton = MenuButton(content, "02", "COOPERATIVO", 414f);
            view.ManualButton = MenuButton(content, "03", "MANUAL", 476f);
            view.SettingsButton = MenuButton(content, "04", "AJUSTES", 538f);
            view.CreditsButton = MenuButton(content, "05", "CRÉDITOS", 600f);
            view.QuitButton = MenuButton(content, "06", "SALIR", 662f);
            view.NavigationButtons = new[]
            {
                view.NewGameButton, view.CoopButton,
                view.ManualButton, view.SettingsButton, view.CreditsButton, view.QuitButton
            };

            view.StatusText = CreateLabel(content, "Status", "SIN PARTIDA PREVIA", 13, UITheme.Gold,
                TextAnchor.MiddleLeft);
            Place(view.StatusText.rectTransform, 0f, 818f, 540f, 20f);

            view.VersionText = CreateLabel(content, "Version", "v0.1.0  ·  PAINTBALL ROYALE", 12, UITheme.TextMuted,
                TextAnchor.MiddleLeft);
            Place(view.VersionText.rectTransform, 0f, 844f, 540f, 18f);

            var build = CreateLabel(content, "Build", "UNITY 6.5  ·  URP 17.5", 10, UITheme.TextMuted.WithAlpha(0.6f),
                TextAnchor.MiddleLeft);
            Place(build.rectTransform, 0f, 866f, 540f, 16f);
        }

        private static SettingsControls BuildSettings(RectTransform root)
        {
            var panel = SecondaryPanel(root, "Settings Panel", "AJUSTES", "PREFERENCIAS DEL JUEGO",
                out RectTransform content);
            var controls = new SettingsControls { Panel = panel };

            Section(content, "AUDIO", 112f);

            SliderRow(content, "Volumen maestro", 146f, 0f, 1f, 0.85f, out controls.Master, out controls.MasterValue);
            SliderRow(content, "Música", 194f, 0f, 1f, 0.7f, out controls.Music, out controls.MusicValue);
            SliderRow(content, "Efectos", 242f, 0f, 1f, 0.85f, out controls.Sfx, out controls.SfxValue);

            var divider1 = CreateImage(content, "Divider 1", UITheme.White, UITheme.Line);
            Place(divider1.rectTransform, 0f, 292f, 688f, 1f);

            Section(content, "CONTROL", 312f);
            SliderRow(content, "Sensibilidad", 346f, 0.25f, 2f, 1f, out controls.Sensitivity,
                out controls.SensitivityValue);

            var divider2 = CreateImage(content, "Divider 2", UITheme.White, UITheme.Line);
            Place(divider2.rectTransform, 0f, 396f, 688f, 1f);

            Section(content, "INTERFAZ", 416f);
            SliderRow(content, "Escala de UI", 450f, 0.8f, 1.25f, 1f, out controls.UIScale,
                out controls.UIScaleValue);
            controls.Subtitles = ToggleRow(content, "Subtítulos", 500f, true);
            controls.ReduceFlashes = ToggleRow(content, "Reducir destellos y sacudidas", 538f, false);

            var divider3 = CreateImage(content, "Divider 3", UITheme.White, UITheme.Line);
            Place(divider3.rectTransform, 0f, 588f, 688f, 1f);

            controls.ResetButton = OutlinedButton(content, "Reset", "RESTABLECER", 0f, 610f, 200f, 42f);

            var note = CreateLabel(content, "Save Note", "Los ajustes se guardan al volver al menú.", 11,
                UITheme.TextMuted.WithAlpha(0.75f), TextAnchor.MiddleLeft);
            Place(note.rectTransform, 0f, 668f, 500f, 18f);

            return controls;
        }

        private static MenuPanel BuildManual(RectTransform root)
        {
            var panel = SecondaryPanel(root, "Manual Panel", "MANUAL DE CAMPO",
                "CONTROLES · PAINTBALL · SALAS ONLINE", out RectTransform content, 960f);

            var container = CreateRect(content, "ManualBody");
            Place(container, 0f, 108f, 868f, 590f);
            GameManualUI.BuildEmbedded(container);
            return panel;
        }

        private static MenuPanel BuildCredits(RectTransform root)
        {
            var panel = SecondaryPanel(root, "Credits Panel", "CRÉDITOS", "EQUIPO SKYFALL PROTOCOL",
                out RectTransform content);

            CreditEntry(content, "DIRECCIÓN Y DISEÑO", "Equipo Skyfall  ·  6toSEM", 116f);
            CreditEntry(content, "PERSONAJE JUGABLE", "Ariana y su locomoción procedural", 196f);
            CreditEntry(content, "MOTOR Y RENDER", "Unity 6.5  ·  Universal Render Pipeline", 276f);
            CreditEntry(content, "MUNDO", "Isla Refugio · Bosque Luminar · Región Invertida · Zona Corrupta", 356f);
            CreditEntry(content, "DOCUMENTACIÓN", "GDD v1.0  ·  29 de octubre de 2026", 436f);

            var line = CreateImage(content, "Divider", UITheme.White, UITheme.Line);
            Place(line.rectTransform, 0f, 530f, 688f, 1f);

            var quote = CreateLabel(content, "Quote",
                "«El cielo no es el límite: es el territorio.»", 18, UITheme.Aether, TextAnchor.MiddleLeft);
            Place(quote.rectTransform, 0f, 560f, 688f, 40f);

            var thanks = CreateLabel(content, "Thanks", "Gracias por explorar el cielo roto.", 13,
                UITheme.TextMuted, TextAnchor.MiddleLeft);
            Place(thanks.rectTransform, 0f, 606f, 688f, 24f);

            return panel;
        }

        private static MenuPanel BuildCoop(RectTransform root)
        {
            var panel = SecondaryPanel(root, "Coop Panel", "COOPERATIVO", "SALA PRIVADA · 2 JUGADORES · POR INTERNET",
                out RectTransform content);
            panel.CharacterColor = CreateImage(content, "Character Portrait", UITheme.White, Color.white);
            Place(panel.CharacterColor.rectTransform, 0f, 116f, 72f, 88f);
            panel.CharacterText = CreateLabel(content, "Character", "", 20, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            Place(panel.CharacterText.rectTransform, 94f, 116f, 550f, 88f);
            panel.PreviousCharacterButton = OutlinedButton(content, "Previous Character", "ANTERIOR", 0, 220, 180, 42);
            panel.NextCharacterButton = OutlinedButton(content, "Next Character", "SIGUIENTE", 200, 220, 180, 42);
            panel.CreateRoomButton = OutlinedButton(content, "Create Room", "CREAR SALA", 0, 290, 230, 42);
            panel.CopyCodeButton = OutlinedButton(content, "Copy Code", "COPIAR CÓDIGO", 250, 290, 230, 42);
            var inputImage = CreateImage(content, "Room Code", UITheme.Field, Color.white);
            Place(inputImage.rectTransform, 0, 352, 230, 46);
            panel.RoomCode = inputImage.gameObject.AddComponent<InputField>();
            var inputText = CreateLabel(inputImage.rectTransform, "Text", "", 20, UITheme.TextPrimary, TextAnchor.MiddleCenter);
            Stretch(inputText.rectTransform);
            var placeholder = CreateLabel(inputImage.rectTransform, "Placeholder", "CÓDIGO DE SALA", 16, UITheme.TextMuted, TextAnchor.MiddleCenter);
            Stretch(placeholder.rectTransform);
            panel.RoomCode.textComponent = inputText;
            panel.RoomCode.placeholder = placeholder;
            panel.RoomCode.characterLimit = 6;
            panel.RoomCode.contentType = InputField.ContentType.Alphanumeric;
            panel.SearchButton = OutlinedButton(content, "Join Room", "UNIRME", 250, 352, 230, 46);
            panel.StatusText = CreateLabel(content, "Room Status", "", 16, UITheme.Aether, TextAnchor.UpperLeft);
            Place(panel.StatusText.rectTransform, 0, 424, 640, 110);
            var hint = CreateLabel(content, "Hint", "Cada jugador elige su personaje en su dispositivo.\nLa partida comienza cuando se conecta el segundo jugador.", 14,
                UITheme.TextMuted, TextAnchor.UpperLeft);
            Place(hint.rectTransform, 0, 550, 640, 65);

            return panel;
        }

        private static MenuPanel SecondaryPanel(RectTransform root, string name, string title, string subtitle,
            out RectTransform content, float panelWidth = SecondaryPanelWidth)
        {
            float contentWidth = panelWidth - 92f;
            var panel = CreateRect(root, name);
            panel.anchorMin = new Vector2(1f, 0f);
            panel.anchorMax = new Vector2(1f, 1f);
            panel.pivot = new Vector2(1f, 0.5f);
            panel.sizeDelta = new Vector2(panelWidth, -160f);
            panel.anchoredPosition = new Vector2(-SideMargin, 0f);

            var background = panel.gameObject.AddComponent<Image>();
            background.sprite = UITheme.Panel;
            background.type = Image.Type.Sliced;

            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            content = CreateRect(panel, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 1f);
            content.anchoredPosition = new Vector2(46f, -42f);
            content.sizeDelta = new Vector2(contentWidth, 700f);
            panel.gameObject.AddComponent<PanelFit>().Configure(content, new Vector2(panelWidth, 778f));

            // Hexagono tenue de identidad en la esquina superior derecha del panel
            var mark = CreateImage(content, "Panel Mark", UITheme.HexOutline, UITheme.Aether.WithAlpha(0.09f));
            Place(mark.rectTransform, contentWidth - 152f, 2f, 118f, 118f);

            var header = CreateLabel(content, "Title", title, 32, UITheme.TextPrimary, TextAnchor.UpperLeft,
                FontStyle.Bold);
            Place(header.rectTransform, 0f, 0f, contentWidth - 168f, 44f);

            var sub = CreateLabel(content, "Subtitle", subtitle, 12, UITheme.TextMuted, TextAnchor.UpperLeft,
                FontStyle.Bold);
            Place(sub.rectTransform, 0f, 44f, contentWidth - 168f, 20f);

            var divider = CreateImage(content, "Divider", UITheme.White, UITheme.Line);
            Place(divider.rectTransform, 0f, 92f, contentWidth, 1f);

            var back = OutlinedButton(content, "Back", "VOLVER", contentWidth - 150f, 0f, 150f, 40f);

            return new MenuPanel
            {
                Root = panel.gameObject,
                Rect = panel,
                Group = group,
                BackButton = back
            };
        }

        private static Button MenuButton(Transform parent, string index, string label, float y)
        {
            var rt = CreateRect(parent, "Button " + label);
            Place(rt, 0f, y, 560f, 56f);

            var background = rt.gameObject.AddComponent<Image>();
            background.sprite = UITheme.Button;
            background.type = Image.Type.Sliced;

            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = InteractiveColors();
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };

            var accent = CreateImage(rt, "Accent", UITheme.White, UITheme.Aether);
            Place(accent.rectTransform, 0f, 13f, 4f, 30f);

            var indexPlate = CreateImage(rt, "Index Plate", UITheme.HexOutline, UITheme.Aether.WithAlpha(0.55f));
            Place(indexPlate.rectTransform, 14f, 13f, 30f, 30f);

            var indexLabel = CreateLabel(rt, "Index", index, 12, UITheme.Aether, TextAnchor.MiddleCenter,
                FontStyle.Bold);
            Place(indexLabel.rectTransform, 14f, 13f, 30f, 30f);

            var text = CreateLabel(rt, "Label", label, 19, UITheme.TextPrimary, TextAnchor.MiddleLeft,
                FontStyle.Bold);
            Place(text.rectTransform, 58f, 0f, 420f, 56f);

            var chevron = CreateLabel(rt, "Chevron", ">", 16, UITheme.AetherDim, TextAnchor.MiddleRight,
                FontStyle.Bold);
            Place(chevron.rectTransform, 496f, 0f, 40f, 56f);

            return button;
        }

        private static Button OutlinedButton(Transform parent, string name, string label, float x, float y,
            float width, float height)
        {
            var rt = CreateRect(parent, name);
            Place(rt, x, y, width, height);

            var background = rt.gameObject.AddComponent<Image>();
            background.sprite = UITheme.Button;
            background.type = Image.Type.Sliced;

            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = InteractiveColors();
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };

            var text = CreateLabel(rt, "Label", label, 12, UITheme.Aether, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(text.rectTransform, 8f, 8f, 0f, 0f);

            return button;
        }

        private static void SliderRow(Transform parent, string label, float y, float min, float max, float value,
            out Slider slider, out Text valueText)
        {
            var caption = CreateLabel(parent, label + " Label", label, 15, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            Place(caption.rectTransform, 0f, y, 280f, 38f);

            slider = CreateSlider(parent, label + " Slider", min, max, value);
            Place((RectTransform)slider.transform, 292f, y + 8f, 286f, 22f);

            valueText = CreateLabel(parent, label + " Value", "", 12, UITheme.Aether, TextAnchor.MiddleRight);
            Place(valueText.rectTransform, 590f, y, 98f, 38f);
        }

        private static Slider CreateSlider(Transform parent, string name, float min, float max, float value)
        {
            var rt = CreateRect(parent, name);
            var slider = rt.gameObject.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.direction = Slider.Direction.LeftToRight;

            var track = CreateImage(rt, "Track", UITheme.Track, Color.white);
            track.rectTransform.anchorMin = new Vector2(0f, 0.25f);
            track.rectTransform.anchorMax = new Vector2(1f, 0.75f);
            track.rectTransform.sizeDelta = Vector2.zero;

            var fillArea = CreateRect(rt, "Fill Area");
            fillArea.anchorMin = new Vector2(0f, 0.25f);
            fillArea.anchorMax = new Vector2(1f, 0.75f);
            fillArea.sizeDelta = new Vector2(-20f, 0f);
            fillArea.anchoredPosition = new Vector2(-5f, 0f);

            var fill = CreateImage(fillArea, "Fill", UITheme.White, UITheme.Aether);
            fill.rectTransform.sizeDelta = new Vector2(10f, 0f);

            var handleArea = CreateRect(rt, "Handle Slide Area");
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.sizeDelta = new Vector2(-20f, 0f);

            var handle = CreateImage(handleArea, "Handle", UITheme.Pill, UITheme.TextPrimary);
            handle.rectTransform.sizeDelta = new Vector2(20f, 0f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.colors = InteractiveColors();
            slider.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            slider.value = value;
            return slider;
        }

        private static Toggle ToggleRow(Transform parent, string label, float y, bool value)
        {
            var rt = CreateRect(parent, label);
            Place(rt, 0f, y, 688f, 30f);

            var toggle = rt.gameObject.AddComponent<Toggle>();
            toggle.transition = Selectable.Transition.ColorTint;
            toggle.colors = InteractiveColors();
            toggle.navigation = new Navigation { mode = Navigation.Mode.Automatic };

            var box = CreateImage(rt, "Box", UITheme.Field, Color.white);
            Place(box.rectTransform, 0f, 3f, 24f, 24f);

            var check = CreateImage(box.rectTransform, "Check", UITheme.Pill, UITheme.Aether);
            Stretch(check.rectTransform, 6f, 6f, 6f, 6f);

            var caption = CreateLabel(rt, "Label", label, 15, UITheme.TextPrimary, TextAnchor.MiddleLeft);
            Place(caption.rectTransform, 38f, 0f, 640f, 30f);

            toggle.targetGraphic = box;
            toggle.graphic = check;
            toggle.isOn = value;
            return toggle;
        }

        private static void Section(Transform parent, string title, float y)
        {
            var label = CreateLabel(parent, "Section " + title, title, 12, UITheme.Aether, TextAnchor.MiddleLeft,
                FontStyle.Bold);
            Place(label.rectTransform, 0f, y, 300f, 20f);
        }

        private static void CreditEntry(Transform parent, string role, string value, float y)
        {
            var roleLabel = CreateLabel(parent, role, role, 11, UITheme.TextMuted, TextAnchor.MiddleLeft,
                FontStyle.Bold);
            Place(roleLabel.rectTransform, 0f, y, 688f, 18f);

            var valueLabel = CreateLabel(parent, role + " Value", value, 17, UITheme.TextPrimary,
                TextAnchor.UpperLeft);
            Place(valueLabel.rectTransform, 0f, y + 20f, 688f, 44f);
        }

        private static ColorBlock InteractiveColors()
        {
            return new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f),
                pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f),
                selectedColor = new Color(1.08f, 1.08f, 1.08f, 1f),
                disabledColor = new Color(1f, 1f, 1f, 0.30f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Text CreateLabel(Transform parent, string name, string value, int size, Color color,
            TextAnchor anchor, FontStyle style = FontStyle.Normal)
        {
            var rt = CreateRect(parent, name);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = UITheme.Font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            return text;
        }

        private static Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var rt = CreateRect(parent, name);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void Stretch(RectTransform rect, float left = 0f, float right = 0f, float top = 0f,
            float bottom = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void AnchorTopLeft(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void AnchorTopRight(RectTransform rect, float right, float top, float width, float height)
        {
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-right, -top);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
