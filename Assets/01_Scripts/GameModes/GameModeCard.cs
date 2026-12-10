using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Skyfall.Core;
using Skyfall.UI.PaintballHUD;

namespace Skyfall.GameModes
{
    public class GameModeCard : MonoBehaviour
    {
        [SerializeField] private GameModeType _modeType;
        [SerializeField] private Image _background;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _description;
        [SerializeField] private TextMeshProUGUI _players;
        [SerializeField] private TextMeshProUGUI _duration;
        [SerializeField] private TextMeshProUGUI _objective;
        [SerializeField] private Button _selectButton;
        [SerializeField] private Image _selectedBorder;

        public GameModeType ModeType => _modeType;
        public event System.Action<GameModeType> OnSelected;

        private bool _isSelected;

        private void Awake()
        {
            if (_selectButton != null)
                _selectButton.onClick.AddListener(() => OnSelected?.Invoke(_modeType));
        }

        public void Setup(GameModeConfig config)
        {
            if (config == null) return;

            _modeType = config.ModeType;
            _title.text = config.DisplayName;
            _description.text = config.Description;
            _players.text = $"{config.MaxPlayers} JUGADORES";
            _duration.text = $"{Mathf.RoundToInt(config.MatchDuration / 60f)} MIN";
            
            string objective = config.ModeType switch
            {
                GameModeType.TeamDeathmatch => $"{config.ScoreLimit} ELIMINACIONES",
                GameModeType.CaptureTheFlag => $"{config.CapturesToWin} CAPTURAS",
                GameModeType.Domination => $"{config.ScoreLimit} PUNTOS",
                GameModeType.LastSurvivor => "SUPERVIVENCIA",
                _ => ""
            };
            _objective.text = objective;

            Color modeColor = _modeType switch
            {
                GameModeType.TeamDeathmatch => PaintballPalette.TeamRed,
                GameModeType.CaptureTheFlag => PaintballPalette.Warning,
                GameModeType.Domination => PaintballPalette.TeamBlue,
                GameModeType.LastSurvivor => PaintballPalette.Garnet,
                _ => PaintballPalette.Cyan
            };
            
            if (_background != null) _background.color = modeColor;
            if (_icon != null) _icon.color = modeColor;
        }

        public void SetSelected(bool selected)
        {
            _isSelected = selected;
            if (_selectedBorder != null) _selectedBorder.enabled = selected;
        }
    }
}

