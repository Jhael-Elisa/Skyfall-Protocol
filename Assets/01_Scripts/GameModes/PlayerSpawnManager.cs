using System.Collections.Generic;
using UnityEngine;
using Skyfall.GameModes;
using Skyfall.Core;
namespace Skyfall.GameModes
{
/// <summary>
/// Punto de aparición para un equipo específico.
/// </summary>
[System.Serializable]
public class TeamSpawnPoint
{
public TeamId Team;
public Transform Transform;
public float Weight = 1f;
}
/// <summary>
/// Gestiona la reaparición de jugadores: puntos de aparición, selección segura, protección.
/// </summary>
public class PlayerSpawnManager : MonoBehaviour
{
public static PlayerSpawnManager Instance { get; private set; }
[Header("Puntos de Aparición")]
[SerializeField] private List<TeamSpawnPoint> _spawnPoints = new List<TeamSpawnPoint>();
[Header("Configuracion de Seguridad")]
[SerializeField, Min(1f)] private float _minDistanceFromEnemies = 8f;
[SerializeField, Min(0f)] private float _spawnProtectionDuration = 2f;
[SerializeField] private bool _spawnProtectionPreventsShooting = true;
[SerializeField] private bool _avoidObstacles = true;
[SerializeField] private LayerMask _obstacleLayers = -1;
private TeamManager _teamManager;
private GameModeConfig _currentConfig;
public event System.Action<ulong, Vector3, Quaternion> OnPlayerSpawned;
public event System.Action<ulong> OnSpawnProtectionEnded;
private readonly Dictionary<ulong, float> _spawnProtectionTimers = new Dictionary<ulong, float>();
private void Awake()
{
if (Instance != null && Instance != this)
{
Destroy(gameObject);
return;
}
Instance = this;
}
private void OnDestroy()
{
if (Instance == this) Instance = null;
}
private void Update()
{
// Actualizar temporizadores de protección de aparición
var toRemove = new List<ulong>();
foreach (var kvp in _spawnProtectionTimers)
{
_spawnProtectionTimers[kvp.Key] -= Time.deltaTime;
if (_spawnProtectionTimers[kvp.Key] <= 0f)
{
toRemove.Add(kvp.Key);
}
}
foreach (var id in toRemove)
{
_spawnProtectionTimers.Remove(id);
OnSpawnProtectionEnded?.Invoke(id);
}
}
/// <summary>
/// Inicializa el gestor con la configuración del modo actual.
/// </summary>
public void Initialize(GameModeConfig config, TeamManager teamManager)
{
_currentConfig = config;
_teamManager = teamManager;
if (config != null)
{
_minDistanceFromEnemies = config.MinDistanceFromEnemies;
_spawnProtectionDuration = config.SpawnProtectionDuration;
_spawnProtectionPreventsShooting = config.SpawnProtectionPreventsShooting;
_avoidObstacles = config.AvoidObstacles;
}
}
/// <summary>
/// Registra un punto de aparición.
/// </summary>
public void RegisterSpawnPoint(TeamId team, Transform transform, float weight = 1f)
{
_spawnPoints.Add(new TeamSpawnPoint { Team = team, Transform = transform, Weight = weight });
}
/// <summary>
/// Limpia todos los puntos de aparición registrados.
/// </summary>
public void ClearSpawnPoints()
{
_spawnPoints.Clear();
}
/// <summary>
/// Encuentra el mejor punto de aparición para un equipo.
/// </summary>
public Vector3 FindBestSpawnPoint(TeamId team, out Quaternion rotation)
{
var candidates = _spawnPoints.FindAll(sp => sp.Team == team);
if (candidates.Count == 0)
{
// Fallback: posición por defecto
rotation = Quaternion.identity;
return team == TeamId.Blue ? new Vector3(-10f, 1f, 0f) : new Vector3(10f, 1f, 0f);
}
// Filtrar puntos seguros (lejos de enemigos)
var safeCandidates = new List<TeamSpawnPoint>();
foreach (var candidate in candidates)
{
if (IsSpawnPointSafe(candidate.Transform.position, team))
{
safeCandidates.Add(candidate);
}
}
TeamSpawnPoint selected;
if (safeCandidates.Count > 0)
{
selected = WeightedRandomSelect(safeCandidates);
}
else
{
// Si no hay puntos seguros, usar el menos peligroso
selected = GetLeastDangerousSpawnPoint(candidates, team);
}
rotation = selected.Transform.rotation;
return selected.Transform.position;
}
/// <summary>
/// Hace aparecer a un jugador en el mejor punto disponible.
/// </summary>
public void SpawnPlayer(ulong clientId, TeamId team)
{
var position = FindBestSpawnPoint(team, out var rotation);
// Aplicar protección de aparición
if (_spawnProtectionDuration > 0f)
{
_spawnProtectionTimers[clientId] = _spawnProtectionDuration;
}
OnPlayerSpawned?.Invoke(clientId, position, rotation);
}
/// <summary>
/// Verifica si un jugador tiene protección de aparición activa.
/// </summary>
public bool HasSpawnProtection(ulong clientId)
{
return _spawnProtectionTimers.ContainsKey(clientId);
}
/// <summary>
/// Verifica si la protección de aparición impide disparar.
/// </summary>
public bool SpawnProtectionPreventsShooting()
{
return _spawnProtectionPreventsShooting;
}
/// <summary>
/// Obtiene el tiempo restante de protección de aparición.
/// </summary>
public float GetSpawnProtectionRemaining(ulong clientId)
{
return _spawnProtectionTimers.GetValueOrDefault(clientId, 0f);
}
private bool IsSpawnPointSafe(Vector3 position, TeamId team)
{
// Verificar distancia a enemigos
var players = OnlinePlayer.ActivePlayers;
foreach (var player in players)
{
if (player == null || !player.IsSpawned) continue;
var playerTeam = _teamManager?.GetPlayerTeam(player.OwnerClientId) ?? TeamId.None;
if (playerTeam != team && playerTeam != TeamId.None)
{
float dist = Vector3.Distance(position, player.transform.position);
if (dist < _minDistanceFromEnemies) return false;
}
}
// Verificar obstáculos
if (_avoidObstacles)
{
if (Physics.CheckSphere(position, 1.5f, _obstacleLayers, QueryTriggerInteraction.Ignore))
return false;
}
return true;
}
private TeamSpawnPoint GetLeastDangerousSpawnPoint(List<TeamSpawnPoint> candidates, TeamId team)
{
TeamSpawnPoint best = candidates[0];
float bestScore = float.MaxValue;
foreach (var candidate in candidates)
{
float score = 0f;
var players = OnlinePlayer.ActivePlayers;
foreach (var player in players)
{
if (player == null || !player.IsSpawned) continue;
var playerTeam = _teamManager?.GetPlayerTeam(player.OwnerClientId) ?? TeamId.None;
if (playerTeam != team && playerTeam != TeamId.None)
{
float dist = Vector3.Distance(candidate.Transform.position, player.transform.position);
score += Mathf.Max(0f, _minDistanceFromEnemies - dist);
}
}
if (score < bestScore)
{
bestScore = score;
best = candidate;
}
}
return best;
}
private TeamSpawnPoint WeightedRandomSelect(List<TeamSpawnPoint> candidates)
{
float totalWeight = 0f;
foreach (var c in candidates) totalWeight += c.Weight;
float random = Random.Range(0f, totalWeight);
float current = 0f;
foreach (var c in candidates)
{
current += c.Weight;
if (random <= current) return c;
}
return candidates[candidates.Count - 1];
}
}
}
