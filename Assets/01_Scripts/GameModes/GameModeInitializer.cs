using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Skyfall.Core;
using Skyfall.Paintball;
namespace Skyfall.GameModes
{
/// <summary>
/// Inicializador del sistema de modos de juego. Se encarga de configurar
/// los gestores compartidos al cargar la escena de juego.
/// </summary>
public class GameModeInitializer : MonoBehaviour
{
public static GameModeInitializer Instance { get; private set; }
[Header("Configuracion Automatica")]
[SerializeField] private bool _autoInitialize = true;
[SerializeField] private bool _createMissingManagers = true;
private GameModeManager _modeManager;
private TeamManager _teamManager;
private PlayerSpawnManager _spawnManager;
private MatchTimer _matchTimer;
private GameModeHUDAdapter _hudAdapter;
private void Awake()
{
if (Instance != null && Instance != this)
{
Destroy(gameObject);
return;
}
Instance = this;
DontDestroyOnLoad(gameObject);
}
private void Start()
{
if (_autoInitialize)
{
InitializeGameModeSystem();
}
}
public void InitializeGameModeSystem()
{
// Crear o encontrar TeamManager
_teamManager = FindObjectOfType<TeamManager>();
if (_teamManager == null && _createMissingManagers)
{
var go = new GameObject("TeamManager");
_teamManager = go.AddComponent<TeamManager>();
}
// Crear o encontrar PlayerSpawnManager
_spawnManager = FindObjectOfType<PlayerSpawnManager>();
if (_spawnManager == null && _createMissingManagers)
{
var go = new GameObject("PlayerSpawnManager");
_spawnManager = go.AddComponent<PlayerSpawnManager>();
}
// Crear o encontrar MatchTimer
_matchTimer = FindObjectOfType<MatchTimer>();
if (_matchTimer == null && _createMissingManagers)
{
var go = new GameObject("MatchTimer");
_matchTimer = go.AddComponent<MatchTimer>();
}
// Crear o encontrar GameModeManager
_modeManager = FindObjectOfType<GameModeManager>();
if (_modeManager == null && _createMissingManagers)
{
var go = new GameObject("GameModeManager");
_modeManager = go.AddComponent<GameModeManager>();
}
// Crear o encontrar GameModeHUDAdapter
_hudAdapter = FindObjectOfType<GameModeHUDAdapter>();
if (_hudAdapter == null && _createMissingManagers)
{
var go = new GameObject("GameModeHUDAdapter");
_hudAdapter = go.AddComponent<GameModeHUDAdapter>();
}
// Auto-registrar puntos de aparición
if (_spawnManager != null)
{
var markers = FindObjectsOfType<TeamSpawnPointMarker>();
foreach (var marker in markers)
{
_spawnManager.RegisterSpawnPoint(marker.Team, marker.transform, marker.Weight);
}
}
}
public void ChangeMode(GameModeType modeType)
{
if (_modeManager != null)
_modeManager.SelectMode(modeType);
}
public void StartMatch()
{
if (_modeManager != null)
_modeManager.StartMatch();
}
public void EndMatch()
{
if (_modeManager != null)
_modeManager.EndMatch();
}
}
}
