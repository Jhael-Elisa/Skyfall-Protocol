using System.Collections;
using Skyfall.Core;
using Skyfall.Survival;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Skyfall.UI
{
    /// <summary>
    /// Lógica del menú principal: navegación entre paneles, ajustes persistentes y arranque
    /// de la expedición. Depende de <see cref="MainMenuView"/> como contrato visual.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuController : MonoBehaviour
    {
        private enum Panel
        {
            Main,
            Manual,
            Settings,
            Credits,
            Coop
        }

        [SerializeField] private string gameplaySceneName = "Valle del Refugio";
        [SerializeField] private string tutorialSceneName = "Tutorial de Paintball";
        [SerializeField] private float fadeDuration = 0.22f;

        private MainMenuView view;
        private Panel currentPanel = Panel.Main;
        private GameObject lastMainSelection;
        private bool transitioning;
        private CharacterRegistry registry;
        private int characterIndex;

        private void Awake()
        {
            EnsureEventSystem();

            view = MainMenuUIFactory.Build(transform);
            view.FadeOverlay = MainMenuUIFactory.BuildFadeOverlay(transform);

            WireActions();
            registry = CharacterRegistry.Load();
            OnlineRoom.Ensure().Changed += RefreshRoom;
            view.Coop.CreateRoomButton.onClick.AddListener(CreateRoom);
            view.Coop.CopyCodeButton.onClick.AddListener(() => GUIUtility.systemCopyBuffer = OnlineRoom.Instance.Code ?? "");
            view.Coop.PreviousCharacterButton.onClick.AddListener(() => SelectCharacter(-1));
            view.Coop.NextCharacterButton.onClick.AddListener(() => SelectCharacter(1));
            RefreshRoom();
            SyncSettings();

            view.SetVersion("v" + Application.version + "  ·  MVP EXPO");
            view.SetContinueAvailable(GameSettings.HasSave && SaveSystem.Exists);
            UpdateMainStatus();
            ApplySavedScale();
        }

        private void Start()
        {
            StartCoroutine(SelectFirstButton());
        }

        private void Update()
        {
            if (transitioning || Keyboard.current == null)
                return;

            if (Keyboard.current.escapeKey.wasPressedThisFrame && currentPanel != Panel.Main)
                ClosePanel();
        }

        private IEnumerator SelectFirstButton()
        {
            yield return null;
            Button first = GameSettings.HasSave && SaveSystem.Exists ? view.ContinueButton : view.NewGameButton;
            EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        private void WireActions()
        {
            view.ContinueButton.onClick.AddListener(ContinueExpedition);
            view.NewGameButton.onClick.AddListener(NewExpedition);
            view.CoopButton.onClick.AddListener(() => OpenPanel(Panel.Coop));
            view.ManualButton.onClick.AddListener(() => OpenPanel(Panel.Manual));
            view.SettingsButton.onClick.AddListener(() => OpenPanel(Panel.Settings));
            view.CreditsButton.onClick.AddListener(() => OpenPanel(Panel.Credits));
            view.QuitButton.onClick.AddListener(Quit);

            view.Manual.BackButton.onClick.AddListener(ClosePanel);
            view.Settings.Panel.BackButton.onClick.AddListener(ClosePanel);
            view.Credits.BackButton.onClick.AddListener(ClosePanel);
            view.Coop.BackButton.onClick.AddListener(ClosePanel);
            view.Coop.SearchButton.onClick.AddListener(SearchRoom);

            view.Settings.ResetButton.onClick.AddListener(ResetSettings);

            SettingsControls settings = view.Settings;

            settings.Master.onValueChanged.AddListener(value =>
            {
                GameSettings.MasterVolume = value;
                GameSettings.ApplyAudio();
                settings.MasterValue.text = Percent(value);
            });
            settings.Music.onValueChanged.AddListener(value =>
            {
                GameSettings.MusicVolume = value;
                settings.MusicValue.text = Percent(value);
            });
            settings.Sfx.onValueChanged.AddListener(value =>
            {
                GameSettings.SfxVolume = value;
                settings.SfxValue.text = Percent(value);
            });
            settings.Sensitivity.onValueChanged.AddListener(value =>
            {
                GameSettings.MouseSensitivity = value;
                settings.SensitivityValue.text = value.ToString("0.00");
            });
            settings.UIScale.onValueChanged.AddListener(value =>
            {
                GameSettings.UIScale = value;
                settings.UIScaleValue.text = Percent(value);
                view.ApplyScale(value);
            });
            settings.Subtitles.onValueChanged.AddListener(value => GameSettings.Subtitles = value);
            settings.ReduceFlashes.onValueChanged.AddListener(value => GameSettings.ReduceFlashes = value);
        }

        private void SyncSettings()
        {
            SettingsControls settings = view.Settings;

            settings.Master.value = GameSettings.MasterVolume;
            settings.MasterValue.text = Percent(GameSettings.MasterVolume);
            settings.Music.value = GameSettings.MusicVolume;
            settings.MusicValue.text = Percent(GameSettings.MusicVolume);
            settings.Sfx.value = GameSettings.SfxVolume;
            settings.SfxValue.text = Percent(GameSettings.SfxVolume);
            settings.Sensitivity.value = GameSettings.MouseSensitivity;
            settings.SensitivityValue.text = GameSettings.MouseSensitivity.ToString("0.00");
            settings.UIScale.value = GameSettings.UIScale;
            settings.UIScaleValue.text = Percent(GameSettings.UIScale);
            settings.Subtitles.isOn = GameSettings.Subtitles;
            settings.ReduceFlashes.isOn = GameSettings.ReduceFlashes;
        }

        private void ApplySavedScale()
        {
            view.ApplyScale(GameSettings.UIScale);
            GameSettings.ApplyAudio();
        }

        private void ResetSettings()
        {
            GameSettings.ResetToDefaults();
            SyncSettings();
            ApplySavedScale();
            view.SetStatus("AJUSTES RESTABLECIDOS", UITheme.Aether);
        }

        private void UpdateMainStatus()
        {
            if (GameSettings.HasSave && SaveSystem.Exists)
                view.SetStatus("EXPEDICIÓN DISPONIBLE", UITheme.Aether);
            else
                view.SetStatus("SIN EXPEDICIÓN PREVIA", UITheme.Gold);
        }

        private void NewExpedition()
        {
            if (transitioning)
                return;

            GameSettings.MarkExpeditionStarted();
            SaveSystem.Delete();
            StartCoroutine(LoadGameplay());
        }

        private void ContinueExpedition()
        {
            if (transitioning)
                return;

            if (!GameSettings.HasSave || !SaveSystem.Exists)
            {
                view.SetStatus("SIN EXPEDICIÓN GUARDADA", UITheme.Gold);
                return;
            }

            GameSettings.RequestContinue();
            StartCoroutine(LoadGameplay());
        }

        private async void SearchRoom()
        {
            await OnlineRoom.Instance.Join(view.Coop.RoomCode.text, registry.Characters[characterIndex].id, gameplaySceneName);
        }

        private async void CreateRoom() => await OnlineRoom.Instance.Create(registry.Characters[characterIndex].id, gameplaySceneName);

        private void SelectCharacter(int step)
        {
            characterIndex = (characterIndex + step + registry.Characters.Count) % registry.Characters.Count;
            RefreshRoom();
        }

        private void RefreshRoom()
        {
            if (view == null || registry == null) return;
            var character = registry.Characters[characterIndex];
            view.Coop.CharacterText.text = $"{character.displayName}\nVelocidad {character.speed} · Poder {character.power} · Salud {character.health}";
            view.Coop.CharacterColor.color = character.color;
            view.Coop.CharacterColor.sprite = character.portrait;
            var room = OnlineRoom.Instance;
            view.Coop.StatusText.text = room.Status;
            bool editable = !room.Busy && !OnlineRoom.Active;
            view.Coop.CreateRoomButton.interactable = editable;
            view.Coop.SearchButton.interactable = editable;
            view.Coop.PreviousCharacterButton.interactable = editable;
            view.Coop.NextCharacterButton.interactable = editable;
            view.Coop.RoomCode.interactable = editable;
            view.Coop.CopyCodeButton.interactable = !string.IsNullOrEmpty(room.Code);
            view.Coop.BackButton.interactable = !room.Busy;
        }

        private void OnDestroy()
        {
            if (OnlineRoom.Instance != null) OnlineRoom.Instance.Changed -= RefreshRoom;
        }

        private IEnumerator LoadGameplay()
        {
            transitioning = true;
            SetMainButtonsInteractable(false);
            GameSettings.Save();

            yield return FadeOverlay(1f, fadeDuration);

            string destination = GameSettings.LoadSaveRequested ? gameplaySceneName : tutorialSceneName;
            if (!Application.CanStreamedLevelBeLoaded(destination))
            {
                view.SetStatus("ESCENA DE JUEGO NO DISPONIBLE", UITheme.Gold);
                yield return FadeOverlay(0f, fadeDuration);
                SetMainButtonsInteractable(true);
                transitioning = false;
                yield break;
            }

            SceneManager.LoadScene(destination);
        }

        private void SetMainButtonsInteractable(bool interactable)
        {
            foreach (Button button in view.NavigationButtons)
                button.interactable = interactable;
            view.SetContinueAvailable(interactable && GameSettings.HasSave && SaveSystem.Exists);
        }

        private void OpenPanel(Panel panel)
        {
            if (transitioning || currentPanel == panel)
                return;

            lastMainSelection = EventSystem.current.currentSelectedGameObject;
            StartCoroutine(ShowPanel(panel));
        }

        private IEnumerator ShowPanel(Panel panel)
        {
            transitioning = true;

            yield return FadeGroup(view.MainGroup, view.MainGroup.alpha, 0f, 0.16f);
            view.MainGroup.blocksRaycasts = false;
            view.MainGroup.interactable = false;

            MenuPanel target = PanelFor(panel);
            target.Group.blocksRaycasts = true;
            target.Group.interactable = true;

            Vector2 resting = target.Rect.anchoredPosition;
            target.Rect.anchoredPosition = resting + new Vector2(-48f, 0f);

            float elapsed = 0f;
            while (elapsed < 0.24f)
            {
                elapsed += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(elapsed / 0.24f);
                k = 1f - (1f - k) * (1f - k);
                target.Group.alpha = k;
                target.Rect.anchoredPosition = Vector2.Lerp(resting + new Vector2(-48f, 0f), resting, k);
                yield return null;
            }

            target.Group.alpha = 1f;
            target.Rect.anchoredPosition = resting;

            currentPanel = panel;
            transitioning = false;

            EventSystem.current.SetSelectedGameObject(DefaultSelection(panel).gameObject);
        }

        private void ClosePanel()
        {
            if (transitioning || currentPanel == Panel.Main)
                return;

            if (currentPanel == Panel.Coop)
            {
                if (OnlineRoom.Instance.Busy) return;
                OnlineRoom.Instance.Leave();
            }

            StartCoroutine(HidePanel(currentPanel));
        }

        private IEnumerator HidePanel(Panel panel)
        {
            transitioning = true;

            MenuPanel target = PanelFor(panel);
            target.Group.blocksRaycasts = false;
            target.Group.interactable = false;

            yield return FadeGroup(target.Group, target.Group.alpha, 0f, 0.14f);

            if (panel == Panel.Settings)
                GameSettings.Save();

            yield return FadeGroup(view.MainGroup, view.MainGroup.alpha, 1f, 0.18f);
            view.MainGroup.blocksRaycasts = true;
            view.MainGroup.interactable = true;

            currentPanel = Panel.Main;
            transitioning = false;
            UpdateMainStatus();

            GameObject selection = lastMainSelection != null
                ? lastMainSelection
                : (GameSettings.HasSave ? view.ContinueButton.gameObject : view.NewGameButton.gameObject);
            EventSystem.current.SetSelectedGameObject(selection);
        }

        private static IEnumerator FadeGroup(CanvasGroup group, float from, float to, float duration)
        {
            float elapsed = 0f;
            group.alpha = from;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            group.alpha = to;
        }

        private IEnumerator FadeOverlay(float target, float duration)
        {
            CanvasGroup overlay = view.FadeOverlay;
            overlay.blocksRaycasts = target > 0.5f;

            float from = overlay.alpha;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                overlay.alpha = Mathf.Lerp(from, target, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            overlay.alpha = target;
        }

        private MenuPanel PanelFor(Panel panel)
        {
            switch (panel)
            {
                case Panel.Manual: return view.Manual;
                case Panel.Settings: return view.Settings.Panel;
                case Panel.Credits: return view.Credits;
                case Panel.Coop: return view.Coop;
                default: return null;
            }
        }

        private Selectable DefaultSelection(Panel panel)
        {
            switch (panel)
            {
                case Panel.Manual: return view.Manual.BackButton;
                case Panel.Settings: return view.Settings.Master;
                case Panel.Credits: return view.Credits.BackButton;
                case Panel.Coop: return view.Coop.BackButton;
                default: return view.NewGameButton;
            }
        }

        private void Quit()
        {
            if (transitioning)
                return;

            GameSettings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static string Percent(float value)
        {
            return Mathf.RoundToInt(value * 100f) + "%";
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
                return;

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(eventSystem);
        }
    }
}
