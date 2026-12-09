using Skyfall.Animals;
using Skyfall.Core;
using Skyfall.Player.Movement;
using Skyfall.Survival;
using UnityEngine;

namespace Skyfall.Paintball
{
    /// <summary>
    /// Granada de Pintura (inspirada en Paintball Royale):
    /// Se lanza con parábola y rebote elástico, parpadea antes de detonar y explota cubriendo
    /// de pintura todo alrededor, lanzando metralla de bolas y aplicando daño en área + empuje.
    /// </summary>
    public sealed class PaintGrenade : MonoBehaviour
    {
        private const float FuseDuration = 1.45f;
        private const float BlastRadius = 5.2f;
        private const float MaxBlastDamage = 55f;
        private const float GrenadeRadius = 0.095f;

        private Vector3 _velocity;
        private Color _color;
        private GameObject _throwerRoot;
        private ulong _throwerClientId;
        private bool _isAuthoritative;
        private bool _isLocalThrower;
        private float _fuseTimer;
        private bool _exploded;

        private Renderer _bodyRenderer;
        private MaterialPropertyBlock _block;

        private static Mesh _capsuleMesh;
        private static Material _grenadeMat;

        public static PaintGrenade Spawn(
            Vector3 origin,
            Vector3 initialVelocity,
            Color paintColor,
            GameObject throwerRoot,
            ulong throwerClientId,
            bool isAuthoritative,
            bool isLocalThrower)
        {
            EnsureSharedAssets();

            var go = new GameObject("PaintGrenade");
            go.transform.position = origin;
            go.transform.localScale = new Vector3(0.14f, 0.11f, 0.14f);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _capsuleMesh;

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _grenadeMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.25f;
            trail.startWidth = 0.09f;
            trail.endWidth = 0f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Shader unlit = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            var trailMat = new Material(unlit);
            if (trailMat.HasProperty("_Surface")) trailMat.SetFloat("_Surface", 1f);
            trail.sharedMaterial = trailMat;
            trail.startColor = paintColor;
            trail.endColor = new Color(paintColor.r, paintColor.g, paintColor.b, 0f);

            var grenade = go.AddComponent<PaintGrenade>();
            grenade._bodyRenderer = mr;
            grenade._block = new MaterialPropertyBlock();
            grenade._velocity = initialVelocity;
            grenade._color = paintColor;
            grenade._throwerRoot = throwerRoot;
            grenade._throwerClientId = throwerClientId;
            grenade._isAuthoritative = isAuthoritative;
            grenade._isLocalThrower = isLocalThrower;
            grenade._fuseTimer = FuseDuration;
            grenade.UpdateVisualPulse(0f);

            return grenade;
        }

        private static void EnsureSharedAssets()
        {
            if (_capsuleMesh == null)
            {
                GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                _capsuleMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(temp);
            }

            if (_grenadeMat == null)
            {
                Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _grenadeMat = new Material(lit) { name = "PaintGrenadeMat", enableInstancing = true };
                if (_grenadeMat.HasProperty("_Smoothness")) _grenadeMat.SetFloat("_Smoothness", 0.72f);
                _grenadeMat.EnableKeyword("_EMISSION");
            }
        }

        private void Update()
        {
            if (_exploded) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _fuseTimer -= dt;
            float progress = 1f - Mathf.Clamp01(_fuseTimer / FuseDuration);
            UpdateVisualPulse(progress);

            if (_fuseTimer <= 0f)
            {
                Detonate();
                return;
            }

            _velocity += Physics.gravity * (1.25f * dt);
            Vector3 step = _velocity * dt;
            float dist = step.magnitude;

            if (dist > 0.0001f)
            {
                Vector3 dir = step / dist;
                if (Physics.SphereCast(transform.position, GrenadeRadius, dir, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (_throwerRoot == null || (!hit.collider.transform.IsChildOf(_throwerRoot.transform) && hit.collider.gameObject != _throwerRoot))
                    {
                        transform.position = hit.point + hit.normal * GrenadeRadius;
                        _velocity = Vector3.Reflect(_velocity, hit.normal) * 0.48f;
                        if (_velocity.magnitude < 1.2f) _velocity = Vector3.zero;
                    }
                    else
                    {
                        transform.position += step;
                    }
                }
                else
                {
                    transform.position += step;
                }
            }

            transform.Rotate(320f * dt, 210f * dt, 140f * dt, Space.Self);
        }

        private void UpdateVisualPulse(float progress)
        {
            if (_bodyRenderer == null) return;
            float blink = 0.5f + 0.5f * Mathf.Sin(progress * progress * 38f);
            Color emission = Color.Lerp(_color * 0.35f, Color.white * 2.2f, blink * progress);

            _bodyRenderer.GetPropertyBlock(_block);
            _block.SetColor("_BaseColor", _color);
            _block.SetColor("_Color", _color);
            _block.SetColor("_EmissionColor", emission);
            _bodyRenderer.SetPropertyBlock(_block);
        }

        private void Detonate()
        {
            if (_exploded) return;
            _exploded = true;

            Vector3 center = transform.position;
            PaintSplatManager.Ensure().SpawnRadialExplosion(center, _color, BlastRadius, 14);

            // Metralla visual de bolas de pintura saliendo disparadas
            for (int i = 0; i < 8; i++)
            {
                float angle = i * (360f / 8f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(angle), Random.Range(0.22f, 0.58f), Mathf.Sin(angle)).normalized;
                PaintballProjectile.Spawn(
                    center + Vector3.up * 0.15f,
                    dir * Random.Range(11f, 17f),
                    _color,
                    12f,
                    _throwerRoot,
                    _throwerClientId,
                    isAuthoritative: _isAuthoritative,
                    isLocalShooter: _isLocalThrower,
                    fromGrenade: true);
            }

            ApplyAreaDamageAndKnockback(center, _color, BlastRadius, MaxBlastDamage, _throwerRoot, _throwerClientId, _isAuthoritative, _isLocalThrower);
            Destroy(gameObject);
        }

        public static void ApplyAreaDamageAndKnockback(
            Vector3 center,
            Color paintColor,
            float radius,
            float maxDamage,
            GameObject attackerRoot,
            ulong attackerClientId,
            bool isAuthoritative,
            bool notifyLocalHitmarker)
        {
            Collider[] cols = Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore);
            var processedRoots = new System.Collections.Generic.HashSet<GameObject>();
            bool hitAny = false;

            for (int i = 0; i < cols.Length; i++)
            {
                Collider col = cols[i];
                if (col == null) continue;

                Transform t = col.transform;
                float dist = Vector3.Distance(center, col.ClosestPoint(center));
                float falloff = Mathf.Clamp01(1f - dist / Mathf.Max(0.1f, radius));
                float damage = Mathf.Lerp(maxDamage * 0.25f, maxDamage, falloff);

                // Dianas u objetos IPaintballHittable (evitando disparar en cadena instantánea la misma trampa)
                var hittable = t.GetComponentInParent<IPaintballHittable>();
                if (hittable != null && (hittable as MonoBehaviour) != null)
                {
                    GameObject rootObj = ((MonoBehaviour)hittable).gameObject;
                    if (processedRoots.Add(rootObj) && rootObj != attackerRoot)
                    {
                        hittable.OnPaintballHit(new PaintballHitInfo
                        {
                            Point = col.ClosestPoint(center),
                            Normal = (rootObj.transform.position - center).normalized,
                            PaintColor = paintColor,
                            Damage = damage,
                            ShooterRoot = attackerRoot,
                            ShooterClientId = attackerClientId,
                            HasNetworkAuthority = isAuthoritative
                        });
                        hitAny = true;
                    }
                    continue;
                }

                // Jugador remoto Online
                var onlineTarget = t.GetComponentInParent<OnlinePlayer>();
                if (onlineTarget != null && processedRoots.Add(onlineTarget.gameObject))
                {
                    PaintCoatReceiver.ApplyCoat(onlineTarget.gameObject, paintColor, 0.9f);
                    if (isAuthoritative && OnlineRoom.Active)
                        onlineTarget.ApplyServerPaintballHit(damage, attackerClientId, paintColor);
                    hitAny = true;
                    continue;
                }

                // Jugador local / personaje con SurvivalStats
                var stats = t.GetComponentInParent<SurvivalStats>();
                if (stats != null && processedRoots.Add(stats.gameObject))
                {
                    PaintCoatReceiver.ApplyCoat(stats.gameObject, paintColor, 0.88f);
                    var motor = stats.GetComponent<PlayerMotor>();
                    if (motor != null)
                    {
                        Vector3 push = stats.transform.position - center;
                        push.y = 0f;
                        if (push.sqrMagnitude > 0.001f) push.Normalize();
                        motor.Launch(4.5f * falloff, push * (5.5f * falloff));
                    }

                    // El propio lanzador recibe menos daño por su granada que los rivales
                    float selfScale = attackerRoot != null && stats.gameObject == attackerRoot ? 0.35f : 1f;
                    if (isAuthoritative && !OnlineRoom.Active)
                        stats.Damage(damage * selfScale);

                    if (attackerRoot == null || stats.gameObject != attackerRoot)
                        hitAny = true;
                    continue;
                }

                // Fauna
                var wolf = t.GetComponentInParent<WolfWander>();
                if (wolf != null && processedRoots.Add(wolf.gameObject))
                {
                    PaintCoatReceiver.ApplyCoat(wolf.gameObject, paintColor, 0.9f);
                    if (isAuthoritative && damage >= 30f) wolf.Die();
                    hitAny = true;
                    continue;
                }

                var boar = t.GetComponentInParent<BoarWander>();
                if (boar != null && processedRoots.Add(boar.gameObject))
                {
                    PaintCoatReceiver.ApplyCoat(boar.gameObject, paintColor, 0.9f);
                    if (isAuthoritative && damage >= 30f) boar.Die();
                    hitAny = true;
                }
            }

            if (notifyLocalHitmarker && hitAny)
                PaintballProjectile.NotifyExternalHit();
        }
    }
}
