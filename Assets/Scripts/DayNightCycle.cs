using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Skyfall.Environment
{
    /// <summary>
    /// Sistema de ciclo día/noche para Skyfall Protocol.
    /// Avanza un reloj interno, interpola Skybox Materials, rota y colorea el sol,
    /// y actualiza luz ambiental y niebla según la hora del día.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DayNightCycle : MonoBehaviour
    {
        #region Configuración del reloj
        [Header("Reloj del juego")]
        [Tooltip("Duración de un día completo en minutos reales. Default: 10 minutos.")]
        [SerializeField, Min(0.1f)] private float dayLengthMinutes = 10f;

        [Tooltip("Hora inicial del ciclo (0-24). Default: 8 (amanecer).")]
        [SerializeField, Range(0f, 24f)] private float startHour = 8f;

        /// <summary>Hora actual del ciclo (0-24).</summary>
        public float CurrentHour { get; private set; }

        /// <summary>Evento que se dispara cuando cambia la hora entera (para spawns, IA, etc.).</summary>
        public event Action<int> OnHourChanged;
        #endregion

        #region Referencias de escena
        [Header("Referencias")]
        [Tooltip("Luz direccional que actuará como sol. Se rotará y recoloreará automáticamente.")]
        [SerializeField] private Light sunLight;

        [Tooltip("Materials de skybox ordenados cronológicamente (amanecer -> día -> atardecer -> noche). Asigna al menos 4: Sunrise, Day, Sunset, Night.")]
        [SerializeField] private Material[] skyboxPhases = Array.Empty<Material>();
        #endregion

        #region Curvas y gradientes de iluminación
        [Header("Iluminación del sol")]
        [Tooltip("Intensidad del sol a lo largo del día (eje X = hora 0-24, eje Y = intensidad 0-2).")]
        [SerializeField] private AnimationCurve sunIntensity;

        [Tooltip("Color del sol a lo largo del día (eje X = hora 0-24).")]
        [SerializeField] private Gradient sunColor;

        [Tooltip("Intensidad de la luz ambiental (eje X = hora 0-24, eje Y = intensidad 0-2).")]
        [SerializeField] private AnimationCurve ambientIntensity;

        [Tooltip("Color de la niebla a lo largo del día (eje X = hora 0-24).")]
        [SerializeField] private Gradient fogColor;
        #endregion

        #region Estado interno
        private float _dayLengthSeconds;
        private float _timeOfDaySeconds;
        private int _lastHourInt = -1;
        private Material _blendMaterial;
        private bool _materialsValidated;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            InitializeGradients();
            ValidateMaterials();
            _dayLengthSeconds = dayLengthMinutes * 60f;
            _timeOfDaySeconds = startHour * 3600f;
            CurrentHour = startHour;

            _blendMaterial = new Material(Shader.Find("Skybox/Cubemap"))
            {
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        private void InitializeGradients()
        {
            // Sun Intensity: Noche 0.05 -> Amanecer 0.3 -> Día 1.3 -> Atardecer 0.3 -> Noche 0.05
            if (sunIntensity.length == 0)
            {
                sunIntensity = new AnimationCurve(
                    new Keyframe(0f, 0.05f),      // Medianoche
                    new Keyframe(5f, 0.1f),       // Pre-amanecer
                    new Keyframe(6f, 0.5f),       // Amanecer
                    new Keyframe(8f, 1.0f),       // Mañana
                    new Keyframe(12f, 1.3f),      // Mediodía (máximo)
                    new Keyframe(16f, 1.0f),      // Tarde
                    new Keyframe(18f, 0.5f),      // Atardecer
                    new Keyframe(20f, 0.1f),      // Post-atardecer
                    new Keyframe(24f, 0.05f)      // Medianoche
                );
            }

            // Sun Color: Azul noche -> Naranja amanecer -> Blanco cálido día -> Naranja atardecer -> Azul noche
            if (sunColor.colorKeys.Length == 0)
            {
                sunColor = new Gradient
                {
                    colorKeys = new[]
                    {
                        new GradientColorKey(new Color(0.15f, 0.15f, 0.35f), 0f),     // Medianoche azul oscuro
                        new GradientColorKey(new Color(0.2f, 0.15f, 0.3f), 5f/24f),   // Pre-amanecer
                        new GradientColorKey(new Color(1f, 0.5f, 0.2f), 6f/24f),      // Amanecer naranja
                        new GradientColorKey(new Color(1f, 0.9f, 0.7f), 8f/24f),      // Mañana blanco cálido
                        new GradientColorKey(new Color(1f, 1f, 0.95f), 12f/24f),      // Mediodía blanco brillante
                        new GradientColorKey(new Color(1f, 0.9f, 0.7f), 16f/24f),     // Tarde
                        new GradientColorKey(new Color(1f, 0.5f, 0.2f), 18f/24f),     // Atardecer naranja
                        new GradientColorKey(new Color(0.2f, 0.15f, 0.3f), 20f/24f),  // Post-atardecer
                        new GradientColorKey(new Color(0.15f, 0.15f, 0.35f), 1f)      // Medianoche
                    }
                };
            }

            // Ambient Intensity: Noche 0.2 -> Amanecer 0.6 -> Día 1.2 -> Atardecer 0.6 -> Noche 0.2
            if (ambientIntensity.length == 0)
            {
                ambientIntensity = new AnimationCurve(
                    new Keyframe(0f, 0.2f),       // Medianoche
                    new Keyframe(5f, 0.3f),       // Pre-amanecer
                    new Keyframe(6f, 0.6f),       // Amanecer
                    new Keyframe(8f, 0.9f),       // Mañana
                    new Keyframe(12f, 1.2f),      // Mediodía (máximo)
                    new Keyframe(16f, 0.9f),      // Tarde
                    new Keyframe(18f, 0.6f),      // Atardecer
                    new Keyframe(20f, 0.3f),      // Post-atardecer
                    new Keyframe(24f, 0.2f)       // Medianoche
                );
            }

            // Fog Color: Azul noche -> Naranja amanecer -> Gris azulado día -> Naranja atardecer -> Azul noche
            if (fogColor.colorKeys.Length == 0)
            {
                fogColor = new Gradient
                {
                    colorKeys = new[]
                    {
                        new GradientColorKey(new Color(0.05f, 0.05f, 0.15f), 0f),      // Medianoche azul muy oscuro
                        new GradientColorKey(new Color(0.15f, 0.1f, 0.25f), 5f/24f),   // Pre-amanecer
                        new GradientColorKey(new Color(0.6f, 0.4f, 0.3f), 6f/24f),     // Amanecer naranja suave
                        new GradientColorKey(new Color(0.7f, 0.8f, 0.9f), 8f/24f),     // Mañana gris azulado claro
                        new GradientColorKey(new Color(0.6f, 0.7f, 0.85f), 12f/24f),   // Mediodía gris azulado
                        new GradientColorKey(new Color(0.7f, 0.8f, 0.9f), 16f/24f),    // Tarde
                        new GradientColorKey(new Color(0.6f, 0.4f, 0.3f), 18f/24f),    // Atardecer naranja suave
                        new GradientColorKey(new Color(0.15f, 0.1f, 0.25f), 20f/24f),  // Post-atardecer
                        new GradientColorKey(new Color(0.05f, 0.05f, 0.15f), 1f)       // Medianoche
                    }
                };
            }
        }

        private void OnDestroy()
        {
            if (_blendMaterial != null) DestroyImmediate(_blendMaterial);
        }

        private void Update()
        {
            if (!_materialsValidated) return;

            float delta = Time.deltaTime * (86400f / _dayLengthSeconds);
            _timeOfDaySeconds = (_timeOfDaySeconds + delta) % 86400f;
            CurrentHour = _timeOfDaySeconds / 3600f;

            int hourInt = Mathf.FloorToInt(CurrentHour);
            if (hourInt != _lastHourInt)
            {
                _lastHourInt = hourInt;
                OnHourChanged?.Invoke(hourInt);
            }

            UpdateSun();
            UpdateSkybox();
            UpdateAmbientAndFog();
        }
        #endregion

        #region Validación de assets
        private void ValidateMaterials()
        {
            if (skyboxPhases == null || skyboxPhases.Length == 0)
            {
                Debug.LogWarning("[DayNightCycle] No hay Materials de skybox asignados. Asigna al menos 4 en el Inspector.");
                _materialsValidated = false;
                return;
            }

            int validCount = 0;
            for (int i = 0; i < skyboxPhases.Length; i++)
            {
                if (skyboxPhases[i] == null)
                {
                    Debug.LogWarning("[DayNightCycle] Elemento " + i + " del array skyboxPhases es null.");
                }
                else if (skyboxPhases[i].shader == null || !skyboxPhases[i].shader.name.Contains("Skybox"))
                {
                    Debug.LogWarning("[DayNightCycle] Material '" + skyboxPhases[i].name + "' no parece ser un Skybox (shader: " + skyboxPhases[i].shader?.name + ").");
                }
                else
                {
                    validCount++;
                }
            }

            if (validCount < 2)
            {
                Debug.LogWarning("[DayNightCycle] Se necesitan al menos 2 Materials de skybox válidos para interpolar.");
            }

            _materialsValidated = validCount > 0;

            if (sunLight == null)
            {
                Debug.LogWarning("[DayNightCycle] No hay Directional Light asignado (sunLight). Buscando en escena...");
                sunLight = FindAnyObjectByType<Light>(FindObjectsInactive.Include);
                if (sunLight != null && sunLight.type != LightType.Directional)
                {
                    Debug.LogWarning("[DayNightCycle] La luz encontrada no es Directional. Asigna una manualmente.");
                    sunLight = null;
                }
            }
        }
        #endregion

        #region Actualización del Sol
        private void UpdateSun()
        {
            if (sunLight == null) return;

            float sunRotationX = (CurrentHour / 24f) * 360f - 90f;
            sunLight.transform.rotation = Quaternion.Euler(sunRotationX, 170f, 0f);

            sunLight.color = sunColor.Evaluate(CurrentHour / 24f);
            sunLight.intensity = sunIntensity.Evaluate(CurrentHour);
        }
        #endregion

        #region Actualización del Skybox (Cross-fade)
        private void UpdateSkybox()
        {
            if (skyboxPhases.Length < 2) return;

            float phaseDuration = 24f / skyboxPhases.Length;
            float phaseFloat = CurrentHour / phaseDuration;
            int indexA = Mathf.FloorToInt(phaseFloat) % skyboxPhases.Length;
            int indexB = (indexA + 1) % skyboxPhases.Length;
            float t = phaseFloat - Mathf.Floor(phaseFloat);

            Material matA = skyboxPhases[indexA];
            Material matB = skyboxPhases[indexB];

            if (matA == null || matB == null) return;

            if (_blendMaterial.shader.name.Contains("Skybox"))
            {
                _blendMaterial.CopyPropertiesFromMaterial(matA);

                if (_blendMaterial.HasProperty("_Blend"))
                {
                    _blendMaterial.SetFloat("_Blend", t);
                    if (matB.HasProperty("_Tex")) _blendMaterial.SetTexture("_Tex", matB.GetTexture("_Tex"));
                    RenderSettings.skybox = _blendMaterial;
                }
                else
                {
                    RenderSettings.skybox = (t < 0.5f) ? matA : matB;
                }
            }
            else
            {
                RenderSettings.skybox = (t < 0.5f) ? matA : matB;
            }
        }
        #endregion

        #region Luz ambiental y niebla
        private void UpdateAmbientAndFog()
        {
            float ambientInt = ambientIntensity.Evaluate(CurrentHour);
            Color ambientCol = sunColor.Evaluate(CurrentHour / 24f) * ambientInt;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambientCol;

            RenderSettings.fogColor = fogColor.Evaluate(CurrentHour / 24f);
        }
        #endregion

        #region API Pública
        public void SetHour(float hour)
        {
            hour = Mathf.Clamp(hour, 0f, 24f);
            _timeOfDaySeconds = hour * 3600f;
            CurrentHour = hour;
            _lastHourInt = Mathf.FloorToInt(hour);
        }

        public void SetTimeScale(float scale)
        {
            _dayLengthSeconds = dayLengthMinutes * 60f / Mathf.Max(0.01f, scale);
        }

        public string GetCurrentPhaseName()
        {
            if (skyboxPhases.Length == 0) return "Desconocida";
            float phaseDuration = 24f / skyboxPhases.Length;
            int index = Mathf.FloorToInt(CurrentHour / phaseDuration) % skyboxPhases.Length;
            return skyboxPhases[index]?.name ?? "Null";
        }
        #endregion

        #region Gizmos / Debug
        private void OnValidate()
        {
            if (sunIntensity.length == 0)
                InitializeGradients();
            if (ambientIntensity.length == 0)
                InitializeGradients();
        }
        #endregion
    }
}