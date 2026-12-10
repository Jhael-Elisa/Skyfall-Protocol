using Skyfall.Core;
using Skyfall.Paintball;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>
    /// Pantalla de resultados al terminar la partida: resultado real (ganador/empate), estad�sticas
    /// de la sesi�n del jugador local y acciones de revancha o salida. En pr�ctica se puede invocar
    /// con la vista previa de QA. No escribe estado de red: la revancha se pide al servidor.
    /// Redise�o visual AAA: modal a pantalla completa, panel central, grid de stats, botones estilizados.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballResultsUI : MonoBehaviour
    {
        public RectTransform Root { get; private set; }
        public bool IsShowing { get; private set; }

        private PaintballHUDController _hud;

        private CanvasGroup _group;
        private Image _backdrop;
        private RectTransform _panel;
        private TextMeshProUGUI _title, _subtitle, _scoreLine, _votes;
        private readonly TextMeshProUGUI[] _values = new TextMeshProUGUI[6];
        private Button _rematchButton, _settingsButton, _leaveButton;
        private TextMeshProUGUI _rematchLabel;

        private float _show;
        private static readonly string[] RowLabels =
        {
            "ELIMINACIONES", "MUERTES", "PRECISI�N", "DISPAROS", "GRANADAS", "MEJORAS"
        };

        public static PaintballResultsUI Build(Transform parent)
        {
            RectTransform root = PaintballUI.NewRect("Results", parent);
            PaintballUI.Stretch(root);

            var ui = root.gameObject.AddComponent<PaintballResultsUI>();
            ui.Root = root;
            ui.Construct();
            root.gameObject.SetActive(false);
            return ui;
        }

        private void Construct()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;

            // Backdrop semitransparente
            _backdrop = PaintballUI.NewImage("Backdrop", Root, PaintballArt.WhitePixel,
                PaintballPalette.NavyBlackDeep.WithAlpha(0.85f));
            PaintballUI.Stretch(_backdrop.rectTransform);
            _backdrop.raycastTarget = true;

            // Panel central
            _panel = PaintballUI.NewRect("Panel", Root);
            _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 0.5f);
            _panel.pivot = new Vector2(0.5f, 0.5f);
            _panel.anchoredPosition = Vector2.zero;
            _panel.sizeDelta = new Vector2(720f, 640f);

            Image panelBg = PaintballUI.NewImage("PanelBg", _panel, PaintballArt.Panel(
                PaintballPalette.NavyBlack.WithAlpha(PaintballPalette.PanelAlphaBase),
                PaintballPalette.Cyan.WithAlpha(PaintballPalette.BorderAlpha)), Color.white, true);
            PaintballUI.Stretch(panelBg.rectTransform);

            // Franja superior cian
            Image stripe = PaintballUI.NewImage("Stripe", _panel, PaintballArt.WhitePixel, PaintballPalette.CyanGlow);
            PaintballUI.Place(stripe.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(720f, 4f));

            // T�tulo (VICTORIA/DERROTA/EMPATE)
            _title = PaintballUI.NewLabel("Title", _panel, "VICTORIA", 54, PaintballPalette.WarningGlow,
                TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -40f), new Vector2(680f, 62f));

            // Subt�tulo
            _subtitle = PaintballUI.NewLabel("Subtitle", _panel, "PARTIDA FINALIZADA", 14,
                PaintballPalette.TextSecondary, TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(_subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -104f), new Vector2(680f, 20f));

            // L�nea de puntuaci�n
            _scoreLine = PaintballUI.NewLabel("ScoreLine", _panel, "0 � 0", 40, Color.white,
                TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(_scoreLine.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -150f), new Vector2(680f, 52f));

            // Grid de estad�sticas
            RectTransform grid = PaintballUI.NewRect("Grid", _panel);
            PaintballUI.Place(grid, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -6f), new Vector2(620f, 248f));

            for (int i = 0; i < RowLabels.Length; i++)
            {
                int column = i % 2;
                int rowIndex = i / 2;
                float x = column == 0 ? 0f : 310f;
                float y = 84f - rowIndex * 84f;

                RectTransform cell = PaintballUI.NewRect("Cell" + i, grid);
                PaintballUI.Place(cell, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(x, y), new Vector2(294f, 72f));

                Image back = PaintballUI.NewImage("Back", cell, PaintballArt.Panel(
                    PaintballPalette.NavyBlackElevated.WithAlpha(0.7f),
                    PaintballPalette.Metal.WithAlpha(PaintballPalette.BorderAlphaSubtle)), Color.white, true);
                PaintballUI.Stretch(back.rectTransform);

                TextMeshProUGUI label = PaintballUI.NewLabel("Label", cell, RowLabels[i], 12,
                    PaintballPalette.TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
                PaintballUI.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(14f, -10f), new Vector2(260f, 16f));

                _values[i] = PaintballUI.NewLabel("Value", cell, "0", 28, PaintballPalette.TextPrimary,
                    TextAlignmentOptions.Left, FontStyles.Bold);
                PaintballUI.Place(_values[i].rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(14f, 8f), new Vector2(260f, 34f));
            }

            // Votos de revancha
            _votes = PaintballUI.NewLabel("Votes", _panel, string.Empty, 12, PaintballPalette.TextMuted,
                TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(_votes.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 112f), new Vector2(620f, 18f));

            // Botones
            _rematchButton = PaintballUI.NewButton(_panel, "Rematch", "REVANCHA", PaintballPalette.Warning,
                new Vector2(200f, 54f), OnRematch, 22f);
            PaintballUI.Place((RectTransform)_rematchButton.transform, new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(-220f, 44f), new Vector2(200f, 54f));
            _rematchLabel = _rematchButton.GetComponentInChildren<TextMeshProUGUI>();

            _settingsButton = PaintballUI.NewButton(_panel, "Settings", "AJUSTES", PaintballPalette.Cyan,
                new Vector2(200f, 54f), OnSettings, 22f);
            PaintballUI.Place((RectTransform)_settingsButton.transform, new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(200f, 54f));

            _leaveButton = PaintballUI.NewButton(_panel, "Leave", "SALIR", PaintballPalette.Danger,
                new Vector2(200f, 54f), OnLeave, 22f);
            PaintballUI.Place((RectTransform)_leaveButton.transform, new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(220f, 44f), new Vector2(200f, 54f));
        }

        public void Bind(PaintballHUDController hud) => _hud = hud;
        public void Unbind() => _hud = null;

        /// <summary>Muestra la pantalla cuando la partida real termina.</summary>
        public void ShowFromMatch()
        {
            if (IsShowing) return;
            Populate();
            Show();
        }

        /// <summary>Vista previa de QA con las estad�sticas reales actuales.</summary>
        public void ShowPreview()
        {
            if (IsShowing) return;
            Populate();
            Show();
        }

        private void Show()
        {
            IsShowing = true;
            Root.gameObject.SetActive(true);
            _show = 0f;
            _group.alpha = 0f;
            _group.blocksRaycasts = true;
            _group.interactable = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Hide()
        {
            if (!IsShowing) return;
            IsShowing = false;
            _group.blocksRaycasts = false;
            _group.interactable = false;
            Root.gameObject.SetActive(false);

            if (!PaintballHUDController.ModalOpen)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void Populate()
        {
            PaintballMatchPhase phase = _hud != null ? _hud.Phase : PaintballMatch.Phase;
            bool online = phase != PaintballMatchPhase.Offline;
            PaintballSessionStats stats = _hud != null ? _hud.Stats : null;

            OnlinePlayer local = OnlinePlayer.Local;
            int localScore = local != null && local.IsSpawned ? local.PaintballScore.Value : 0;
            int localDeaths = local != null && local.IsSpawned ? local.PaintballDeaths.Value : 0;
            int rivalScore = 0;
            string rivalName = "RIVAL";
            var players = OnlinePlayer.ActivePlayers;
            for (int i = 0; i < players.Count; i++)
            {
                OnlinePlayer p = players[i];
                if (p == null || p == local) continue;
                if (p.PaintballScore.Value > rivalScore) rivalScore = p.PaintballScore.Value;
                rivalName = PlayerName(p);
            }

            bool hasLocalId = PaintballHUDController.TryGetLocalClientId(out ulong localId);
            long winner = PaintballMatch.WinnerClientId;
            bool victory = online && hasLocalId && winner >= 0 && winner == (long)localId;
            bool defeat = online && winner >= 0 && !victory;

            if (!online)
            {
                _title.text = "SESI�N DE PR�CTICA";
                _title.color = PaintballPalette.CyanGlow;
                _subtitle.text = "ENTRENAMIENTO DE PAINTBALL ROYALE";
                _scoreLine.text = PaintballTarget.TotalTargetsHit.ToString("00") + " DIANAS";
                _scoreLine.color = PaintballPalette.TextPrimary;
            }
            else if (victory)
            {
                _title.text = "VICTORIA";
                _title.color = PaintballPalette.WarningGlow;
                _subtitle.text = PlayerName(local) + " GANA EL DUELO";
                _scoreLine.text = localScore + " � " + rivalScore;
                _scoreLine.color = PaintballPalette.WarningGlow;
            }
            else if (defeat)
            {
                _title.text = "DERROTA";
                _title.color = PaintballPalette.DangerGlow;
                _subtitle.text = rivalName + " GANA EL DUELO";
                _scoreLine.text = localScore + " � " + rivalScore;
                _scoreLine.color = PaintballPalette.DangerGlow;
            }
            else
            {
                _title.text = "EMPATE";
                _title.color = PaintballPalette.CyanGlow;
                _subtitle.text = "TIEMPO AGOTADO";
                _scoreLine.text = localScore + " � " + rivalScore;
                _scoreLine.color = PaintballPalette.TextPrimary;
            }

            float accuracy = stats != null ? stats.Accuracy : -1f;
            _values[0].text = online ? localScore.ToString() : PaintballTarget.TotalTargetsHit.ToString();
            _values[1].text = online ? localDeaths.ToString() : "�";
            _values[2].text = accuracy < 0f ? "�" : Mathf.RoundToInt(accuracy * 100f) + "%";
            _values[3].text = stats != null ? stats.ShotsFired.ToString() : "0";
            _values[4].text = stats != null ? stats.GrenadesThrown.ToString() : "0";
            _values[5].text = stats != null ? stats.PowerUpsCollected.ToString() : "0";

            _rematchButton.gameObject.SetActive(online);
            _rematchLabel.text = "REVANCHA";
            _votes.text = online && PaintballMatch.RematchVotes > 0
                ? "VOTOS DE REVANCHA " + PaintballMatch.RematchVotes + "/" + Mathf.Max(1, players.Count)
                : "ESPERANDO DECISI�N";
        }

        private static string PlayerName(OnlinePlayer player)
        {
            if (player == null) return "JUGADOR";
            string id = player.CharacterId.Value.ToString();
            if (string.IsNullOrWhiteSpace(id)) return "JUGADOR " + player.OwnerClientId;
            return id.Replace('_', ' ').ToUpperInvariant();
        }

        private void OnRematch()
        {
            if (OnlinePlayer.Local != null) OnlinePlayer.Local.RequestRematch();
            if (_rematchLabel != null) _rematchLabel.text = "VOTO ENVIADO";
        }

        private void OnSettings()
        {
            if (_hud != null && _hud.Settings != null) _hud.Settings.Open();
        }

        private void OnLeave()
        {
            if (OnlineRoom.Active && OnlineRoom.Instance != null)
            {
                OnlineRoom.Instance.Leave();
                return;
            }
            SceneManager.LoadScene("MainMenu");
        }

        private void Update()
        {
            if (!IsShowing) return;
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            _show = Mathf.Min(1f, _show + dt / 0.22f);
            _group.alpha = _show;
            float scale = Mathf.Lerp(0.9f, 1f, PaintballUI.EaseOutBack(_show));
            _panel.localScale = Vector3.one * scale;

            int votes = PaintballMatch.RematchVotes;
            int players = OnlinePlayer.ActivePlayers.Count;
            if (votes > 0 && _rematchButton.gameObject.activeSelf)
                _votes.text = "VOTOS DE REVANCHA " + votes + "/" + Mathf.Max(1, players);
        }
    }
}
