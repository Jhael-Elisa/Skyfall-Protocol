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
    }
}
