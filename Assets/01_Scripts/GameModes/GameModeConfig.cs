using UnityEngine;
using Skyfall.Paintball;

namespace Skyfall.GameModes
{
    /// <summary>
    /// Configuracion base para un modo de juego. Se usa como ScriptableObject para permitir
    /// configurar cada modo por separado en el editor sin modificar codigo.
    /// </summary>
    [CreateAssetMenu(fileName = "New GameModeConfig", menuName = "Skyfall/Game Modes/Game Mode Config")]
    public class GameModeConfig : ScriptableObject
    {
        [Header("Identidad")]
        public GameModeType ModeType = GameModeType.TeamDeathmatch;
        public string DisplayName = "Team Deathmatch";
        [TextArea] public string Description = "";

        [Header("Jugadores y Equipos")]
        [Min(2)] public int MaxPlayers = 8;
        [Min(1)] public int PlayersPerTeam = 4;
        public bool AllowTeamSwitching = false;

        [Header("Duracion y Puntuacion")]
        [Min(60f)] public float MatchDuration = 300f;
        [Min(0)] public int ScoreLimit = 30;
        [Min(0)] public int OvertimeDuration = 60;
        public bool EnableOvertime = true;

        [Header("Reaparicion")]
        public bool EnableRespawn = true;
        [Min(1f)] public float RespawnTime = 3f;
        [Min(0f)] public float SpawnProtectionDuration = 2f;
        public bool SpawnProtectionPreventsShooting = true;
        [Min(1f)] public float MinDistanceFromEnemies = 8f;
        public bool AvoidObstacles = true;

        [Header("Especifico por Modo")]
        // Team Deathmatch
        [Min(1)] public int EliminationsPerPoint = 1;

        // Capture the Flag
        [Min(1)] public int CapturesToWin = 3;
        [Min(1f)] public float FlagReturnTime = 15f;
        public bool FlagAtBaseRequiredToCapture = true;
        public bool ShowFlagCarrierOnHUD = true;
        public bool ShowFlagDirectionOnHUD = true;

        // Domination
        [Min(1)] public int ControlPointsCount = 3;
        [Min(0.5f)] public float CaptureTime = 5f;
        [Min(0.1f)] public float ScoreTickInterval = 1f;
        [Min(1)] public int ScorePerPointPerTick = 1;
        public bool RequireMajorityToCapture = false;
        public bool StopCaptureWhenContested = true;

        // Last Survivor
        public bool IsTeamBased = true;
        public bool EnableSpectatorMode = true;
        [Min(1)] public int MaxRounds = 1;
        public bool SuddenDeathOnTimeUp = false;

        /// <summary>
        /// Crea una configuracion por defecto para el tipo de modo especificado.
        /// </summary>
        public static GameModeConfig CreateDefault(GameModeType type)
        {
            var config = CreateInstance<GameModeConfig>();
            config.ModeType = type;
            config.DisplayName = type.GetDisplayName();
            config.Description = type.GetDescription();
            config.MaxPlayers = type.GetRecommendedPlayers();
            config.PlayersPerTeam = config.MaxPlayers / 2;
            config.MatchDuration = type.GetDefaultDuration();
            config.EnableRespawn = type.SupportsRespawn();
            
            switch (type)
            {
                case GameModeType.TeamDeathmatch:
                    config.ScoreLimit = 30;
                    config.EliminationsPerPoint = 1;
                    break;
                case GameModeType.CaptureTheFlag:
                    config.CapturesToWin = 3;
                    config.FlagReturnTime = 15f;
                    config.FlagAtBaseRequiredToCapture = true;
                    break;
                case GameModeType.Domination:
                    config.ControlPointsCount = 3;
                    config.CaptureTime = 5f;
                    config.ScoreTickInterval = 1f;
                    config.ScorePerPointPerTick = 1;
                    break;
                case GameModeType.LastSurvivor:
                    config.IsTeamBased = true;
                    config.EnableSpectatorMode = true;
                    config.MaxRounds = 1;
                    break;
            }
            
            return config;
        }
    }
}
