using System;
using System.Text;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Skyfall.Core
{
    public sealed class OnlineRoom : MonoBehaviour
    {
        public static OnlineRoom Instance { get; private set; }
        public static bool Active => Instance != null && Instance.manager != null && Instance.manager.IsListening;
        public string Code { get; private set; }
        public string Status { get; private set; } = "Elige personaje y crea una sala o introduce un código.";
        public bool Busy { get; private set; }
        public event Action Changed;
        private NetworkManager manager;
        private string sceneName;
        private bool loading;
        private bool leaving;
        private readonly System.Collections.Generic.Dictionary<ulong, string> choices = new();

        public static OnlineRoom Ensure()
        {
            if (Instance != null) return Instance;
            Instance = FindAnyObjectByType<OnlineRoom>();
            if (Instance != null) return Instance;
            var root = new GameObject("OnlineRoom");
            DontDestroyOnLoad(root);
            Instance = root.AddComponent<OnlineRoom>();
            return Instance;
        }

        private void SetStatus(string value) { Status = value; Changed?.Invoke(); }

        private async Task Prepare(string characterId, string gameplayScene)
        {
            CharacterRegistry.Load().GetCharacter(characterId);
            if (!Application.CanStreamedLevelBeLoaded(gameplayScene))
                throw new InvalidOperationException("La escena de juego no está incluida en el build.");
            if (string.IsNullOrEmpty(Application.cloudProjectId))
                throw new InvalidOperationException("Vincula el proyecto en Project Settings > Services para usar salas por Internet.");
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
            sceneName = gameplayScene;
            var root = new GameObject("RoomNetwork");
            DontDestroyOnLoad(root);
            var transport = root.AddComponent<UnityTransport>();
            manager = root.AddComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig();
            manager.NetworkConfig.NetworkTransport = transport;
            manager.NetworkConfig.PlayerPrefab = Resources.Load<GameObject>("OnlinePlayer");
            if (manager.NetworkConfig.PlayerPrefab == null) throw new InvalidOperationException("Falta el prefab OnlinePlayer.");
            manager.NetworkConfig.ConnectionApproval = true;
            manager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(characterId);
            manager.ConnectionApprovalCallback = Approve;
            manager.OnClientConnectedCallback += Connected;
            manager.OnClientDisconnectCallback += Disconnected;
        }

        public async Task Create(string characterId, string gameplayScene)
        {
            if (Busy || Active) return;
            Busy = true; SetStatus("Creando sala…");
            try
            {
                await Prepare(characterId, gameplayScene);
                var allocation = await RelayService.Instance.CreateAllocationAsync(1);
                manager.GetComponent<UnityTransport>().SetRelayServerData(allocation.ToRelayServerData("dtls"));
                Code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                if (!manager.StartHost()) throw new InvalidOperationException("No se pudo iniciar la sala.");
                SetStatus($"Código: {Code} · Esperando al segundo jugador (1/2)");
            }
            catch (Exception e) { Cleanup(); SetStatus(e.Message); }
            finally { Busy = false; Changed?.Invoke(); }
        }

        public async Task Join(string code, string characterId, string gameplayScene)
        {
            if (Busy || Active) return;
            code = code.Trim().ToUpperInvariant();
            if (code.Length != 6) { SetStatus("Introduce el código de sala de 6 caracteres."); return; }
            Busy = true; SetStatus("Conectando…");
            try
            {
                await Prepare(characterId, gameplayScene);
                var allocation = await RelayService.Instance.JoinAllocationAsync(code);
                manager.GetComponent<UnityTransport>().SetRelayServerData(allocation.ToRelayServerData("dtls"));
                Code = code;
                if (!manager.StartClient()) throw new InvalidOperationException("No se pudo conectar.");
                SetStatus("Conectando con el anfitrión…");
            }
            catch (Exception e) { Cleanup(); SetStatus("No se pudo entrar: " + e.Message); }
            finally { Busy = false; Changed?.Invoke(); }
        }

        private void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.Approved = false;
            response.CreatePlayerObject = false;
            response.Pending = false;
            if (loading || manager.ConnectedClientsIds.Count >= 2) { response.Reason = "Sala llena o partida iniciada."; return; }
            try
            {
                if (request.Payload.Length > 128) throw new ArgumentException();
                var id = Encoding.UTF8.GetString(request.Payload);
                CharacterRegistry.Load().GetCharacter(id);
                choices[request.ClientNetworkId] = id;
                response.Approved = true;
                response.CreatePlayerObject = true;
            }
            catch { response.Reason = "Personaje no válido o versiones incompatibles."; }
        }

        public string CharacterFor(ulong owner) => choices.TryGetValue(owner, out var id) ? id : null;

        private void Connected(ulong client)
        {
            if (!manager.IsServer || manager.ConnectedClientsIds.Count != 2 || loading) return;
            loading = true;
            GameSettings.StartFreshSession();
            var result = manager.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            if (result != SceneEventProgressStatus.Started) { loading = false; SetStatus("No se pudo cargar la escena: " + result); }
        }

        private void Disconnected(ulong client)
        {
            if (leaving) return;
            choices.Remove(client);
            if (!loading && manager.IsServer) { SetStatus($"Código: {Code} · Esperando al segundo jugador (1/2)"); return; }
            string reason = manager.DisconnectReason;
            Leave();
            SetStatus(string.IsNullOrEmpty(reason) ? "La sala se cerró o se perdió la conexión." : reason);
        }

        public void Leave()
        {
            bool returnToMenu = loading || SceneManager.GetActiveScene().name == sceneName;
            Cleanup();
            Time.timeScale = 1f;
            GameUIState.BlocksGameplay = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (returnToMenu) SceneManager.LoadScene("MainMenu");
            SetStatus("Sala cerrada. Puedes crear otra o unirte.");
        }

        private void Cleanup()
        {
            leaving = true;
            if (manager != null)
            {
                manager.OnClientConnectedCallback -= Connected;
                manager.OnClientDisconnectCallback -= Disconnected;
                manager.Shutdown();
                Destroy(manager.gameObject);
                manager = null;
            }
            choices.Clear(); Code = null; loading = false; leaving = false;
        }

        private void OnDestroy() { if (Instance == this) { Cleanup(); Instance = null; } }
    }
}

