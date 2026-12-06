using System;
using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.UI
{
    /// <summary>
    /// Construye el Manual de Campo interactivo por pestañas (Controles, Paintball, Supervivencia y Online).
    /// Se reutiliza tanto dentro de la partida (<see cref="SurvivalHUD"/>) como en el Menú Principal
    /// (<see cref="MainMenuUIFactory"/>) siguiendo la estética Aether/Ink de <see cref="UITheme"/>.
    /// </summary>
    public sealed class GameManualView
    {
        public GameObject Root;
        public RectTransform CardRect;
        public Button CloseButton;
        public Button[] TabButtons;
        public Image[] TabIndicators;
        public Text[] TabLabels;
        public GameObject[] Pages;
        public int ActiveTab { get; private set; }

        public void SelectTab(int index)
        {
            if (Pages == null || Pages.Length == 0) return;
            index = Mathf.Clamp(index, 0, Pages.Length - 1);
            ActiveTab = index;

            for (int i = 0; i < Pages.Length; i++)
            {
                bool active = i == index;
                if (Pages[i] != null) Pages[i].SetActive(active);
                if (TabIndicators != null && i < TabIndicators.Length && TabIndicators[i] != null)
                    TabIndicators[i].color = active ? UITheme.Aether : new Color(1f, 1f, 1f, 0.08f);
                if (TabLabels != null && i < TabLabels.Length && TabLabels[i] != null)
                    TabLabels[i].color = active ? UITheme.TextPrimary : UITheme.TextMuted;
            }
        }
    }

    public static class GameManualUI
    {
        private readonly struct KeyBindEntry
        {
            public readonly string KeyText;
            public readonly string ActionTitle;
            public readonly string Detail;
            public readonly Color Accent;

            public KeyBindEntry(string keyText, string actionTitle, string detail, Color accent)
            {
                KeyText = keyText;
                ActionTitle = actionTitle;
                Detail = detail;
                Accent = accent;
            }
        }

        private readonly struct GuideCardSpec
        {
            public readonly string Badge;
            public readonly string Title;
            public readonly string Body;
            public readonly Color Accent;

            public GuideCardSpec(string badge, string title, string body, Color accent)
            {
                Badge = badge;
                Title = title;
                Body = body;
                Accent = accent;
            }
        }

        /// <summary>Construye un modal completo a pantalla completa para usar dentro de la partida.</summary>
        public static GameManualView BuildModal(RectTransform root, Action onClose, string closeHint = "Pulsa H, F1 o Esc para cerrar")
        {
            Image backdrop = NewImage("ManualBackdrop", root, UITheme.White, new Color(0.01f, 0.03f, 0.05f, 0.78f));
            backdrop.raycastTarget = true;
            FullScreen(backdrop.rectTransform);

            Image card = NewImage("ManualCard", backdrop.transform, UITheme.Panel, Color.white, true);
            Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1060f, 680f));

            var view = PopulateCard(card.rectTransform, onClose, closeHint, includeCloseButton: true);
            view.Root = backdrop.gameObject;
            view.CardRect = card.rectTransform;
            view.SelectTab(0);
            return view;
        }

        /// <summary>Construye el contenido del manual dentro de un contenedor existente (por ejemplo, el panel secundario del Menú Principal).</summary>
        public static GameManualView BuildEmbedded(RectTransform container)
        {
            var view = PopulateCard(container, null, "Usa las pestañas superiores para explorar cada sistema", includeCloseButton: false);
            view.Root = container.gameObject;
            view.CardRect = container;
            view.SelectTab(0);
            return view;
        }

        private static GameManualView PopulateCard(RectTransform card, Action onClose, string footerHint, bool includeCloseButton)
        {
            var view = new GameManualView();

            float topOffset = includeCloseButton ? -26f : 0f;
            float sidePad = includeCloseButton ? 34f : 0f;
            float innerWidth = (includeCloseButton ? 1060f : card.sizeDelta.x) - sidePad * 2f;

            if (includeCloseButton)
            {
                Text eyebrow = NewLabel("Eyebrow", card, "PROTOCOLO DE ENTRENAMIENTO  //  GUÍA RÁPIDA",
                    12, UITheme.Aether, TextAnchor.MiddleLeft, FontStyle.Bold);
                PlaceTopLeft(eyebrow.rectTransform, sidePad, 22f, 520f, 18f);

                Text title = NewLabel("Title", card, "MANUAL DE CAMPO", 32, UITheme.TextPrimary,
                    TextAnchor.MiddleLeft, FontStyle.Bold);
                PlaceTopLeft(title.rectTransform, sidePad, 42f, 520f, 40f);

                view.CloseButton = NewActionButton(card, "CERRAR", new Vector2(-sidePad, -32f), new Vector2(148f, 42f), onClose);
            }

            float tabsY = includeCloseButton ? 96f : 0f;
            string[] tabTitles =
            {
                "01 · MOVIMIENTO",
                "02 · PAINTBALL",
                "03 · SUPERVIVENCIA",
                "04 · COOPERATIVO"
            };

            view.TabButtons = new Button[tabTitles.Length];
            view.TabIndicators = new Image[tabTitles.Length];
            view.TabLabels = new Text[tabTitles.Length];
            view.Pages = new GameObject[tabTitles.Length];

            const float tabGap = 10f;
            float tabWidth = (innerWidth - tabGap * (tabTitles.Length - 1)) / tabTitles.Length;

            for (int i = 0; i < tabTitles.Length; i++)
            {
                int captured = i;
                float x = sidePad + i * (tabWidth + tabGap);

                Image tabBg = NewImage($"Tab_{i}", card, UITheme.Button, Color.white, true);
                tabBg.raycastTarget = true;
                PlaceTopLeft(tabBg.rectTransform, x, tabsY, tabWidth, 46f);

                var btn = tabBg.gameObject.AddComponent<Button>();
                btn.targetGraphic = tabBg;
                btn.colors = InteractiveColors();
                btn.onClick.AddListener(() => view.SelectTab(captured));

                Text lbl = NewLabel("Label", tabBg.transform, tabTitles[i], includeCloseButton ? 14 : 12,
                    UITheme.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
                Stretch(lbl.rectTransform, 6f);

                Image indicator = NewImage("Indicator", tabBg.transform, UITheme.White, UITheme.Aether);
                indicator.rectTransform.anchorMin = new Vector2(0f, 0f);
                indicator.rectTransform.anchorMax = new Vector2(1f, 0f);
                indicator.rectTransform.pivot = new Vector2(0.5f, 0f);
                indicator.rectTransform.anchoredPosition = Vector2.zero;
                indicator.rectTransform.sizeDelta = new Vector2(-12f, 3f);

                view.TabButtons[i] = btn;
                view.TabIndicators[i] = indicator;
                view.TabLabels[i] = lbl;
            }

            Image divider = NewImage("HeaderDivider", card, UITheme.White, UITheme.Line);
            PlaceTopLeft(divider.rectTransform, sidePad, tabsY + 56f, innerWidth, 1f);

            float bodyTop = tabsY + 70f;
            float bodyHeight = (includeCloseButton ? 680f : card.sizeDelta.y) - bodyTop - (includeCloseButton ? 52f : 28f);

            view.Pages[0] = BuildMovementPage(card, sidePad, bodyTop, innerWidth, bodyHeight);
            view.Pages[1] = BuildPaintballPage(card, sidePad, bodyTop, innerWidth, bodyHeight);
            view.Pages[2] = BuildSurvivalPage(card, sidePad, bodyTop, innerWidth, bodyHeight);
            view.Pages[3] = BuildOnlinePage(card, sidePad, bodyTop, innerWidth, bodyHeight);

            Text footer = NewLabel("FooterHint", card, footerHint, 13, UITheme.TextMuted, TextAnchor.MiddleCenter);
            footer.rectTransform.anchorMin = new Vector2(0f, 0f);
            footer.rectTransform.anchorMax = new Vector2(1f, 0f);
            footer.rectTransform.pivot = new Vector2(0.5f, 0f);
            footer.rectTransform.anchoredPosition = new Vector2(0f, includeCloseButton ? 16f : 0f);
            footer.rectTransform.sizeDelta = new Vector2(-40f, 24f);

            return view;
        }

        private static GameObject BuildMovementPage(RectTransform parent, float x, float y, float width, float height)
        {
            RectTransform page = NewPage("Page_Movement", parent, x, y, width, height);

            KeyBindEntry[] binds =
            {
                new KeyBindEntry("W A S D", "Desplazamiento", "Camina en cualquier dirección relativa a la cámara.", UITheme.Aether),
                new KeyBindEntry("RATÓN", "Mirar / Cámara", "Gira la vista orbital o en primera persona sin límites laterales.", UITheme.Aether),
                new KeyBindEntry("SHIFT", "Esprintar", "Mantén pulsado para correr a máxima velocidad por el terreno.", UITheme.Gold),
                new KeyBindEntry("ESPACIO", "Saltar", "Salta obstáculos, rocas y desniveles del valle.", UITheme.Aether),
                new KeyBindEntry("F", "Dive / Deslizarse", "Lánzate y deslízate a ras de suelo (aprovecha pendientes cuesta abajo).", UITheme.Gold),
                new KeyBindEntry("V", "Cambiar Vista (1.ª / 3.ª)", "Alterna al instante entre cámara en tercera persona y vista FPS.", UITheme.Aether),
                new KeyBindEntry("E", "Interactuar / Recoger", "Recoge madera, piedra, frutas, setas o bayas cuando aparezca el aviso.", UITheme.Aether),
                new KeyBindEntry("H  /  F1", "Manual de Campo", "Abre o cierra esta guía interactiva en cualquier momento.", UITheme.Gold)
            };

            BuildKeyBindGrid(page, binds, width, height);
            return page.gameObject;
        }

        private static GameObject BuildPaintballPage(RectTransform parent, float x, float y, float width, float height)
        {
            RectTransform page = NewPage("Page_Paintball", parent, x, y, width, height);

            float topSectionHeight = height * 0.54f;
            KeyBindEntry[] binds =
            {
                new KeyBindEntry("CLIC IZQ.", "Disparar Marcadora", "Pulsa o mantén para lanzar bolas de pintura con gravedad real.", new Color(0.96f, 0.22f, 0.52f)),
                new KeyBindEntry("CLIC DER.", "Apuntar al Hombro", "Acerca el zoom, alinea al personaje y reduce la dispersión.", UITheme.Aether),
                new KeyBindEntry("G  /  Q", "Granada de Pintura", "Lanza una bomba que rebota y estalla en metralla y manchas en área.", new Color(1.00f, 0.58f, 0.12f)),
                new KeyBindEntry("R  /  C", "Recargar y Color", "Pulsa R para recargar el hopper (40) y C para alternar entre 6 colores.", new Color(0.55f, 0.96f, 0.16f))
            };

            BuildKeyBindGrid(page, binds, width, topSectionHeight);

            float cardsTop = topSectionHeight + 12f;
            float cardsHeight = height - cardsTop;
            GuideCardSpec[] tips =
            {
                new GuideCardSpec("POWER-UPS ROYALE", "Turbo, Ráfaga y Escudo",
                    "Recoge los nodos brillantes de la arena: Turbo (+45% velocidad), Ráfaga (cadencia doble y pintura infinita), Pack de Granadas y Escudo (+40).",
                    new Color(0.96f, 0.22f, 0.52f)),
                new GuideCardSpec("ARENA INTERACTIVA", "Trampolines y Trampas",
                    "Salta sobre los Trampolines Cian para impulsarte por encima de los búnkeres y dispara a los Barriles Naranjas para provocar explosiones de pintura.",
                    UITheme.Gold)
            };

            BuildCardsRow(page, tips, 0f, cardsTop, width, cardsHeight);
            return page.gameObject;
        }

        private static GameObject BuildSurvivalPage(RectTransform parent, float x, float y, float width, float height)
        {
            RectTransform page = NewPage("Page_Survival", parent, x, y, width, height);

            float topSectionHeight = height * 0.44f;
            KeyBindEntry[] binds =
            {
                new KeyBindEntry("1 - 5", "Barra Rápida (Hotbar)", "Consume al instante comida o medicina guardada en las ranuras 1 a 5.", UITheme.Gold),
                new KeyBindEntry("TAB", "Abrir Mochila", "Muestra las 20 ranuras de inventario y el detalle de tus provisiones.", UITheme.Aether),
                new KeyBindEntry("E", "Recolectar Nodos", "Acércate a recursos del suelo para guardarlos; reaparecen con el tiempo.", UITheme.Aether),
                new KeyBindEntry("ESC", "Pausa y Guardado", "Pausa la partida en solitario, guarda manualmente o abre este manual.", UITheme.Gold)
            };

            BuildKeyBindGrid(page, binds, width, topSectionHeight);

            float cardsTop = topSectionHeight + 12f;
            float cardsHeight = height - cardsTop;
            GuideCardSpec[] cards =
            {
                new GuideCardSpec("VITALES", "Salud, Hambre y Sed",
                    "El hambre y la sed bajan cada minuto. Si cualquiera llega a 0, empezarás a perder Salud por agotamiento. Come manzanas/setas y bayas de rocío.",
                    new Color(0.90f, 0.42f, 0.42f)),
                new GuideCardSpec("REFUGIO", "Materiales y Guardado",
                    "Reúne 5 de Madera y 3 de Piedra para completar el primer objetivo del refugio. El juego autoguarda cada 30 s en modo individual.",
                    UITheme.Aether)
            };

            BuildCardsRow(page, cards, 0f, cardsTop, width, cardsHeight);
            return page.gameObject;
        }

        private static GameObject BuildOnlinePage(RectTransform parent, float x, float y, float width, float height)
        {
            RectTransform page = NewPage("Page_Online", parent, x, y, width, height);

            GuideCardSpec[] topRow =
            {
                new GuideCardSpec("PASO 1 · ANFITRIÓN", "Crear Sala Privada",
                    "En el Menú Principal entra en COOPERATIVO, elige tu personaje (Ariana o Elara) y pulsa CREAR SALA. Copia el código de 6 letras y compártelo.",
                    UITheme.Aether),
                new GuideCardSpec("PASO 2 · INVITADO", "Unirse con Código",
                    "El segundo jugador selecciona su personaje en COOPERATIVO, pega el código de 6 caracteres y pulsa UNIRME. La escena arrancará automáticamente.",
                    UITheme.Gold)
            };

            GuideCardSpec[] bottomRow =
            {
                new GuideCardSpec("DUELO PAINTBALL", "Combate y Puntuación",
                    "Cada jugador dispara pintura del color propio de su personaje. Al vaciar la salud del rival con bolas de pintura sumas +1 punto en el Marcador.",
                    new Color(0.96f, 0.22f, 0.52f)),
                new GuideCardSpec("TIEMPO REAL", "Reglas en Sala Online",
                    "En salas cooperativas el mundo no se detiene al abrir la mochila o el menú (Esc). Los recursos recogidos se sincronizan entre ambos jugadores.",
                    new Color(0.55f, 0.96f, 0.16f))
            };

            float rowGap = 14f;
            float rowHeight = (height - rowGap) * 0.5f;
            BuildCardsRow(page, topRow, 0f, 0f, width, rowHeight);
            BuildCardsRow(page, bottomRow, 0f, rowHeight + rowGap, width, rowHeight);
            return page.gameObject;
        }

        private static void BuildKeyBindGrid(RectTransform parent, KeyBindEntry[] entries, float width, float height)
        {
            int cols = 2;
            int rows = Mathf.CeilToInt(entries.Length / 2f);
            const float gapX = 14f;
            const float gapY = 10f;

            float cellWidth = (width - gapX) * 0.5f;
            float cellHeight = (height - gapY * (rows - 1)) / Mathf.Max(1, rows);

            for (int i = 0; i < entries.Length; i++)
            {
                int col = i % cols;
                int row = i / cols;
                float cx = col * (cellWidth + gapX);
                float cy = row * (cellHeight + gapY);

                KeyBindEntry entry = entries[i];
                Image rowBg = NewImage($"Bind_{i}", parent, UITheme.Field, Color.white, true);
                PlaceTopLeft(rowBg.rectTransform, cx, cy, cellWidth, cellHeight);

                // Badge tipo tecla física (keycap)
                float badgeWidth = Mathf.Min(116f, cellWidth * 0.30f);
                Image keycap = NewImage("Keycap", rowBg.transform, UITheme.Button, Color.white, true);
                keycap.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                keycap.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                keycap.rectTransform.pivot = new Vector2(0f, 0.5f);
                keycap.rectTransform.anchoredPosition = new Vector2(12f, 0f);
                keycap.rectTransform.sizeDelta = new Vector2(badgeWidth, Mathf.Min(42f, cellHeight - 14f));

                Image keyAccent = NewImage("Accent", keycap.transform, UITheme.White, entry.Accent);
                keyAccent.rectTransform.anchorMin = new Vector2(0f, 0f);
                keyAccent.rectTransform.anchorMax = new Vector2(0f, 1f);
                keyAccent.rectTransform.pivot = new Vector2(0f, 0.5f);
                keyAccent.rectTransform.anchoredPosition = Vector2.zero;
                keyAccent.rectTransform.sizeDelta = new Vector2(4f, -10f);

                Text keyLabel = NewLabel("KeyText", keycap.transform, entry.KeyText, 13, entry.Accent,
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                Stretch(keyLabel.rectTransform, 6f);

                float textLeft = badgeWidth + 24f;
                Text actionTitle = NewLabel("Action", rowBg.transform, entry.ActionTitle, 15, UITheme.TextPrimary,
                    TextAnchor.LowerLeft, FontStyle.Bold);
                actionTitle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                actionTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
                actionTitle.rectTransform.offsetMin = new Vector2(textLeft, 1f);
                actionTitle.rectTransform.offsetMax = new Vector2(-12f, -6f);

                Text detail = NewLabel("Detail", rowBg.transform, entry.Detail, 12, UITheme.TextMuted,
                    TextAnchor.UpperLeft);
                detail.rectTransform.anchorMin = new Vector2(0f, 0f);
                detail.rectTransform.anchorMax = new Vector2(1f, 0.52f);
                detail.rectTransform.offsetMin = new Vector2(textLeft, 5f);
                detail.rectTransform.offsetMax = new Vector2(-12f, 0f);
                detail.horizontalOverflow = HorizontalWrapMode.Wrap;
                detail.verticalOverflow = VerticalWrapMode.Truncate;
            }
        }

        private static void BuildCardsRow(RectTransform parent, GuideCardSpec[] specs, float startX, float startY, float width, float height)
        {
            const float gap = 14f;
            float cardWidth = (width - gap * (specs.Length - 1)) / specs.Length;

            for (int i = 0; i < specs.Length; i++)
            {
                GuideCardSpec spec = specs[i];
                float cx = startX + i * (cardWidth + gap);

                Image card = NewImage($"InfoCard_{i}", parent, UITheme.Field, Color.white, true);
                PlaceTopLeft(card.rectTransform, cx, startY, cardWidth, height);

                Image bar = NewImage("TopAccent", card.transform, UITheme.White, spec.Accent);
                bar.rectTransform.anchorMin = new Vector2(0f, 1f);
                bar.rectTransform.anchorMax = new Vector2(1f, 1f);
                bar.rectTransform.pivot = new Vector2(0.5f, 1f);
                bar.rectTransform.anchoredPosition = Vector2.zero;
                bar.rectTransform.sizeDelta = new Vector2(-24f, 3f);

                Text badge = NewLabel("Badge", card.transform, spec.Badge, 11, spec.Accent,
                    TextAnchor.MiddleLeft, FontStyle.Bold);
                PlaceTopLeft(badge.rectTransform, 18f, 14f, cardWidth - 36f, 18f);

                Text title = NewLabel("Title", card.transform, spec.Title, 17, UITheme.TextPrimary,
                    TextAnchor.MiddleLeft, FontStyle.Bold);
                PlaceTopLeft(title.rectTransform, 18f, 34f, cardWidth - 36f, 24f);

                Text body = NewLabel("Body", card.transform, spec.Body, 13, UITheme.TextMuted,
                    TextAnchor.UpperLeft);
                body.lineSpacing = 1.15f;
                body.rectTransform.anchorMin = Vector2.zero;
                body.rectTransform.anchorMax = Vector2.one;
                body.rectTransform.offsetMin = new Vector2(18f, 12f);
                body.rectTransform.offsetMax = new Vector2(-18f, -64f);
                body.horizontalOverflow = HorizontalWrapMode.Wrap;
                body.verticalOverflow = VerticalWrapMode.Truncate;
            }
        }

        private static RectTransform NewPage(string name, RectTransform parent, float x, float y, float width, float height)
        {
            RectTransform rt = NewRect(name, parent);
            PlaceTopLeft(rt, x, y, width, height);
            return rt;
        }

        private static Button NewActionButton(RectTransform parent, string label, Vector2 anchoredPos, Vector2 size, Action onClick)
        {
            Image bg = NewImage("Btn_" + label, parent, UITheme.Button, Color.white, true);
            bg.raycastTarget = true;
            Place(bg.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), anchoredPos, size);

            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.colors = InteractiveColors();
            btn.onClick.AddListener(() => onClick?.Invoke());

            Text txt = NewLabel("Label", bg.transform, label, 13, UITheme.Aether, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(txt.rectTransform, 6f);
            return btn;
        }

        private static ColorBlock InteractiveColors()
        {
            return new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(0.82f, 0.98f, 0.98f, 1f),
                pressedColor = new Color(0.58f, 0.85f, 0.85f, 1f),
                selectedColor = new Color(0.82f, 0.98f, 0.98f, 1f),
                disabledColor = new Color(1f, 1f, 1f, 0.35f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static Image NewImage(string name, Transform parent, Sprite sprite, Color color, bool sliced = false)
        {
            RectTransform rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sliced && sprite != null) img.type = Image.Type.Sliced;
            return img;
        }

        private static Text NewLabel(string name, Transform parent, string content, int size, Color color,
            TextAnchor anchor, FontStyle style = FontStyle.Normal)
        {
            RectTransform rt = NewRect(name, parent);
            var txt = rt.gameObject.AddComponent<Text>();
            txt.font = UITheme.Font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = anchor;
            txt.text = content;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void PlaceTopLeft(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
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
    }
}
