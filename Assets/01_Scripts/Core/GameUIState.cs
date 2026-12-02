namespace Skyfall.Core
{
    /// <summary>
    /// Estado compartido de interfaz. Mientras haya un panel abierto, la lectura de entrada
    /// devuelve movimiento cero para que el jugador no camine a ciegas detrás del menú.
    /// </summary>
    public static class GameUIState
    {
        public static bool BlocksGameplay { get; set; }

        public static void Reset()
        {
            BlocksGameplay = false;
        }
    }
}
