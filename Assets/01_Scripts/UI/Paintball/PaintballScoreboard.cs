using Skyfall.Core;
using Skyfall.Paintball;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.UI.PaintballHUD
{
    /// <summary>
    /// Marcador superior: dos lados (jugador local / rival) con nombres reales, puntuaciones del
    /// sistema multijugador, temporizador de la partida y estado. En practica muestra las dianas
    /// abatidas en lugar de una puntuacion de red inventada.
    /// Rediseno visual AAA: panel compacto, placas hexagonales de equipo, numeros grandes y
    /// animaciones de puntuacion. Toda la tipografia es ASCII porque la fuente SDF del HUD no
    /// incluye glifos acentuados.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballScoreboard : MonoBehaviour
    {
        public RectTransform Root { get; private set; }

        private PaintballHUDController _hud;

        private TextMeshProUGUI _blueName, _bluePlayer, _blueScore;
        private TextMeshProUGUI _redName, _redPlayer, _redScore;
        private TextMeshProUGUI _clock, _phase;
        private Image _blueAccent, _redAccent, _bluePlate, _redPlate;
        private RectTransform _clockRect;
        private bool _practice;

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
            root.sizeDelta = new Vector2(760f, 104f);

            var board = root.gameObject.AddComponent<PaintballScoreboard>();
            board.Root = root;
            board.Construct();
            return board;
        }

        private void Construct()
        {
            // Panel principal con estilo profesional
            Image panel = PaintballUI.NewImage("Panel", Root, PaintballArt.Panel(
                PaintballPalette.NavyBlack.WithAlpha(PaintballPalette.PanelAlphaBase),
                PaintballPalette.Metal.WithAlpha(PaintballPalette.BorderAlpha)), Color.white, true);
            PaintballUI.Stretch(panel.rectTransform);

            // Placas hexagonales de equipo detras de cada marcador
            _bluePlate = PaintballUI.NewImage("BluePlate", Root, PaintballArt.Hexagon(false),
                PaintballPalette.TeamBlue.WithAlpha(0.16f));
            PaintballUI.Place(_bluePlate.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-132f, 2f), new Vector2(94f, 94f));

            _redPlate = PaintballUI.NewImage("RedPlate", Root, PaintballArt.Hexagon(false),
                PaintballPalette.TeamRed.WithAlpha(0.16f));
            PaintballUI.Place(_redPlate.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(132f, 2f), new Vector2(94f, 94f));

            // Banda central del reloj (reloj arriba, fase debajo)
            Image clockBack = PaintballUI.NewImage("ClockBack", Root, PaintballArt.Panel(
                new Color(0.02f, 0.05f, 0.08f, 0.55f),
                PaintballPalette.Cyan.WithAlpha(PaintballPalette.BorderAlphaSubtle)), Color.white, true);
            PaintballUI.Place(clockBack.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 2f), new Vector2(168f, 86f));

            // Acentos verticales de equipo (izquierda/derecha)
            _blueAccent = PaintballUI.NewImage("BlueAccent", Root, PaintballArt.WhitePixel, PaintballPalette.TeamBlue.WithAlpha(PaintballPalette.AccentAlpha));
            PaintballUI.Place(_blueAccent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(4f, 68f));

            _redAccent = PaintballUI.NewImage("RedAccent", Root, PaintballArt.WhitePixel, PaintballPalette.TeamRed.WithAlpha(PaintballPalette.AccentAlpha));
            PaintballUI.Place(_redAccent.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                Vector2.zero, new Vector2(4f, 68f));

            // LADO AZUL
            _blueName = PaintballUI.NewLabel("BlueName", Root, "EQUIPO AZUL", 16, PaintballPalette.TeamBlue,
                TextAlignmentOptions.Left, FontStyles.Bold);
            PaintballUI.Place(_blueName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(26f, -13f), new Vector2(170f, 20f));
            _blueName.overflowMode = TextOverflowModes.Ellipsis;

            _bluePlayer = PaintballUI.NewLabel("BluePlayer", Root, "TU", 11, PaintballPalette.TextSecondary,
                TextAlignmentOptions.Left);
            PaintballUI.Place(_bluePlayer.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(26f, 12f), new Vector2(170f, 16f));
            _bluePlayer.overflowMode = TextOverflowModes.Ellipsis;

            _blueScore = PaintballUI.NewLabel("BlueScore", Root, "0", 44, PaintballPalette.TextPrimary,
                TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(_blueScore.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-132f, 2f), new Vector2(92f, 54f));

            // LADO ROJO
            _redName = PaintballUI.NewLabel("RedName", Root, "EQUIPO ROJO", 16, PaintballPalette.TeamRed,
                TextAlignmentOptions.Right, FontStyles.Bold);
            PaintballUI.Place(_redName.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-26f, -13f), new Vector2(170f, 20f));
            _redName.overflowMode = TextOverflowModes.Ellipsis;

            _redPlayer = PaintballUI.NewLabel("RedPlayer", Root, "RIVAL", 11, PaintballPalette.TextSecondary,
                TextAlignmentOptions.Right);
            PaintballUI.Place(_redPlayer.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-26f, 12f), new Vector2(170f, 16f));
            _redPlayer.overflowMode = TextOverflowModes.Ellipsis;

            _redScore = PaintballUI.NewLabel("RedScore", Root, "0", 44, PaintballPalette.TextPrimary,
                TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(_redScore.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(132f, 2f), new Vector2(92f, 54f));

            // RELOJ CENTRAL
            _clock = PaintballUI.NewLabel("Clock", Root, "05:00", 34, PaintballPalette.TextPrimary,
                TextAlignmentOptions.Center, FontStyles.Bold);
            _clockRect = _clock.rectTransform;
            PaintballUI.Place(_clockRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 18f), new Vector2(158f, 38f));
            _clock.overflowMode = TextOverflowModes.Ellipsis;

            // Estado de fase dentro de la banda del reloj
            _phase = PaintballUI.NewLabel("Phase", Root, "ESPERANDO", 10, PaintballPalette.TextMuted,
                TextAlignmentOptions.Center, FontStyles.Bold);
            PaintballUI.Place(_phase.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -27f), new Vector2(158f, 16f));
            _phase.overflowMode = TextOverflowModes.Ellipsis;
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

        /// <summary>
        /// Muestra el scoreboard.
        /// </summary>
        public void Show()
        {
            SetVisible(true);
        }

        /// <summary>
        /// Oculta el scoreboard.
        /// </summary>
        public void Hide()
        {
            SetVisible(false);
        }

        private void Update()
        {
            if (_hud == null) return;
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            int blue, red;
            PaintballMatchPhase phase = _hud.Phase;
            _practice = phase == PaintballMatchPhase.Offline;

            if (_practice)
            {
                blue = PaintballTarget.TotalTargetsHit;
                red = 0;
                _blueName.text = "PRACTICA";
                _blueName.color = PaintballPalette.Cyan;
                _redName.text = "PRECISION";
                _redName.color = PaintballPalette.ShieldGlow;
                _bluePlayer.text = "DIANAS ABATIDAS";
                _redPlayer.text = "SESION LIBRE";
                _bluePlate.color = PaintballPalette.Cyan.WithAlpha(0.16f);
                _redPlate.color = PaintballPalette.ShieldGlow.WithAlpha(0.16f);
                _blueAccent.color = PaintballPalette.Cyan.WithAlpha(PaintballPalette.AccentAlpha);
                _redAccent.color = PaintballPalette.ShieldGlow.WithAlpha(PaintballPalette.AccentAlpha);
            }
            else
            {
                ResolveScores(out blue, out red, out string bluePlayerName, out string redPlayerName);
                _blueName.text = "BLUE TEAM";
                _blueName.color = PaintballPalette.TeamBlue;
                _redName.text = "RED TEAM";
                _redName.color = PaintballPalette.TeamRed;
                _bluePlayer.text = bluePlayerName;
                _redPlayer.text = redPlayerName;
                _bluePlate.color = PaintballPalette.TeamBlue.WithAlpha(0.16f);
                _redPlate.color = PaintballPalette.TeamRed.WithAlpha(0.16f);
                _blueAccent.color = PaintballPalette.TeamBlue.WithAlpha(PaintballPalette.AccentAlpha);
                _redAccent.color = PaintballPalette.TeamRed.WithAlpha(PaintballPalette.AccentAlpha);
            }

            if (blue != _lastBlue)
            {
                if (_lastBlue >= 0) _bluePunch = 1f;
                _lastBlue = blue;
                _blueScore.text = blue.ToString("00");
            }
            if (!_practice && red != _lastRed)
            {
                if (_lastRed >= 0) _redPunch = 1f;
                _lastRed = red;
                _redScore.text = red.ToString("00");
            }

            if (_practice) UpdatePracticeStats();

            UpdateClock(phase, dt);
            UpdateWinner(phase);
            UpdatePunch(dt);
        }

        private static void ResolveScores(out int blue, out int red, out string blueName, out string redName)
        {
            blue = 0;
            red = 0;
            blueName = "TU";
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

        /// <summary>El reloj cambia de tamano segun el contenido (rango amplio en partida, corto en practica).</summary>
        private void SetClock(string text, float size, Color color)
        {
            if (_clock.text != text) _clock.text = text;
            if (!Mathf.Approximately(_clock.fontSize, size)) _clock.fontSize = size;
            if (_clock.color != color) _clock.color = color;
        }

        /// <summary>
        /// En practica el lado derecho muestra la precision real de la sesion local (disparos
        /// acertados / disparos realizados); no inventa estadisticas de red.
        /// </summary>
        private void UpdatePracticeStats()
        {
            PaintballSessionStats stats = _hud != null ? _hud.Stats : null;
            if (stats == null) return;

            int shots = stats.ShotsFired;
            float accuracy = stats.Accuracy;

            string shotsText = shots > 0 ? shots + " DISPAROS" : "SIN DISPAROS";
            if (_redPlayer.text != shotsText) _redPlayer.text = shotsText;

            string scoreText = accuracy < 0f ? "0%" : Mathf.RoundToInt(accuracy * 100f) + "%";
            if (_redScore.text != scoreText)
            {
                _redScore.text = scoreText;
                _redScore.fontSize = 34f;
            }
        }

        private void UpdateClock(PaintballMatchPhase phase, float dt)
        {
            switch (phase)
            {
                case PaintballMatchPhase.Offline:
                    SetClock("SIN LIMITE", 20, PaintballPalette.TextMuted);
                    _phase.text = "MODO PRACTICA";
                    break;
                case PaintballMatchPhase.Waiting:
                    SetClock(PaintballUI.FormatClock(PaintballMatchRules.MatchSeconds), 34, PaintballPalette.TextMuted);
                    _phase.text = "ESPERANDO JUGADORES";
                    break;
                case PaintballMatchPhase.Countdown:
                {
                    int number = Mathf.Max(1, Mathf.CeilToInt(PaintballMatch.CountdownRemaining));
                    SetClock(number.ToString(), 34, PaintballPalette.WarningGlow);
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
                    SetClock(PaintballUI.FormatClock(remaining), 34,
                        remaining <= 10f ? PaintballPalette.DangerGlow
                        : remaining <= 60f ? PaintballPalette.WarningGlow
                        : PaintballPalette.TextPrimary);
                    _phase.text = "ELIMINA AL RIVAL";
                    break;
                }
                default:
                {
                    SetClock(PaintballUI.FormatClock(PaintballMatch.Elapsed), 34, PaintballPalette.TextMuted);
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
                _blueScore.color = PaintballPalette.WarningGlow;
            }
            else if (_winnerRed)
            {
                _redAccent.color = Color.white;
                _redScore.color = PaintballPalette.WarningGlow;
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

            Color blueFlash = Color.Lerp(PaintballPalette.TextPrimary,
                _practice ? PaintballPalette.CyanGlow : PaintballPalette.TeamBlueGlow, 1f - _bluePunch);
            _blueScore.color = _winnerBlue ? PaintballPalette.WarningGlow : blueFlash;
            if (!_practice)
            {
                Color redFlash = Color.Lerp(PaintballPalette.TextPrimary, PaintballPalette.TeamRedGlow, 1f - _redPunch);
                _redScore.color = _winnerRed ? PaintballPalette.WarningGlow : redFlash;
            }
            else
            {
                _redScore.color = PaintballPalette.TextPrimary;
            }

            // Acentos parpadean con el punch (cian/verde en practica, azul/rojo en partida)
            Color blueBase = _practice ? PaintballPalette.Cyan : PaintballPalette.TeamBlue;
            Color redBase = _practice ? PaintballPalette.ShieldGlow : PaintballPalette.TeamRed;
            _blueAccent.color = Color.Lerp(blueBase.WithAlpha(PaintballPalette.AccentAlpha), Color.white, 1f - _bluePunch);
            _redAccent.color = Color.Lerp(redBase.WithAlpha(PaintballPalette.AccentAlpha), Color.white, 1f - _redPunch);

            if (_winnerBlue) _blueAccent.color = Color.white;
            if (_winnerRed) _redAccent.color = Color.white;
        }
    }
}
