using System;
using Skyfall.Animals;
using Skyfall.Core;
using Skyfall.Survival;
using UnityEngine;

namespace Skyfall.Paintball
{
    /// <summary>Tipo de objetivo alcanzado por un disparo directo del tirador local.</summary>
    public enum PaintballHitKind
    {
        None,
        Target,
        Player,
        Animal
    }

    /// <summary>
    /// Proyectil físico de Paintball: vuela con caída parabólica real, estela del color elegido,
    /// detección continua de colisiones mediante barrido (SphereCast) por frame para no atravesar
    /// muros a alta velocidad, e impacto con mancha de pintura y daño.
    /// </summary>
    public sealed class PaintballProjectile : MonoBehaviour
    {
        private const float MaxLifetime = 5.5f;
        private const float BallRadius = 0.055f;
        private const float GravityScale = 1.15f;

        public static event Action<bool> LocalShotLanded;

        public static void NotifyExternalHit() => LocalShotLanded?.Invoke(true);

        /// <summary>
        /// Impacto de un disparo directo del tirador local (excluye la metralla de granadas), con el tipo de
        /// objetivo alcanzado. Sirve para confirmar impactos y calcular la precisión sin inflarla.
        /// </summary>
        public static event Action<PaintballHitKind> LocalDirectHit;

        private Vector3 _velocity;
        private Color _color;
        private float _damage;
        private GameObject _shooterRoot;
        private ulong _shooterClientId;
        private bool _isAuthoritative;
        private bool _isLocalShooter;
        private bool _fromGrenade;
        private float _age;
        private bool _impacted;

        private MeshRenderer _renderer;
        private TrailRenderer _trail;
        private readonly RaycastHit[] _hits = new RaycastHit[8];

        private static Mesh _sphereMesh;
        private static Material _ballBaseMaterial;
        private static Material _trailBaseMaterial;

        public static PaintballProjectile Spawn(
            Vector3 origin,
            Vector3 initialVelocity,
            Color paintColor,
            float damage,
            GameObject shooterRoot,
            ulong shooterClientId,
            bool isAuthoritative,
            bool isLocalShooter,
            bool fromGrenade = false)
        {
            EnsureSharedVisuals();

            var go = new GameObject("PaintballProjectile");
            go.transform.position = origin;
            go.transform.localScale = Vector3.one * (BallRadius * 2f);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _sphereMesh;

            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sharedMaterial = _ballBaseMaterial;

            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", paintColor);
            block.SetColor("_Color", paintColor);
            block.SetColor("_EmissionColor", paintColor * 0.55f);
            mr.SetPropertyBlock(block);

            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.14f;
            trail.minVertexDistance = 0.08f;
            trail.startWidth = BallRadius * 1.55f;
            trail.endWidth = 0.0f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.sharedMaterial = _trailBaseMaterial;
            Color startCol = paintColor;
            startCol.a = 0.85f;
            Color endCol = paintColor;
            endCol.a = 0f;
            trail.startColor = startCol;
            trail.endColor = endCol;

            var projectile = go.AddComponent<PaintballProjectile>();
            projectile._renderer = mr;
            projectile._trail = trail;
            projectile._velocity = initialVelocity;
            projectile._color = paintColor;
            projectile._damage = damage;
            projectile._shooterRoot = shooterRoot;
            projectile._shooterClientId = shooterClientId;
            projectile._isAuthoritative = isAuthoritative;
            projectile._isLocalShooter = isLocalShooter;
            projectile._fromGrenade = fromGrenade;
            return projectile;
        }

        private static void EnsureSharedVisuals()
        {
            if (_sphereMesh == null)
            {
                GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _sphereMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(temp);
            }

            if (_ballBaseMaterial == null)
            {
                Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _ballBaseMaterial = new Material(lit) { enableInstancing = true };
                if (_ballBaseMaterial.HasProperty("_Smoothness")) _ballBaseMaterial.SetFloat("_Smoothness", 0.85f);
                _ballBaseMaterial.EnableKeyword("_EMISSION");
            }

            if (_trailBaseMaterial == null)
            {
                Shader unlit = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
                _trailBaseMaterial = new Material(unlit);
                if (_trailBaseMaterial.HasProperty("_Surface")) _trailBaseMaterial.SetFloat("_Surface", 1f);
                _trailBaseMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _trailBaseMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _trailBaseMaterial.renderQueue = 3000;
            }
        }

        private void Update()
        {
            if (_impacted) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _age += dt;
            if (_age >= MaxLifetime)
            {
                Destroy(gameObject);
                return;
            }

            _velocity += Physics.gravity * (GravityScale * dt);
            Vector3 step = _velocity * dt;
            float distance = step.magnitude;

            if (distance > 0.0001f)
            {
                Vector3 dir = step / distance;
                int count = Physics.SphereCastNonAlloc(transform.position, BallRadius, dir, _hits,
                    distance, ~0, QueryTriggerInteraction.Ignore);

                if (TryPickClosestValidHit(count, out RaycastHit bestHit))
                {
                    HandleImpact(bestHit);
                    return;
                }
            }

            transform.position += step;
        }

        private bool TryPickClosestValidHit(int count, out RaycastHit best)
        {
            best = default;
            float minDistance = float.MaxValue;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = _hits[i];
                if (candidate.collider == null) continue;
                if (IsShooterTransform(candidate.collider.transform)) continue;

                if (candidate.distance < minDistance)
                {
                    minDistance = candidate.distance;
                    best = candidate;
                    found = true;
                }
            }

            return found;
        }

        private bool IsShooterTransform(Transform candidate)
        {
            if (_shooterRoot == null || candidate == null) return false;
            return candidate == _shooterRoot.transform || candidate.IsChildOf(_shooterRoot.transform);
        }

        private void HandleImpact(RaycastHit hit)
        {
            _impacted = true;
            Vector3 point = hit.point.sqrMagnitude > 0.0001f ? hit.point : transform.position;
            Vector3 normal = hit.normal.sqrMagnitude > 0.0001f ? hit.normal : -_velocity.normalized;

            Transform hitTransform = hit.collider.transform;
            PaintSplatManager.Ensure().SpawnImpact(point, normal, _color, hitTransform, 1f, _velocity.normalized);

            bool scoredTargetHit = ProcessHitTarget(hitTransform, point, normal, out PaintballHitKind hitKind);

            if (_isLocalShooter && scoredTargetHit)
            {
                LocalShotLanded?.Invoke(true);
                if (!_fromGrenade) LocalDirectHit?.Invoke(hitKind);
            }

            if (_renderer != null) _renderer.enabled = false;
            if (_trail != null) _trail.emitting = false;
            Destroy(gameObject, 0.16f);
        }

        private bool ProcessHitTarget(Transform hitTransform, Vector3 point, Vector3 normal, out PaintballHitKind kind)
        {
            kind = PaintballHitKind.None;
            var info = new PaintballHitInfo
            {
                Point = point,
                Normal = normal,
                Velocity = _velocity,
                PaintColor = _color,
                Damage = _damage,
                ShooterRoot = _shooterRoot,
                ShooterClientId = _shooterClientId,
                HasNetworkAuthority = _isAuthoritative
            };

            // 1. Dianas u objetos con IPaintballHittable explícito
            var hittable = hitTransform.GetComponentInParent<IPaintballHittable>();
            if (hittable != null)
            {
                hittable.OnPaintballHit(info);
                kind = PaintballHitKind.Target;
                return true;
            }

            // 2. Jugador remoto en modo Online (proxy OnlinePlayer)
            var onlineTarget = hitTransform.GetComponentInParent<OnlinePlayer>();
            if (onlineTarget != null)
            {
                PaintCoatReceiver.ApplyCoat(onlineTarget.gameObject, _color, 0.8f);
                if (_isAuthoritative && OnlineRoom.Active)
                    onlineTarget.ApplyServerPaintballHit(_damage, _shooterClientId, _color);
                kind = PaintballHitKind.Player;
                return true;
            }

            // 3. Jugador local o personaje con SurvivalStats
            var stats = hitTransform.GetComponentInParent<SurvivalStats>();
            if (stats != null && (_shooterRoot == null || stats.gameObject != _shooterRoot))
            {
                PaintCoatReceiver.ApplyCoat(stats.gameObject, _color, 0.8f);
                if (_isAuthoritative && !OnlineRoom.Active)
                    stats.Damage(_damage);
                kind = PaintballHitKind.Player;
                return true;
            }

            // 4. Fauna del mapa (lobos, jabalíes, ciervos, conejos, etc.)
            var wolf = hitTransform.GetComponentInParent<WolfWander>();
            if (wolf != null)
            {
                PaintCoatReceiver.ApplyCoat(wolf.gameObject, _color, 0.82f);
                if (_isAuthoritative) ApplyFaunaTag(wolf.gameObject, _damage, wolf.Die);
                kind = PaintballHitKind.Animal;
                return true;
            }

            var boar = hitTransform.GetComponentInParent<BoarWander>();
            if (boar != null)
            {
                PaintCoatReceiver.ApplyCoat(boar.gameObject, _color, 0.82f);
                if (_isAuthoritative) ApplyFaunaTag(boar.gameObject, _damage, boar.Die);
                kind = PaintballHitKind.Animal;
                return true;
            }

            var creature = hitTransform.GetComponentInParent<CreatureWander>();
            if (creature != null)
            {
                PaintCoatReceiver.ApplyCoat(creature.gameObject, _color, 0.82f);
                kind = PaintballHitKind.Animal;
                return true;
            }

            return false;
        }

        private static void ApplyFaunaTag(GameObject animal, float damage, Action onDefeat)
        {
            var tracker = animal.GetComponent<PaintballFaunaHealth>();
            if (tracker == null) tracker = animal.AddComponent<PaintballFaunaHealth>();
            tracker.ApplyHit(damage, onDefeat);
        }
    }

    /// <summary>Contador ligero de impactos de pintura para fauna con animación de caída.</summary>
    public sealed class PaintballFaunaHealth : MonoBehaviour
    {
        private float _hp = 60f;
        private bool _down;

        public void ApplyHit(float damage, Action onDefeat)
        {
            if (_down) return;
            _hp -= Mathf.Max(1f, damage);
            if (_hp > 0f) return;
            _down = true;
            onDefeat?.Invoke();
        }
    }
}
