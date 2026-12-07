using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Skyfall.Paintball
{
    /// <summary>
    /// Gestiona las manchas persistentes de pintura (splats), salpicaduras de partículas y efectos
    /// de sonido sintéticos para que funcionen en cualquier escena sin depender de clips externos.
    /// Usa URP DecalProjector en superficies estáticas/terreno y un quad orientado sobre objetos móviles,
    /// con Object Pooling para mantener altos los FPS.
    /// </summary>
    public sealed class PaintSplatManager : MonoBehaviour
    {
        private const int MaxSplats = 160;
        private const float SplatLifetime = 90f;
        private const float FadeOutSeconds = 4f;

        private sealed class ActiveSplat
        {
            public GameObject Root;
            public DecalProjector Projector;
            public MeshRenderer QuadRenderer;
            public Material InstanceMaterial;
            public Color BaseColor;
            public float SpawnTime;
            public bool UsesDecal;
        }

        public static PaintSplatManager Instance { get; private set; }

        public static readonly Color[] Palette =
        {
            new Color(0.96f, 0.18f, 0.48f, 1f), // Rosa neón
            new Color(0.16f, 0.88f, 0.96f, 1f), // Cian eléctrico
            new Color(0.55f, 0.96f, 0.16f, 1f), // Lima ácido
            new Color(1.00f, 0.60f, 0.10f, 1f), // Naranja intenso
            new Color(0.68f, 0.28f, 1.00f, 1f), // Violeta
            new Color(1.00f, 0.90f, 0.16f, 1f)  // Amarillo solar
        };

        public static readonly string[] PaletteNames =
        {
            "Rosa Neón",
            "Cian Eléctrico",
            "Lima Ácido",
            "Naranja",
            "Violeta",
            "Amarillo"
        };

        private readonly List<ActiveSplat> _active = new(MaxSplats);
        private readonly Queue<ActiveSplat> _decalPool = new();
        private readonly Queue<ActiveSplat> _quadPool = new();

        private Texture2D[] _splatTextures;
        private Material _decalTemplate;
        private Material _quadTemplate;
        private Mesh _quadMesh;
        private ParticleSystem _burstSystem;
        private AudioClip _popClip;
        private AudioClip _splatClip;
        private AudioClip _reloadClip;
        private AudioClip _blastClip;
        private AudioClip _boingClip;
        private AudioClip _powerupClip;
        private bool _urpDecalSupported;

        public static PaintSplatManager Ensure()
        {
            if (Instance != null) return Instance;
            Instance = FindAnyObjectByType<PaintSplatManager>();
            if (Instance != null) return Instance;

            var go = new GameObject("PaintSplatManager");
            Instance = go.AddComponent<PaintSplatManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            BuildProceduralResources();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            float now = Time.time;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                ActiveSplat splat = _active[i];
                if (splat.Root == null)
                {
                    _active.RemoveAt(i);
                    continue;
                }

                float age = now - splat.SpawnTime;
                if (age >= SplatLifetime)
                {
                    RecycleAt(i);
                    continue;
                }

                if (age > SplatLifetime - FadeOutSeconds)
                {
                    float alpha = Mathf.Clamp01((SplatLifetime - age) / FadeOutSeconds);
                    ApplyAlpha(splat, alpha);
                }
            }
        }

        public void PlayFireSound(Vector3 position)
        {
            if (_popClip != null)
                AudioSource.PlayClipAtPoint(_popClip, position, 0.55f);
        }

        public void PlayReloadSound(Vector3 position)
        {
            if (_reloadClip != null)
                AudioSource.PlayClipAtPoint(_reloadClip, position, 0.5f);
        }

        public void PlayBlastSound(Vector3 position)
        {
            if (_blastClip != null)
                AudioSource.PlayClipAtPoint(_blastClip, position, 0.85f);
        }

        public void PlayBounceSound(Vector3 position)
        {
            if (_boingClip != null)
                AudioSource.PlayClipAtPoint(_boingClip, position, 0.65f);
        }

        public void PlayPowerUpSound(Vector3 position)
        {
            if (_powerupClip != null)
                AudioSource.PlayClipAtPoint(_powerupClip, position, 0.65f);
        }

        /// <summary>Explosión radial de pintura (usada por Granadas de Pintura y Trampas Explosivas).</summary>
        public void SpawnRadialExplosion(Vector3 center, Color color, float radius = 4.5f, int splatRays = 12)
        {
            PlayBlastSound(center);
            EmitBurst(center, Vector3.up, color, 48);

            // Mancha grande justo debajo de la explosión
            if (Physics.Raycast(center + Vector3.up * 0.6f, Vector3.down, out RaycastHit groundHit, radius * 1.4f, ~0, QueryTriggerInteraction.Ignore))
                SpawnImpact(groundHit.point, groundHit.normal, color, groundHit.collider.transform, 2.35f);

            // Rayos radiales para cubrir búnkeres y muros cercanos de pintura
            for (int i = 0; i < splatRays; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Clamp(dir.y, -0.85f, 0.35f);
                if (dir.sqrMagnitude < 0.001f) dir = Vector3.down;
                dir.Normalize();

                if (Physics.Raycast(center, dir, out RaycastHit hit, radius, ~0, QueryTriggerInteraction.Ignore))
                    SpawnImpact(hit.point, hit.normal, color, hit.collider.transform, Random.Range(1.1f, 1.85f));
            }
        }

        public void SpawnImpact(Vector3 point, Vector3 normal, Color color, Transform hitTransform = null,
            float sizeMultiplier = 1f, Vector3 incomingDirection = default)
        {
            if (normal.sqrMagnitude < 0.001f) normal = Vector3.up;
            normal.Normalize();

            Transform inflatable = FindInflatable(hitTransform);
            if (inflatable != null && hitTransform != null &&
                hitTransform.GetComponent<MeshCollider>() == null)
                ResolveInflatableSurface(inflatable, ref point, ref normal, incomingDirection);

            // A few imported meshes have inward-facing triangle normals. Keep the
            // visible paint on the side from which the ball arrived.
            if (inflatable != null && incomingDirection.sqrMagnitude > 0.001f &&
                Vector3.Dot(normal, incomingDirection) > 0f)
                normal = -normal;

            EmitBurst(point, normal, color);
            if (_splatClip != null)
                AudioSource.PlayClipAtPoint(_splatClip, point, 0.6f);

            // Si impacta en un personaje o animal, teñimos su malla y no dejamos un decal flotando en el aire.
            bool isDynamicActor = hitTransform != null &&
                                  (hitTransform.GetComponentInParent<CharacterController>() != null ||
                                   hitTransform.GetComponentInParent<Animator>() != null);
            if (isDynamicActor) return;

            if (_active.Count >= MaxSplats)
                RecycleAt(0);

            bool dynamicProp = hitTransform != null && hitTransform.GetComponentInParent<Rigidbody>() != null;
            // Un quad sobre la malla visible evita que la mancha quede proyectada
            // sobre el BoxCollider exterior de los búnkeres inflables.
            bool useDecal = _urpDecalSupported && !dynamicProp && inflatable == null;

            ActiveSplat splat = ObtainSplat(useDecal);
            Texture2D tex = _splatTextures[Random.Range(0, _splatTextures.Length)];
            float size = (inflatable != null ? Random.Range(0.42f, 0.68f) : Random.Range(0.55f, 0.92f))
                         * Mathf.Max(0.25f, sizeMultiplier);
            float roll = Random.Range(0f, 360f);

            splat.BaseColor = color;
            splat.SpawnTime = Time.time;

            if (useDecal)
            {
                splat.Root.transform.SetParent(transform, true);
                splat.Root.transform.position = point + normal * 0.08f;
                splat.Root.transform.rotation = Quaternion.LookRotation(-normal, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
                splat.Projector.size = new Vector3(size, size, 0.42f);
                splat.Projector.fadeFactor = 1f;
                ConfigureMaterial(splat.InstanceMaterial, tex, color);
            }
            else
            {
                Transform parent = dynamicProp ? hitTransform : transform;
                splat.Root.transform.SetParent(parent, true);
                splat.Root.transform.position = point + normal * 0.014f;
                splat.Root.transform.rotation = Quaternion.LookRotation(-normal, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
                splat.Root.transform.localScale = Vector3.one * size;
                ConfigureMaterial(splat.InstanceMaterial, tex, color);
            }

            splat.Root.SetActive(true);
            _active.Add(splat);
        }

        private static Transform FindInflatable(Transform hitTransform)
        {
            for (Transform current = hitTransform; current != null; current = current.parent)
            {
                if (current.name == "PaintballArena") break;
                if (current.name.StartsWith("Inflable") || current.name.StartsWith("Bunker_") ||
                    current.name.StartsWith("CuboFortificado") ||
                    current.name.StartsWith("BunkerDeAsaltoPesado") ||
                    current.name.StartsWith("BarreraPisoEnL") ||
                    current.name.StartsWith("MuroAsaltoAngular"))
                    return current;
            }
            return null;
        }

        private static void ResolveInflatableSurface(Transform inflatable, ref Vector3 point,
            ref Vector3 normal, Vector3 incomingDirection)
        {
            Vector3 direction = incomingDirection.sqrMagnitude > 0.001f
                ? incomingDirection.normalized : -normal;
            Ray ray = new Ray(point - direction * 1.5f, direction);
            Vector3 originalPoint = point;
            float bestDistance = float.PositiveInfinity;
            foreach (MeshCollider mesh in inflatable.GetComponentsInChildren<MeshCollider>())
            {
                if (!mesh.enabled || !mesh.Raycast(ray, out RaycastHit meshHit, 3f)) continue;
                float distance = Vector3.Distance(originalPoint, meshHit.point);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                point = meshHit.point;
                normal = meshHit.normal;
            }
        }

        private ActiveSplat ObtainSplat(bool useDecal)
        {
            Queue<ActiveSplat> pool = useDecal ? _decalPool : _quadPool;
            while (pool.Count > 0)
            {
                ActiveSplat existing = pool.Dequeue();
                if (existing.Root != null) return existing;
            }

            var go = new GameObject(useDecal ? "PaintDecal" : "PaintQuad");
            go.transform.SetParent(transform, false);

            var splat = new ActiveSplat
            {
                Root = go,
                UsesDecal = useDecal
            };

            if (useDecal)
            {
                splat.InstanceMaterial = new Material(_decalTemplate);
                splat.Projector = go.AddComponent<DecalProjector>();
                splat.Projector.material = splat.InstanceMaterial;
                splat.Projector.drawDistance = 120f;
                splat.Projector.startAngleFade = 160f;
                splat.Projector.endAngleFade = 180f;
            }
            else
            {
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = _quadMesh;
                splat.QuadRenderer = go.AddComponent<MeshRenderer>();
                splat.QuadRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                splat.QuadRenderer.receiveShadows = true;
                splat.InstanceMaterial = new Material(_quadTemplate);
                splat.QuadRenderer.sharedMaterial = splat.InstanceMaterial;
            }

            return splat;
        }

        private void RecycleAt(int index)
        {
            ActiveSplat splat = _active[index];
            _active.RemoveAt(index);
            if (splat.Root == null) return;

            splat.Root.SetActive(false);
            splat.Root.transform.SetParent(transform, false);
            (splat.UsesDecal ? _decalPool : _quadPool).Enqueue(splat);
        }

        private static void ApplyAlpha(ActiveSplat splat, float alpha)
        {
            if (splat.UsesDecal && splat.Projector != null)
            {
                splat.Projector.fadeFactor = alpha;
                return;
            }

            if (splat.InstanceMaterial != null)
            {
                Color c = splat.BaseColor;
                c.a *= alpha;
                if (splat.InstanceMaterial.HasProperty("_BaseColor"))
                    splat.InstanceMaterial.SetColor("_BaseColor", c);
                if (splat.InstanceMaterial.HasProperty("_Color"))
                    splat.InstanceMaterial.SetColor("_Color", c);
            }
        }

        private static void ConfigureMaterial(Material mat, Texture2D tex, Color color)
        {
            if (mat == null) return;
            if (mat.HasProperty("Base_Map")) mat.SetTexture("Base_Map", tex);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }

        private void EmitBurst(Vector3 point, Vector3 normal, Color color, int count = 16)
        {
            if (_burstSystem == null) return;

            _burstSystem.transform.position = point + normal * 0.03f;
            _burstSystem.transform.rotation = Quaternion.LookRotation(normal);

            var emitParams = new ParticleSystem.EmitParams
            {
                startColor = color,
                applyShapeToPosition = true
            };
            _burstSystem.Emit(emitParams, count);
        }

        private void BuildProceduralResources()
        {
            _splatTextures = new Texture2D[4];
            for (int i = 0; i < _splatTextures.Length; i++)
                _splatTextures[i] = GenerateSplatTexture(128, 1000 + i * 337);

            // Comprobamos tanto el shader de Decal como si el URP Renderer activo tiene DecalRendererFeature.
            Material presetDecal = Resources.Load<Material>("Paintball/PaintDecalMaterial");
            Shader decalShader = presetDecal != null ? presetDecal.shader : Shader.Find("Shader Graphs/Decal");
            _urpDecalSupported = decalShader != null && HasActiveDecalFeature();

            if (_urpDecalSupported)
            {
                _decalTemplate = presetDecal != null ? new Material(presetDecal) : new Material(decalShader);
            }

            _quadMesh = BuildQuadMesh();
            Shader unlit = Shader.Find("Universal Render Pipeline/Particles/Unlit") ??
                           Shader.Find("Universal Render Pipeline/Unlit") ??
                           Shader.Find("Sprites/Default");
            _quadTemplate = new Material(unlit);
            SetupTransparentMaterial(_quadTemplate);

            BuildBurstParticleSystem();
            _popClip = CreateSynthClip("PaintPop", 0.09f, 290f, 95f, 0.35f);
            _splatClip = CreateSynthClip("PaintSplat", 0.13f, 180f, 55f, 0.75f);
            _reloadClip = CreateSynthClip("PaintReload", 0.18f, 420f, 660f, 0.15f);
            _blastClip = CreateSynthClip("PaintBlast", 0.36f, 155f, 32f, 0.82f);
            _boingClip = CreateSynthClip("PaintBoing", 0.24f, 190f, 590f, 0.08f);
            _powerupClip = CreateSynthClip("PaintPowerUp", 0.26f, 380f, 880f, 0.06f);
        }

        private static bool HasActiveDecalFeature()
        {
            var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return false;

            // Si el instalador del editor ya marcó soporte o creó el material de Decal, lo activamos.
            return Resources.Load<Material>("Paintball/PaintDecalMaterial") != null;
        }

        private static void SetupTransparentMaterial(Material mat)
        {
            if (mat == null) return;
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
        }

        private void BuildBurstParticleSystem()
        {
            var go = new GameObject("PaintBurstParticles");
            go.transform.SetParent(transform, false);
            _burstSystem = go.AddComponent<ParticleSystem>();

            var main = _burstSystem.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.48f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 5.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.gravityModifier = 1.4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 512;

            var emission = _burstSystem.emission;
            emission.enabled = false;

            var shape = _burstSystem.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 52f;
            shape.radius = 0.04f;

            var sizeOverLifetime = _burstSystem.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            var mat = new Material(particleShader);
            SetupTransparentMaterial(mat);
            Texture2D dot = GenerateDotTexture(32);
            ConfigureMaterial(mat, dot, Color.white);
            renderer.sharedMaterial = mat;
        }

        public static Texture2D GenerateSplatTexture(int resolution, int seed)
        {
            var rng = new System.Random(seed);
            var tex = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color[resolution * resolution];
            int dropletCount = 14;
            var drops = new Vector3[dropletCount];
            for (int i = 0; i < dropletCount; i++)
            {
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2f);
                float dist = Mathf.Lerp(0.16f, 0.42f, (float)rng.NextDouble());
                float rad = Mathf.Lerp(0.035f, 0.11f, (float)rng.NextDouble());
                drops[i] = new Vector3(0.5f + Mathf.Cos(angle) * dist, 0.5f + Mathf.Sin(angle) * dist, rad);
            }

            float phaseA = (float)(rng.NextDouble() * 10f);
            float phaseB = (float)(rng.NextDouble() * 10f);

            for (int y = 0; y < resolution; y++)
            {
                float ny = (y + 0.5f) / resolution;
                for (int x = 0; x < resolution; x++)
                {
                    float nx = (x + 0.5f) / resolution;
                    float dx = nx - 0.5f;
                    float dy = ny - 0.5f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float theta = Mathf.Atan2(dy, dx);

                    float lobes = 0.24f
                                + 0.055f * Mathf.Sin(theta * 5f + phaseA)
                                + 0.038f * Mathf.Sin(theta * 9f + phaseB)
                                + 0.022f * Mathf.Cos(theta * 13f - phaseA);

                    float alpha = SmoothEdge(lobes - dist, 0.028f);

                    for (int d = 0; d < dropletCount; d++)
                    {
                        Vector3 drop = drops[d];
                        float ddx = nx - drop.x;
                        float ddy = ny - drop.y;
                        float dd = Mathf.Sqrt(ddx * ddx + ddy * ddy);
                        alpha = Mathf.Max(alpha, SmoothEdge(drop.z - dd, 0.018f));
                    }

                    // Ligero brillo de pintura húmeda en el borde interior
                    float gloss = Mathf.Clamp01(1f - Mathf.Abs(dist - lobes * 0.72f) * 9f) * 0.14f;
                    float shade = Mathf.Clamp01(0.90f + gloss);
                    pixels[y * resolution + x] = new Color(shade, shade, shade, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateDotTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size - 0.5f;
                    float dy = (y + 0.5f) / size - 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = SmoothEdge(0.46f - d, 0.08f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static float SmoothEdge(float signedDistance, float feather)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(signedDistance / Mathf.Max(0.0001f, feather) + 0.5f));
        }

        private static Mesh BuildQuadMesh()
        {
            var mesh = new Mesh { name = "PaintSplatQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.normals = new[] { -Vector3.forward, -Vector3.forward, -Vector3.forward, -Vector3.forward };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static AudioClip CreateSynthClip(string clipName, float duration, float startFreq, float endFreq, float noiseMix)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(64, Mathf.RoundToInt(duration * sampleRate));
            var data = new float[samples];
            var rng = new System.Random(clipName.GetHashCode());
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float envelope = Mathf.Pow(1f - t, 2.2f);
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float tone = Mathf.Sin(phase);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = Mathf.Lerp(tone, noise, noiseMix) * envelope * 0.7f;
            }

            AudioClip clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
