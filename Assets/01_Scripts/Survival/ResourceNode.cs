using System.Collections;
using System.Collections.Generic;
using Skyfall.Interaction;
using UnityEngine;

namespace Skyfall.Survival
{
    /// <summary>
    /// Nodo recolectable (tronco, piedra, fruta, seta...). Al recogerlo se oculta y vuelve a
    /// aparecer pasado un tiempo, de modo que el valle siempre tiene recursos.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ResourceNode : MonoBehaviour
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(1)] private int amount = 1;
        [Tooltip("Segundos mínimos y máximos hasta que el nodo vuelve a aparecer.")]
        [SerializeField] private Vector2 respawnSeconds = new Vector2(80f, 160f);
        [SerializeField, HideInInspector] private string nodeId;
        [SerializeField] private InteractableItem interactable;
        [Tooltip("Apoya la geometría del objeto sobre el suelo al empezar, para que no flote.")]
        [SerializeField] private bool snapToGround = true;

        private static readonly List<ResourceNode> Nodes = new();

        private readonly List<Renderer> renderers = new();
        private readonly List<Collider> colliders = new();
        private Collider[] ownColliders;
        private Coroutine respawnRoutine;
        private float availableAt;
        private bool cached;

        public bool Available { get; private set; } = true;
        public string NodeId => nodeId;
        public ItemDefinition Item => item;
        public int Amount => amount;

        public static IReadOnlyList<ResourceNode> All => Nodes;

        public float RemainingRespawn => Available ? 0f : Mathf.Max(0f, availableAt - Time.time);

        private void Awake()
        {
            if (interactable == null) interactable = GetComponent<InteractableItem>();
            if (string.IsNullOrEmpty(nodeId)) nodeId = System.Guid.NewGuid().ToString("N");
            CacheParts();

            if (snapToGround) SnapToGround();
        }

        private void OnEnable()
        {
            if (!Nodes.Contains(this)) Nodes.Add(this);
            PlayerInteraction.ItemPickedUp += OnPickedUp;
        }

        private void OnDisable()
        {
            Nodes.Remove(this);
            PlayerInteraction.ItemPickedUp -= OnPickedUp;
        }

        private void OnPickedUp(InteractableItem picked)
        {
            if (picked != interactable || !Available) return;
            Harvest();
        }

        /// <summary>Oculta el nodo y programa su reaparición.</summary>
        public void Harvest()
        {
            float delay = Random.Range(respawnSeconds.x, Mathf.Max(respawnSeconds.x, respawnSeconds.y));
            HideFor(delay);
        }

        /// <summary>Restaura un temporizador guardado (carga de partida).</summary>
        public void RestoreTimer(float seconds)
        {
            if (seconds <= 0.5f)
            {
                SetAvailable(true);
                return;
            }

            HideFor(seconds);
        }

        public static void CollectSave(List<SaveNode> into)
        {
            if (into == null) return;

            for (int i = Nodes.Count - 1; i >= 0; i--)
            {
                ResourceNode node = Nodes[i];
                if (node == null)
                {
                    Nodes.RemoveAt(i);
                    continue;
                }

                if (node.Available) continue;
                into.Add(new SaveNode { nodeId = node.nodeId, remaining = node.RemainingRespawn });
            }
        }

        public static void ApplySave(List<SaveNode> nodes)
        {
            if (nodes == null || nodes.Count == 0) return;

            var remainingById = new Dictionary<string, float>();
            foreach (SaveNode saved in nodes)
            {
                if (!string.IsNullOrEmpty(saved.nodeId))
                    remainingById[saved.nodeId] = saved.remaining;
            }

            foreach (ResourceNode node in Nodes)
            {
                if (node == null) continue;
                if (remainingById.TryGetValue(node.nodeId, out float remaining) && remaining > 0f)
                    node.RestoreTimer(remaining);
            }
        }

        private void HideFor(float seconds)
        {
            SetAvailable(false);
            availableAt = Time.time + seconds;

            if (respawnRoutine != null) StopCoroutine(respawnRoutine);
            respawnRoutine = StartCoroutine(RespawnAfter(seconds));
        }

        private IEnumerator RespawnAfter(float seconds)
        {
            float remaining = seconds;
            while (remaining > 0f)
            {
                if (Time.timeScale <= 0f)
                {
                    yield return null;
                    continue;
                }

                remaining -= Time.deltaTime;
                yield return null;
            }

            respawnRoutine = null;
            SetAvailable(true);
        }

        private void SetAvailable(bool available)
        {
            if (!cached) CacheParts();

            Available = available;
            foreach (Renderer renderer in renderers)
                if (renderer != null) renderer.enabled = available;

            foreach (Collider collider in colliders)
                if (collider != null) collider.enabled = available;

            if (interactable != null) interactable.enabled = available;
        }

        private void CacheParts()
        {
            cached = true;
            renderers.Clear();
            colliders.Clear();

            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
                if (!(renderer is ParticleSystemRenderer)) renderers.Add(renderer);

            ownColliders = GetComponentsInChildren<Collider>(true);
            foreach (Collider collider in ownColliders) colliders.Add(collider);
        }

        /// <summary>
        /// Baja o sube el objeto hasta que la parte baja de su geometría toca el suelo. Se usa
        /// la caja de los renderers porque el pivote del prefab puede estar descentrado.
        /// </summary>
        private void SnapToGround()
        {
            if (!TryGetWorldBounds(out Bounds bounds)) return;
            if (!TryGetGroundY(bounds, out float groundY)) return;

            float delta = groundY - 0.0015f - bounds.min.y;
            if (Mathf.Abs(delta) > 0.01f)
                transform.position += Vector3.up * delta;
        }

        private bool TryGetWorldBounds(out Bounds bounds)
        {
            bounds = default;
            bool found = false;

            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || !renderer.enabled) continue;

                if (!found)
                {
                    bounds = renderer.bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return found;
        }

        private bool TryGetGroundY(Bounds bounds, out float groundY)
        {
            groundY = 0f;
            Physics.SyncTransforms();

            Vector3 origin = new Vector3(bounds.center.x, bounds.max.y + 2f, bounds.center.z);
            float distance = bounds.size.y + 12f;
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, distance, ~0,
                QueryTriggerInteraction.Ignore);

            bool hasTerrain = false;
            float terrainY = float.NegativeInfinity;
            bool hasSurface = false;
            float surfaceY = float.NegativeInfinity;

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null) continue;
                if (hit.collider.transform.IsChildOf(transform)) continue;

                if (hit.collider is TerrainCollider)
                {
                    hasTerrain = true;
                    if (hit.point.y > terrainY) terrainY = hit.point.y;
                }

                if (hit.point.y > surfaceY) surfaceY = hit.point.y;
                hasSurface = true;
            }

            if (hasTerrain)
            {
                groundY = terrainY;
                return true;
            }

            if (hasSurface)
            {
                groundY = surfaceY;
                return true;
            }

            return false;
        }
    }
}
