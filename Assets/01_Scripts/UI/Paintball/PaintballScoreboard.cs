using Skyfall.Core;
using Skyfall.Paintball;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>
    /// Marcador superior: dos lados (jugador local / rival) con nombres reales, puntuaciones del
    /// sistema multijugador, temporizador de la partida y estado. En práctica muestra las dianas
    /// abatidas en lugar de una puntuación de red inventada.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballScoreboard : MonoBehaviour
    {
        public RectTransform Root { get; private set; }

        private PaintballHUDController _hud;

        private TextMeshProUGUI _blueName, _bluePlayer, _blueScore;
        private TextMeshProUGUI _redName, _redPlayer, _redScore;
        private TextMeshProUGUI _clock, _phase;
        private Image _blueAccent, _redAccent;
        private RectTransform _clockRect;

        private int _lastBlue = -1, _lastRed = -1;
        private float _bluePunch, _redPunch, _clockPunch;
        private int _lastCountdown = -1;
        private bool _winnerBlue, _winnerRed;

        public static PaintballScoreboard Build(Transform parent)
        {
            RectTransform root = PaintballUI.NewRect("Scoreboard", parent);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 1f);
            root.anchoredPosition = new Vector2(0f, -16f);
            root.sizeDelta = new Vector2(660f, 96f);

            var board = root.gameObject.AddComponent<PaintballScoreboard>();
            board.Root = root;
            board.Construct();
            return board;
        }

        private void Construct()
        {
            Image panel = PaintballUI.NewImage("Panel", Root, PaintballArt.PanelDark, Color.white, true);
            PaintballUI.Stretch(panel.rectTransform);

            _blueAccent = PaintballUI.NewImage("BlueAccent", Root, PaintballArt.WhitePixel, PaintballPalette.TeamBlue);
            PaintballUI.Place(_blueAccent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0f), new Vector2(4f, 64f));

            _redAccent = PaintballUI.NewImage("RedAccent", Root, PaintballArt.WhitePixel, PaintballPalette.Danger);
            PaintballUI.Place(_redAccent.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(0f, 0f), new Vector2(4f, 64f));

            _blueName = PaintballUI.NewLabel("BlueName", Root, "BLUE TEAM", 15, PaintballPalette.TeamBlue,
                TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(_blueName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -12f), new Vector2(210f, 20f));

            _bluePlayer = PaintballUI.NewLabel("BluePlayer", Root, "TÚ", 12, PaintballPalette.TextMuted,
                TextAlignmentOptions.Left);
            PaintballUI.Place(_bluePlayer.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(20f, 12f), new Vector2(120f, 18f));

            _blueScore = PaintballUI.NewLabel("BlueScore", Root, "0", 42, Color.white,
                TextAlignmentOptions.Right, FontStyles.Bold);
            PaintballUI.Place(_blueScore.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(292f, 0f), new Vector2(80f, 56f));

            _redName = PaintballUI.NewLabel("RedName", Root, "RED TEAM", 15, PaintballPalette.Danger,
                TextAlignmentOptions.Right, FontStyles.Bold);
            PaintballUI.Place(_redName.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-20f, -12f), new Vector2(210f, 20f));

            _redPlayer = PaintballUI.NewLabel("RedPlayer", Root, "RIVAL", 12, PaintballPalette.TextMuted,
                TextAlignmentOptions.Right);
            PaintballUI.Place(_redPlayer.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-20f, 12f), new Vector2(120f, 18f));

            _redScore = PaintballUI.NewLabel("RedScore", Root, "0", 42, Color.white,
                TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(_redScore.rectTransform, new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(-292f, 0f), new Vector2(80f, 56f));

            _clock = PaintballUI.NewLabel("Clock", Root, "05:00", 34, Color.white,
                TextAlignmentOptions.Center, FontStyles.Bold);
            _clockRect = _clock.rectTransform;
            PaintballUI.Place(_clockRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 8f), new Vector2(150f, 44f));

            _phase = PaintballUI.NewLabel("Phase", Root, "ESPERANDO", 11, PaintballPalette.TextMuted,
                TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(_phase.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 8f), new Vector2(200f, 16f));
        }

        public void Bind(PaintballHUDController hud)
        {
            _hud = hud;
            _lastBlue = -1;
            _lastRed = -1;
        }

        public void Unbind() => _hud = null;

        public void SetVisible(bool visible)
        {
            if (Root != null) Root.gameObject.SetActive(visible);
        }

        private void Update()
        {
            if (_hud == null) return;
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            int blue, red;
            PaintballMatchPhase phase = _hud.Phase;

            if (phase == PaintballMatchPhase.Offline)
            {
                blue = PaintballTarget.TotalTargetsHit;
                red = 0;
                _blueName.text = "PRÁCTICA";
                _blueName.color = PaintballPalette.Cyan;
                _redName.text = "ENTRENAMIENTO";
                _redName.color = PaintballPalette.TextMuted;
                _bluePlayer.text = "DIANAS ABATIDAS";
                _redPlayer.text = "SESIÓN LIBRE";
                if (_redScore != null) _redScore.gameObject.SetActive(false);
            }
            else
            {
                ResolveScores(out blue, out red, out string bluePlayerName, out string redPlayerName);
                _blueName.text = "BLUE TEAM";
                _blueName.color = PaintballPalette.TeamBlue;
                _redName.text = "RED TEAM";
                _redName.color = PaintballPalette.Danger;
                _bluePlayer.text = bluePlayerName;
                _redPlayer.text = redPlayerName;
                if (_redScore != null) _redScore.gameObject.SetActive(true);
            }

            if (blue != _lastBlue)
            {
                if (_lastBlue >= 0) _bluePunch = 1f;
                _lastBlue = blue;
                _blueScore.text = blue.ToString("00");
            }
            if (red != _lastRed)
            {
                if (_lastRed >= 0) _redPunch = 1f;
                _lastRed = red;
                _redScore.text = red.ToString("00");
            }

            UpdateClock(phase, dt);
            UpdateWinner(phase);
            UpdatePunch(dt);
        }

        private static void ResolveScores(out int blue, out int red, out string blueName, out string redName)
        {
            blue = 0;
            red = 0;
            blueName = "TÚ";
            redName = "RIVAL";

            OnlinePlayer local = OnlinePlayer.Local;
            if (local != null && local.IsSpawned)
            {
                blue = local.PaintballScore.Value;
                blueName = PlayerName(local);
            }

            OnlinePlayer best = null;
            var players = OnlinePlayer.ActivePlayers;
            for (int i = 0; i < players.Count; i++)
            {
                OnlinePlayer p = players[i];
                if (p == null || p == local) continue;
                if (best == null || p.PaintballScore.Value > best.PaintballScore.Value) best = p;
            }
            if (best != null)
            {
                red = best.PaintballScore.Value;
                redName = PlayerName(best);
            }
            else
            {
                redName = "SIN RIVAL";
            }
        }

        private static string PlayerName(OnlinePlayer player)
        {
            if (player == null) return "JUGADOR";
            string id = player.CharacterId.Value.ToString();
            if (string.IsNullOrWhiteSpace(id)) return $"JUGADOR {player.OwnerClientId}";
            return id.Replace('_', ' ').ToUpperInvariant();
        }

        private void UpdateClock(PaintballMatchPhase phase, float dt)
        {
            switch (phase)
            {
                case PaintballMatchPhase.Offline:
                    _clock.text = "--:--";
                    _clock.color = PaintballPalette.TextMuted;
                    _phase.text = "MODO PRÁCTICA · [ENTER] SALIR";
                    break;
                case PaintballMatchPhase.Waiting:
                    _clock.text = PaintballUI.FormatClock(PaintballMatchRules.MatchSeconds);
                    _clock.color = PaintballPalette.TextMuted;
                    _phase.text = "ESPERANDO JUGADORES";
                    break;
                case PaintballMatchPhase.Countdown:
                {
                    int number = Mathf.Max(1, Mathf.CeilToInt(PaintballMatch.CountdownRemaining));
                    _clock.text = number.ToString();
                    _clock.color = PaintballPalette.Warning;
                    _phase.text = "PREPARADOS";
                    if (number != _lastCountdown)
                    {
                        _lastCountdown = number;
                        _clockPunch = 1f;
                    }
                    break;
                }
                case PaintballMatchPhase.Live:
                {
                    float remaining = PaintballMatch.TimeRemaining;
                    _clock.text = PaintballUI.FormatClock(remaining);
                    _clock.color = remaining <= 10f ? PaintballPalette.Danger
                        : remaining <= 60f ? PaintballPalette.Warning
                        : Color.white;
                    _phase.text = "ELIMINA AL RIVAL";
                    break;
                }
                default:
                {
                    _clock.text = PaintballUI.FormatClock(PaintballMatch.Elapsed);
                    _clock.color = PaintballPalette.TextMuted;
                    int players = OnlinePlayer.ActivePlayers.Count;
                    int votes = PaintballMatch.RematchVotes;
                    _phase.text = players > 1 ? $"REVANCHA {votes}/{players}" : "PARTIDA FINALIZADA";
                    break;
                }
            }
        }

        private void UpdateWinner(PaintballMatchPhase phase)
        {
            if (phase != PaintballMatchPhase.Ended)
            {
                _winnerBlue = false;
                _winnerRed = false;
                return;
            }

            long winner = PaintballMatch.WinnerClientId;
            bool hasLocal = PaintballHUDController.TryGetLocalClientId(out ulong localId);
            _winnerBlue = hasLocal && winner >= 0 && winner == (long)localId;
            _winnerRed = winner >= 0 && !_winnerBlue;

            if (_winnerBlue)
            {
                _blueAccent.color = Color.white;
                _blueScore.color = PaintballPalette.Warning;
            }
            else if (_winnerRed)
            {
                _redAccent.color = Color.white;
                _redScore.color = PaintballPalette.Warning;
            }
        }

        private void UpdatePunch(float dt)
        {
            _bluePunch = Mathf.Max(0f, _bluePunch - dt / 0.35f);
            _redPunch = Mathf.Max(0f, _redPunch - dt / 0.35f);
            _clockPunch = Mathf.Max(0f, _clockPunch - dt / 0.30f);

            float blueScale = PaintballUI.Punch(1f - _bluePunch, 0.28f);
            float redScale = PaintballUI.Punch(1f - _redPunch, 0.28f);
            _blueScore.rectTransform.localScale = Vector3.one * (1f + (blueScale - 1f) * 0.9f);
            _redScore.rectTransform.localScale = Vector3.one * (1f + (redScale - 1f) * 0.9f);
            _clockRect.localScale = Vector3.one * PaintballUI.Punch(1f - _clockPunch, 0.18f);

            Color blueFlash = Color.Lerp(Color.white, PaintballPalette.TeamBlue, 1f - _bluePunch);
            _blueScore.color = _winnerBlue ? PaintballPalette.Warning : blueFlash;
            Color redFlash = Color.Lerp(Color.white, PaintballPalette.Danger, 1f - _redPunch);
            _redScore.color = _winnerRed ? PaintballPalette.Warning : redFlash;
        }
    }
}
