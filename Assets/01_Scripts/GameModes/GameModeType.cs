using System;

namespace Skyfall.GameModes
{
    public enum GameModeType
    {
        None = 0,
        TeamDeathmatch = 1,
        CaptureTheFlag = 2,
        Domination = 3,
        LastSurvivor = 4
    }

    public static class GameModeTypeExtensions
    {
        public static string GetDisplayName(this GameModeType type)
        {
            return type switch
            {
                GameModeType.TeamDeathmatch => "Team Deathmatch",
                GameModeType.CaptureTheFlag => "Capture the Flag",
                GameModeType.Domination => "Domination",
                GameModeType.LastSurvivor => "Last Survivor",
                _ => "Unknown"
            };
        }

        public static string GetDescription(this GameModeType type)
        {
            return type switch
            {
                GameModeType.TeamDeathmatch => "Dos equipos compiten por el mayor numero de eliminaciones.",
                GameModeType.CaptureTheFlag => "Captura la bandera enemiga y llevala a tu base.",
                GameModeType.Domination => "Controla tres puntos estrategicos para ganar puntos.",
                GameModeType.LastSurvivor => "Sobrevive hasta ser el ultimo en pie. Sin reapariciones.",
                _ => "Modo de juego no definido."
            };
        }

        public static int GetRecommendedPlayers(this GameModeType type)
        {
            return type switch
            {
                GameModeType.TeamDeathmatch => 8,
                GameModeType.CaptureTheFlag => 8,
                GameModeType.Domination => 8,
                GameModeType.LastSurvivor => 8,
                _ => 8
            };
        }

        public static float GetDefaultDuration(this GameModeType type)
        {
            return type switch
            {
                GameModeType.TeamDeathmatch => 300f,
                GameModeType.CaptureTheFlag => 480f,
                GameModeType.Domination => 480f,
                GameModeType.LastSurvivor => 300f,
                _ => 300f
            };
        }

        public static bool SupportsRespawn(this GameModeType type)
        {
            return type switch
            {
                GameModeType.TeamDeathmatch => true,
                GameModeType.CaptureTheFlag => true,
                GameModeType.Domination => true,
                GameModeType.LastSurvivor => false,
                _ => false
            };
        }

        public static bool IsTeamBased(this GameModeType type)
        {
            return type switch
            {
                GameModeType.TeamDeathmatch => true,
                GameModeType.CaptureTheFlag => true,
                GameModeType.Domination => true,
                GameModeType.LastSurvivor => true,
                _ => false
            };
        }
    }
}