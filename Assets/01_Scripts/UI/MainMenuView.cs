using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.UI
{
    /// <summary>Controles visuales de un panel secundario del menú.</summary>
    public sealed class MenuPanel
    {
        public GameObject Root;
        public RectTransform Rect;
        public CanvasGroup Group;
        public Button BackButton;
        public Button SearchButton;
        public Text StatusText;
        public Button CreateRoomButton;
        public Button CopyCodeButton;
        public Button PreviousCharacterButton;
        public Button NextCharacterButton;
        public InputField RoomCode;
        public Text CharacterText;
        public Image CharacterColor;
    }

    /// <summary>Referencias de los ajustes enlazados a <see cref="Core.GameSettings"/>.</summary>
    public sealed class SettingsControls
    {
        public Slider Master;
        public Slider Music;
        public Slider Sfx;
        public Slider Sensitivity;
        public Slider UIScale;
        public Toggle Subtitles;
        public Toggle ReduceFlashes;
        public Text MasterValue;
        public Text MusicValue;
        public Text SfxValue;
        public Text SensitivityValue;
        public Text UIScaleValue;
        public Button ResetButton;
        public MenuPanel Panel;
    }

    /// <summary>
    /// Vista tonta del menú principal: solo expone referencias y operaciones visuales.
    /// Toda la lógica vive en <see cref="MainMenuController"/>.
    /// </summary>
    public sealed class MainMenuView
    {
        public Canvas Canvas;
        public CanvasScaler Scaler;
        public CanvasGroup MainGroup;
        public RectTransform MainPanel;
        public Button ContinueButton;
        public Button NewGameButton;
        public Button CoopButton;
        public Button ManualButton;
        public Button SettingsButton;
        public Button CreditsButton;
        public Button QuitButton;
        public Button[] NavigationButtons;
        public Text StatusText;
        public Text VersionText;
        public SettingsControls Settings;
        public MenuPanel Manual;
        public MenuPanel Credits;
        public MenuPanel Coop;
        public CanvasGroup FadeOverlay;

        public void SetContinueAvailable(bool available)
        {
            ContinueButton.interactable = available;
        }

        public void SetStatus(string message, Color color)
        {
            StatusText.text = message;
            StatusText.color = color;
        }

        public void SetVersion(string version)
        {
            VersionText.text = version;
        }

        /// <summary>Aplica el escalado de UI ajustando la resolución de referencia del canvas.</summary>
        public void ApplyScale(float scale)
        {
            float clamped = Mathf.Clamp(scale, 0.8f, 1.25f);
            Scaler.referenceResolution = new Vector2(1920f, 1080f) / clamped;
        }
    }
}
