using UnityEngine;

namespace Skyfall.Paintball
{
    /// <summary>
    /// Contrato común para cualquier entidad que reaccione al impacto de una bola de pintura
    /// (jugadores, fauna, dianas de entrenamiento u objetos interactivos).
    /// </summary>
    public interface IPaintballHittable
    {
        void OnPaintballHit(PaintballHitInfo hit);
    }

    public struct PaintballHitInfo
    {
        public Vector3 Point;
        public Vector3 Normal;
        public Vector3 Velocity;
        public Color PaintColor;
        public float Damage;
        public GameObject ShooterRoot;
        public ulong ShooterClientId;
        public bool HasNetworkAuthority;
    }

    /// <summary>
    /// Tiñe temporalmente los materiales de un personaje, animal u objeto alcanzado por pintura,
    /// devolviéndolo gradualmente a su color original.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintCoatReceiver : MonoBehaviour
    {
        private const float CoatHoldSeconds = 4.5f;
        private const float CoatFadeSeconds = 3.5f;

        private Renderer[] _renderers;
        private MaterialPropertyBlock _block;
        private Color _coatColor;
        private float _strength;
        private float _holdTimer;

        public static void ApplyCoat(GameObject targetRoot, Color color, float intensity = 0.72f)
        {
            if (targetRoot == null) return;
            var receiver = targetRoot.GetComponent<PaintCoatReceiver>();
            if (receiver == null) receiver = targetRoot.AddComponent<PaintCoatReceiver>();
            receiver.Splash(color, intensity);
        }

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            RefreshRenderers();
        }

        public void RefreshRenderers()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
        }

        public void Splash(Color color, float intensity)
        {
            if (_renderers == null || _renderers.Length == 0) RefreshRenderers();
            _coatColor = color;
            _strength = Mathf.Clamp01(Mathf.Max(_strength * 0.65f, intensity));
            _holdTimer = CoatHoldSeconds;
            PushProperties();
        }

        private void Update()
        {
            if (_strength <= 0.001f) return;

            if (_holdTimer > 0f)
            {
                _holdTimer -= Time.deltaTime;
                return;
            }

            _strength = Mathf.MoveTowards(_strength, 0f, Time.deltaTime / CoatFadeSeconds);
            PushProperties();
        }

        private void PushProperties()
        {
            if (_renderers == null) return;
            Color tinted = Color.Lerp(Color.white, _coatColor, _strength);

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null || r is ParticleSystemRenderer || r is TrailRenderer) continue;
                if (r.gameObject.name.StartsWith("PaintballMarker")) continue;

                r.GetPropertyBlock(_block);
                _block.SetColor("_BaseColor", tinted);
                _block.SetColor("_Color", tinted);
                r.SetPropertyBlock(_block);
            }
        }
    }
}
