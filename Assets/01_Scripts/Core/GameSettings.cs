using UnityEngine;

namespace Skyfall.Core
{
    /// <summary>
    /// Preferencias persistentes compartidas por el menú y el gameplay. Los valores se aplican en
    /// memoria al instante; <see cref="Save"/> escribe a disco al cerrar un panel o salir.
    /// </summary>
    public static class GameSettings
    {
        private const string MasterVolumeKey = "Skyfall.Settings.MasterVolume";
        private const string MusicVolumeKey = "Skyfall.Settings.MusicVolume";
        private const string SfxVolumeKey = "Skyfall.Settings.SfxVolume";
        private const string MouseSensitivityKey = "Skyfall.Settings.MouseSensitivity";
        private const string UIScaleKey = "Skyfall.Settings.UIScale";
        private const string SubtitlesKey = "Skyfall.Settings.Subtitles";
        private const string ReduceFlashesKey = "Skyfall.Settings.ReduceFlashes";
        private const string SaveExistsKey = "Skyfall.Save.Exists";

        public const float DefaultMasterVolume = 0.85f;
        public const float DefaultMusicVolume = 0.7f;
        public const float DefaultSfxVolume = 0.85f;
        public const float DefaultMouseSensitivity = 1f;
        public const float DefaultUIScale = 1f;
        public const bool DefaultSubtitles = true;
        public const bool DefaultReduceFlashes = false;

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat(MasterVolumeKey, DefaultMasterVolume);
            set => PlayerPrefs.SetFloat(MasterVolumeKey, Mathf.Clamp01(value));
        }

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(MusicVolumeKey, DefaultMusicVolume);
            set => PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value));
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(SfxVolumeKey, DefaultSfxVolume);
            set => PlayerPrefs.SetFloat(SfxVolumeKey, Mathf.Clamp01(value));
        }

        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat(MouseSensitivityKey, DefaultMouseSensitivity);
            set => PlayerPrefs.SetFloat(MouseSensitivityKey, Mathf.Clamp(value, 0.25f, 2f));
        }

        public static float UIScale
        {
            get => PlayerPrefs.GetFloat(UIScaleKey, DefaultUIScale);
            set => PlayerPrefs.SetFloat(UIScaleKey, Mathf.Clamp(value, 0.8f, 1.25f));
        }

        public static bool Subtitles
        {
            get => PlayerPrefs.GetInt(SubtitlesKey, DefaultSubtitles ? 1 : 0) == 1;
            set => PlayerPrefs.SetInt(SubtitlesKey, value ? 1 : 0);
        }

        public static bool ReduceFlashes
        {
            get => PlayerPrefs.GetInt(ReduceFlashesKey, DefaultReduceFlashes ? 1 : 0) == 1;
            set => PlayerPrefs.SetInt(ReduceFlashesKey, value ? 1 : 0);
        }

        private static bool loadSaveRequested;

        public static bool HasSave => PlayerPrefs.GetInt(SaveExistsKey, 0) == 1;

        /// <summary>
        /// La escena de juego solo carga la partida si el menú pidió "Continuar"; al entrar
        /// directamente en Play desde el editor se empieza limpio.
        /// </summary>
        public static bool LoadSaveRequested => loadSaveRequested;

        public static void RequestContinue()
        {
            loadSaveRequested = true;
        }

        public static bool ConsumeLoadRequest()
        {
            bool requested = loadSaveRequested;
            loadSaveRequested = false;
            return requested;
        }

        /// <summary>Marca el inicio de una expedición nueva: todavía no hay nada guardado.</summary>
        public static void MarkExpeditionStarted()
        {
            loadSaveRequested = false;
            PlayerPrefs.SetInt(SaveExistsKey, 0);
            PlayerPrefs.Save();
        }

        public static void StartFreshSession()
        {
            loadSaveRequested = false;
        }

        /// <summary>El juego ya tiene una partida guardada que se puede continuar.</summary>
        public static void MarkSaveAvailable()
        {
            PlayerPrefs.SetInt(SaveExistsKey, 1);
            PlayerPrefs.Save();
        }

        public static void ClearSave()
        {
            loadSaveRequested = false;
            PlayerPrefs.DeleteKey(SaveExistsKey);
            PlayerPrefs.Save();
        }

        /// <summary>Aplica el volumen maestro global. Música y efectos quedan listos para un mixer futuro.</summary>
        public static void ApplyAudio() => AudioListener.volume = MasterVolume;

        public static void ResetToDefaults()
        {
            MasterVolume = DefaultMasterVolume;
            MusicVolume = DefaultMusicVolume;
            SfxVolume = DefaultSfxVolume;
            MouseSensitivity = DefaultMouseSensitivity;
            UIScale = DefaultUIScale;
            Subtitles = DefaultSubtitles;
            ReduceFlashes = DefaultReduceFlashes;
            Save();
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
