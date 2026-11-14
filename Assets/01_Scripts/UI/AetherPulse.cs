using UnityEngine;

namespace Skyfall.UI
{
    /// <summary>Pulso de luz y emisión para los núcleos de Aether del menú.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class AetherPulse : MonoBehaviour
    {
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Renderer emissiveRenderer;
        [SerializeField] private float minIntensity = 1.2f;
        [SerializeField] private float maxIntensity = 2.8f;
        [SerializeField] private float speed = 0.7f;
        [SerializeField] private float phase;

        private Light glow;
        private Material instance;
        private Color baseEmission;

        /// <summary>Asigna el renderer emisivo y el desfase del pulso desde el builder de escena.</summary>
        public void Configure(Renderer renderer, float phaseOffset)
        {
            emissiveRenderer = renderer;
            phase = phaseOffset;
        }

        private void Awake()
        {
            glow = GetComponent<Light>();

            if (emissiveRenderer == null)
                return;

            instance = emissiveRenderer.material;
            if (instance.HasProperty(EmissionColor))
                baseEmission = instance.GetColor(EmissionColor);
        }

        private void Update()
        {
            float wave = (Mathf.Sin(Time.time * speed + phase) + 1f) * 0.5f;

            if (glow != null)
                glow.intensity = Mathf.Lerp(minIntensity, maxIntensity, wave);

            if (instance != null && instance.HasProperty(EmissionColor))
                instance.SetColor(EmissionColor, baseEmission * Mathf.Lerp(0.7f, 1.8f, wave));
        }

        private void OnDestroy()
        {
            if (instance != null)
                Destroy(instance);
        }
    }
}
