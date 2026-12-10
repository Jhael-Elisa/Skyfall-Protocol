using UnityEngine;
using Skyfall.GameModes;
namespace Skyfall.GameModes
{
/// <summary>
/// Marcador de punto de aparición para equipos. Colocar en la escena para definir
/// dónde aparecen los jugadores de cada equipo.
/// </summary>
[DisallowMultipleComponent]
public class TeamSpawnPointMarker : MonoBehaviour
{
[Header("Configuracion")]
[SerializeField] private TeamId _team = TeamId.Blue;
[SerializeField, Min(0.1f)] private float _weight = 1f;
public TeamId Team => _team;
public float Weight => _weight;
#if UNITY_EDITOR
private void OnDrawGizmos()
{
Color gizmoColor = _team == TeamId.Blue ? Color.blue : Color.red;
gizmoColor.a = 0.5f;
Gizmos.color = gizmoColor;
Gizmos.DrawSphere(transform.position, 1f);
Gizmos.DrawWireSphere(transform.position, 1f);
// Flecha indicando dirección
Gizmos.color = Color.white;
Gizmos.DrawRay(transform.position, transform.forward * 2f);
}
private void OnDrawGizmosSelected()
{
Color gizmoColor = _team == TeamId.Blue ? Color.blue : Color.red;
Gizmos.color = gizmoColor;
Gizmos.DrawWireSphere(transform.position, 1.5f);
}
#endif
}
}
