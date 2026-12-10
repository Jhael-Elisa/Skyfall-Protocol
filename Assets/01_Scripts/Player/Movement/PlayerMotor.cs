using Skyfall.Player.Input;
using UnityEngine;

namespace Skyfall.Player.Movement
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private PlayerMovementProfile profile;
        [SerializeField] private Transform cameraReference;
        [SerializeField] private MonoBehaviour inputSourceComponent;

        [Header("Detección de suelo")]
        [Tooltip("Capas que cuentan como suelo. La capa del propio jugador se excluye automáticamente.")]
        [SerializeField] private LayerMask groundMask = ~0;
        [Tooltip("Distancia máxima por debajo de los pies para considerar que está apoyado.")]
        [SerializeField] private float groundProbeDistance = 0.18f;
        [Tooltip("Distancia máxima para pegarse al suelo al bajar cuestas o escalones.")]
        [SerializeField] private float groundSnapDistance = 0.48f;
        [Tooltip("Pendiente máxima (grados) que se considera suelo transitable.")]
        [SerializeField] private float maxGroundSlope = 55f;
        [Tooltip("Tiempo máximo (s) sin tocar suelo en el que se permite el ajuste de pegado y el Coyote Time.")]
        [SerializeField, Min(0f)] private float groundSnapGraceTime = 0.13f;
        [Tooltip("Margen (s) para saltar justo después de dejar un borde (Coyote Time).")]
        [SerializeField, Min(0f)] private float coyoteTime = 0.14f;
        [Tooltip("Margen (s) para registrar el salto justo antes de tocar el suelo (Jump Buffer).")]
        [SerializeField, Min(0f)] private float jumpBufferTime = 0.15f;
        [Tooltip("Velocidad de caída (m/s) a partir de la cual se aterriza por colisión de la cápsula y no por sondeo.")]
        [SerializeField, Min(0f)] private float fastFallSpeed = 5f;
        [Tooltip("Fricción lateral al resbalar por pendientes demasiado inclinadas.")]
        [SerializeField, Min(1f)] private float steepSlopeSlideAcceleration = 14f;

        [Header("Deslizamiento (F)")]
        [SerializeField, Min(0.1f)] private float slideDuration = 0.9f;
        [SerializeField, Min(0.1f)] private float diveDuration = 0.6f;
        [SerializeField, Min(0f)] private float slideStartBoost = 1.5f;
        [SerializeField, Min(0.1f)] private float slideMinSpeed = 3.2f;
        [SerializeField, Min(0.1f)] private float slideMaxSpeed = 8f;
        [SerializeField, Min(0f)] private float slideFriction = 4f;
        [SerializeField, Range(0f, 1f)] private float slideSteering = 0.28f;

        private CharacterController _controller;
        private IPlayerInputSource _input;
        private float _verticalSpeed;
        private Vector3 _planarVelocity;
        private int _groundLayers;
        private float _probeRadius;
        private float _airTime;
        private float _jumpBufferTimer;
        private bool _grounded;
        private bool _onSteepSlope;
        private Vector3 _groundNormal = Vector3.up;
        private Vector3 _steepNormal = Vector3.up;
        private float _slideTimeRemaining;
        private float _diveTimeRemaining;
        private Vector3 _slideDirection;
        private float _externalVerticalLaunch;
        private Vector3 _externalPlanarImpulse;
        private float _launchAirMomentumTimer;
        private float _standingHeight = 2f;
        private Vector3 _standingCenter = new Vector3(0f, 1f, 0f);
        private readonly RaycastHit[] _groundHits = new RaycastHit[8];

        private static readonly Vector2[] LedgeOffsets =
        {
            new Vector2(1f, 0f),
            new Vector2(-1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(0f, -1f)
        };

        public float NormalizedMoveSpeed { get; private set; }
        public float PlanarSpeed => _planarVelocity.magnitude;
        public float WalkSpeed => profile != null ? profile.walkSpeed : 2f;
        public float RunSpeed => profile != null ? profile.runSpeed : 6f;
        public Vector3 PlanarVelocity => _planarVelocity;
        public float VerticalSpeed => _verticalSpeed;
        public Vector3 LocalMoveVelocity { get; private set; }
        public Vector3 GroundNormal => _groundNormal;
        public bool IsGrounded => _grounded;
        public bool IsOnSteepSlope => _onSteepSlope;
        public bool IsSprinting => _input != null && _input.SprintHeld && !IsSliding;
        public bool JumpTriggered { get; private set; }
        public bool LandTriggered { get; private set; }
        public bool DiveTriggered { get; private set; }
        public bool IsSliding => _slideTimeRemaining > 0f;
        public bool IsDiving => _diveTimeRemaining > 0f;
        public Vector3 SlideDirection => _slideDirection;
        public float SlideDuration => slideDuration;
        public bool FaceViewDirection { get; set; }
        public bool ForceFaceViewDirection { get; set; }
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>Impulso elástico (trampolines de Paintball Royale o ondas expansivas).</summary>
        public void Launch(float upwardVelocity, Vector3 planarBoost = default)
        {
            _externalVerticalLaunch = Mathf.Max(_externalVerticalLaunch, upwardVelocity);
            _externalPlanarImpulse += planarBoost;
            _launchAirMomentumTimer = 0.75f;
            _slideTimeRemaining = 0f;
            _diveTimeRemaining = 0f;
            _jumpBufferTimer = 0f;
        }

        public void ApplyCharacterSpeed(float speed)
        {
            if (profile == null) return;
            profile = Instantiate(profile);
            float ratio = profile.walkSpeed / Mathf.Max(0.1f, profile.runSpeed);
            profile.runSpeed = speed;
            profile.walkSpeed = speed * ratio;
        }

        /// <summary>Coloca al jugador limpiamente sobre el terreno o malla inferior y reinicia el estado aéreo.</summary>
        public void SnapToGround()
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            RefreshLayerAndCapsuleCache();
            bool wasEnabled = _controller != null && _controller.enabled;
            if (wasEnabled) _controller.enabled = false;
            PlaceOnTerrainSurface();
            if (wasEnabled) _controller.enabled = true;

            _grounded = ProbeGround(groundProbeDistance + 0.1f, out RaycastHit hit, out _);
            _groundNormal = _grounded ? hit.normal : Vector3.up;
            _verticalSpeed = _grounded && profile != null ? -profile.groundStickForce : 0f;
            _airTime = 0f;
            _jumpBufferTimer = 0f;
        }

        /// <summary>Teletransporta al jugador a una posición y rotación específicas, reiniciando el estado de movimiento.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            bool wasEnabled = _controller != null && _controller.enabled;
            if (wasEnabled) _controller.enabled = false;
            transform.position = position;
            transform.rotation = rotation;
            if (wasEnabled) _controller.enabled = true;

            _planarVelocity = Vector3.zero;
            _verticalSpeed = 0f;
            _airTime = 0f;
            _jumpBufferTimer = 0f;
            _slideTimeRemaining = 0f;
            _diveTimeRemaining = 0f;
            _launchAirMomentumTimer = 0f;
            _externalVerticalLaunch = 0f;
            _externalPlanarImpulse = Vector3.zero;
            _grounded = false;
            _onSteepSlope = false;
            _groundNormal = Vector3.up;
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _standingHeight = Mathf.Max(1.2f, _controller.height);
            _standingCenter = _controller.center;
            RefreshLayerAndCapsuleCache();

            SnapToGround();

            _input = inputSourceComponent as IPlayerInputSource;
            if (_input == null) _input = GetComponent<IPlayerInputSource>();
            if (cameraReference == null && Camera.main != null) cameraReference = Camera.main.transform;
        }

        private void RefreshLayerAndCapsuleCache()
        {
            _groundLayers = groundMask.value & ~(1 << gameObject.layer);
            if (_groundLayers == 0) _groundLayers = ~(1 << gameObject.layer);
            _probeRadius = Mathf.Max(0.05f, _controller.radius * 0.92f);
        }

        private void PlaceOnTerrainSurface()
        {
            Vector3 position = transform.position;
            float bestHeight = float.NegativeInfinity;

            // 1. Comprueba colisionadores reales cercanos al jugador (plataformas, suelos, terreno con collider).
            Vector3 nearOrigin = position + Vector3.up * 2.5f;
            int hitCount = Physics.RaycastNonAlloc(nearOrigin, Vector3.down, _groundHits, 12f,
                _groundLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _groundHits[i].collider;
                if (col == null || IsSelfCollider(col)) continue;
                if (Vector3.Angle(_groundHits[i].normal, Vector3.up) > maxGroundSlope + 10f) continue;
                if (_groundHits[i].point.y > bestHeight)
                    bestHeight = _groundHits[i].point.y;
            }

            // 2. Respaldo sobre Unity Terrain activo si no había plataforma encima.
            if (float.IsNegativeInfinity(bestHeight))
            {
                Terrain[] terrains = Terrain.activeTerrains;
                for (int i = 0; i < terrains.Length; i++)
                {
                    Terrain terrain = terrains[i];
                    if (terrain == null || terrain.terrainData == null || !terrain.gameObject.activeInHierarchy) continue;

                    Vector3 origin = terrain.transform.position;
                    Vector3 size = terrain.terrainData.size;
                    if (position.x < origin.x || position.x > origin.x + size.x
                        || position.z < origin.z || position.z > origin.z + size.z) continue;

                    float surfaceHeight = origin.y + terrain.SampleHeight(position);
                    if (surfaceHeight > bestHeight)
                        bestHeight = surfaceHeight;
                }
            }

            // 3. Respaldo global para escenas basadas únicamente en mallas a cualquier altura.
            if (float.IsNegativeInfinity(bestHeight))
            {
                Vector3 skyOrigin = position + Vector3.up * 500f;
                int skyHits = Physics.RaycastNonAlloc(skyOrigin, Vector3.down, _groundHits, 1000f,
                    _groundLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < skyHits; i++)
                {
                    Collider col = _groundHits[i].collider;
                    if (col == null || IsSelfCollider(col)) continue;
                    if (_groundHits[i].point.y > bestHeight)
                        bestHeight = _groundHits[i].point.y;
                }
            }

            if (!float.IsNegativeInfinity(bestHeight))
            {
                float capsuleBottomOffset = _controller != null
                    ? (_controller.center.y - _controller.height * 0.5f)
                    : 0f;
                position.y = bestHeight - capsuleBottomOffset + 0.02f;
                transform.position = position;
            }
        }

        private bool IsSelfCollider(Collider col)
        {
            Transform t = col.transform;
            return t == transform || t.IsChildOf(transform);
        }

        /// <summary>
        /// Sondeo multi-etapa (SphereCast central + rayos perimetrales para bordes y escalones).
        /// Distingue suelo transitable de pendientes excesivas para activar deslizamiento natural.
        /// </summary>
        private bool ProbeGround(float distance, out RaycastHit walkableHit, out RaycastHit steepHit)
        {
            walkableHit = default;
            steepHit = default;
            bool foundWalkable = false;
            bool foundSteep = false;
            float bestWalkableDist = float.PositiveInfinity;

            float skin = Mathf.Max(0.01f, _controller.skinWidth);
            Vector3 worldCenter = transform.position + _controller.center;
            float bottomY = worldCenter.y - _controller.height * 0.5f;

            // Origin un poco más arriba de la base para evitar perder impacto cuando la esfera ya solapa el suelo.
            float lift = _probeRadius + skin + 0.08f;
            Vector3 sphereOrigin = new Vector3(worldCenter.x, bottomY + lift, worldCenter.z);
            float castDistance = Mathf.Max(0.02f, distance) + skin + 0.08f;

            int count = Physics.SphereCastNonAlloc(sphereOrigin, _probeRadius, Vector3.down,
                _groundHits, castDistance, _groundLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = _groundHits[i];
                if (candidate.collider == null || IsSelfCollider(candidate.collider)) continue;
                // SphereCast devuelve distance=0 y point=(0,0,0) si nace solapado; ignoramos impactos degenerados.
                if (candidate.distance <= 0.0001f && candidate.point.sqrMagnitude < 0.0001f) continue;

                // Verificación de normal real en aristas de escalones: la esfera puede golpear una esquina con normal inclinada
                // aunque la superficie bajo el contacto sea plana.
                Vector3 surfaceNormal = candidate.normal;
                float slopeAngle = Vector3.Angle(surfaceNormal, Vector3.up);
                if (slopeAngle > maxGroundSlope)
                {
                    Vector3 verifyOrigin = candidate.point + Vector3.up * 0.12f;
                    if (Physics.Raycast(verifyOrigin, Vector3.down, out RaycastHit flatCheck, 0.24f,
                            _groundLayers, QueryTriggerInteraction.Ignore) && !IsSelfCollider(flatCheck.collider))
                    {
                        float verifiedAngle = Vector3.Angle(flatCheck.normal, Vector3.up);
                        if (verifiedAngle < slopeAngle)
                        {
                            surfaceNormal = flatCheck.normal;
                            slopeAngle = verifiedAngle;
                            candidate.normal = surfaceNormal;
                        }
                    }
                }

                float footGap = bottomY - candidate.point.y;
                if (footGap > distance + skin + 0.06f) continue;

                if (slopeAngle <= maxGroundSlope)
                {
                    if (candidate.distance < bestWalkableDist)
                    {
                        bestWalkableDist = candidate.distance;
                        walkableHit = candidate;
                        foundWalkable = true;
                    }
                }
                else if (slopeAngle < 85f && !foundSteep)
                {
                    steepHit = candidate;
                    foundSteep = true;
                }
            }

            if (foundWalkable) return true;

            // Rayos corto-perimetrales para sostener los pies limpiamente en bordes de plataformas/escalones.
            float rayLift = 0.18f;
            float rayLength = rayLift + Mathf.Max(0.02f, distance) + skin;
            float ringRadius = _probeRadius * 0.72f;

            // Rayo central exacto
            if (TryGroundRay(new Vector3(worldCenter.x, bottomY + rayLift, worldCenter.z), rayLength, bottomY,
                    ref walkableHit, ref steepHit, ref foundSteep))
                return true;

            for (int i = 0; i < LedgeOffsets.Length; i++)
            {
                Vector2 offset = LedgeOffsets[i] * ringRadius;
                Vector3 rayOrigin = new Vector3(worldCenter.x + offset.x, bottomY + rayLift, worldCenter.z + offset.y);
                if (TryGroundRay(rayOrigin, rayLength, bottomY, ref walkableHit, ref steepHit, ref foundSteep))
                    return true;
            }

            return false;
        }

        private bool TryGroundRay(Vector3 origin, float maxDist, float bottomY,
            ref RaycastHit walkableHit, ref RaycastHit steepHit, ref bool foundSteep)
        {
            int hits = Physics.RaycastNonAlloc(origin, Vector3.down, _groundHits, maxDist,
                _groundLayers, QueryTriggerInteraction.Ignore);

            float closest = float.PositiveInfinity;
            bool walkable = false;
            for (int i = 0; i < hits; i++)
            {
                RaycastHit h = _groundHits[i];
                if (h.collider == null || IsSelfCollider(h.collider)) continue;
                float angle = Vector3.Angle(h.normal, Vector3.up);
                if (angle <= maxGroundSlope)
                {
                    if (h.distance < closest)
                    {
                        closest = h.distance;
                        walkableHit = h;
                        walkableHit.distance = Mathf.Max(0f, bottomY - h.point.y);
                        walkable = true;
                    }
                }
                else if (angle < 85f && !foundSteep)
                {
                    steepHit = h;
                    foundSteep = true;
                }
            }
            return walkable;
        }

        private void UpdateSlideCapsule(float dt)
        {
            float targetHeight = IsSliding ? Mathf.Max(1.05f, _standingHeight * 0.56f) : _standingHeight;
            if (!IsSliding && _controller.height < _standingHeight - 0.02f)
            {
                // Comprueba que haya techo libre antes de recuperar la altura completa
                float checkRadius = _controller.radius * 0.85f;
                Vector3 lowTop = transform.position + Vector3.up * (_controller.height - checkRadius);
                float headroomNeeded = _standingHeight - _controller.height;
                if (Physics.SphereCast(lowTop, checkRadius, Vector3.up, out RaycastHit ceilingHit,
                        headroomNeeded, _groundLayers, QueryTriggerInteraction.Ignore) && !IsSelfCollider(ceilingHit.collider))
                {
                    targetHeight = _controller.height;
                }
            }

            float nextHeight = Mathf.Lerp(_controller.height, targetHeight, 1f - Mathf.Exp(-18f * dt));
            if (Mathf.Abs(nextHeight - _controller.height) > 0.001f)
            {
                float bottomLocalY = _standingCenter.y - _standingHeight * 0.5f;
                _controller.height = nextHeight;
                _controller.center = new Vector3(_standingCenter.x, bottomLocalY + nextHeight * 0.5f, _standingCenter.z);
            }
        }

        private void Update()
        {
            JumpTriggered = false;
            LandTriggered = false;
            DiveTriggered = false;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _diveTimeRemaining = Mathf.Max(0f, _diveTimeRemaining - dt);
            if (profile == null || _input == null || _controller == null || !_controller.enabled) return;

            RefreshLayerAndCapsuleCache();

            if (_input.JumpPressed)
                _jumpBufferTimer = jumpBufferTime;
            else
                _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);

            DiveTriggered = _input.DivePressed;
            bool startSlideRequested = DiveTriggered;
            bool slideStartedThisFrame = false;

            Vector3 forward = cameraReference != null ? cameraReference.forward : transform.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.001f ? forward.normalized : transform.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 desired = right * _input.Move.x + forward * _input.Move.y;
            if (desired.sqrMagnitude > 1f) desired.Normalize();

            bool faceCamera = FaceViewDirection || ForceFaceViewDirection;
            float baseSpeed = (_input.SprintHeld ? profile.runSpeed : profile.walkSpeed) * Mathf.Max(0.25f, SpeedMultiplier);

            // Reducción ligera al retroceder mirando al frente para mantener naturalidad táctica
            if (faceCamera && desired.sqrMagnitude > 0.01f)
            {
                float forwardDot = Vector3.Dot(forward, desired.normalized);
                if (forwardDot < -0.15f)
                    baseSpeed *= Mathf.Lerp(1f, 0.84f, Mathf.InverseLerp(-0.15f, -1f, forwardDot));
            }

            Vector3 moveDirection = desired.sqrMagnitude > 0.0001f ? desired.normalized : Vector3.zero;
            float alignment = moveDirection.sqrMagnitude > 0f ? Vector3.Dot(transform.forward, moveDirection) : 1f;
            float turnScale = faceCamera ? 1f : Mathf.Clamp01(0.82f + 0.18f * alignment);

            bool wasGrounded = _grounded;

            if (IsSliding)
            {
                if (desired.sqrMagnitude > 0.01f)
                {
                    Vector3 steerTarget = desired.normalized;
                    _slideDirection = Vector3.Slerp(_slideDirection, steerTarget,
                        1f - Mathf.Exp(-slideSteering * dt)).normalized;
                }
                float downhill = 0f;
                if (ProbeGround(groundSnapDistance, out RaycastHit slopeHit, out _))
                {
                    Vector3 downhillDirection = Vector3.ProjectOnPlane(Vector3.down, slopeHit.normal);
                    if (downhillDirection.sqrMagnitude > 0.001f)
                        downhill = Vector3.Dot(_slideDirection, downhillDirection.normalized) * downhillDirection.magnitude;
                }
                float slopeAcceleration = Mathf.Clamp(downhill, -0.5f, 0.5f) * profile.gravity * 0.35f;
                float slideSpeed = Mathf.Clamp(_planarVelocity.magnitude + (slopeAcceleration - slideFriction) * dt,
                    0f, slideMaxSpeed);
                _planarVelocity = _slideDirection * slideSpeed;
                _slideTimeRemaining = Mathf.Max(0f, _slideTimeRemaining - dt);
                if (slideSpeed < 0.45f) _slideTimeRemaining = 0f;
            }
            else
            {
                _launchAirMomentumTimer = Mathf.Max(0f, _launchAirMomentumTimer - dt);
                float baseAccel = desired.sqrMagnitude > 0.01f ? baseSpeed * 6.5f : baseSpeed * 8.5f;
                if (!wasGrounded)
                {
                    baseAccel *= _launchAirMomentumTimer > 0f
                        ? (desired.sqrMagnitude > 0.01f ? 0.35f : 0.12f)
                        : (desired.sqrMagnitude > 0.01f ? 0.65f : 0.25f);
                }

                _planarVelocity = Vector3.MoveTowards(_planarVelocity, desired * baseSpeed * turnScale, baseAccel * dt);
            }

            if (faceCamera)
            {
                Quaternion target = Quaternion.LookRotation(forward, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-24f * dt));
            }
            else if (IsSliding && _slideDirection.sqrMagnitude > 0.001f)
            {
                Quaternion target = Quaternion.LookRotation(_slideDirection, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-profile.rotationSpeed * dt));
            }
            else if (desired.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(desired, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-profile.rotationSpeed * dt));
            }

            _airTime = wasGrounded ? 0f : _airTime + dt;

            bool canBeGrounded = _verticalSpeed <= 0.05f;
            bool canProbe = wasGrounded || _verticalSpeed > -fastFallSpeed;
            RaycastHit preMoveHit = default;
            RaycastHit preSteepHit = default;
            bool hasProbeGround = canBeGrounded && canProbe
                && ProbeGround(groundProbeDistance, out preMoveHit, out preSteepHit);
            bool grounded = hasProbeGround || (canBeGrounded && canProbe && _controller.isGrounded && preSteepHit.collider == null);

            if (hasProbeGround)
            {
                _groundNormal = preMoveHit.normal;
                _onSteepSlope = false;
            }
            else if (preSteepHit.collider != null)
            {
                _onSteepSlope = true;
                _steepNormal = preSteepHit.normal;
                _groundNormal = Vector3.up;
                grounded = false;
            }
            else
            {
                _onSteepSlope = false;
                if (!grounded) _groundNormal = Vector3.up;
            }

            bool jumped = false;
            if (startSlideRequested && grounded && !IsSliding && !IsDiving)
            {
                _slideDirection = _planarVelocity.sqrMagnitude > 0.04f
                    ? _planarVelocity.normalized
                    : (desired.sqrMagnitude > 0.01f ? desired : transform.forward).normalized;
                _planarVelocity = _slideDirection * Mathf.Clamp(
                    Mathf.Max(_planarVelocity.magnitude, slideMinSpeed) + slideStartBoost,
                    slideMinSpeed, slideMaxSpeed);
                _diveTimeRemaining = diveDuration;
                _slideTimeRemaining = slideDuration + diveDuration;
                slideStartedThisFrame = true;
            }
            if (startSlideRequested && (!grounded || (IsSliding && !slideStartedThisFrame))) DiveTriggered = false;

            if (_externalPlanarImpulse.sqrMagnitude > 0.0001f)
            {
                _planarVelocity += _externalPlanarImpulse;
                _externalPlanarImpulse = Vector3.zero;
            }

            // Resbalamiento físico suave cuando el jugador pisa una ladera que supera maxGroundSlope
            if (_onSteepSlope)
            {
                Vector3 slideDown = Vector3.ProjectOnPlane(Vector3.down, _steepNormal).normalized;
                _planarVelocity += Vector3.ProjectOnPlane(slideDown, Vector3.up) * (steepSlopeSlideAcceleration * dt);
            }

            bool canCoyoteJump = grounded || (_airTime <= coyoteTime && _verticalSpeed <= 0.05f && !_onSteepSlope);

            if (_externalVerticalLaunch > 0.01f)
            {
                _verticalSpeed = _externalVerticalLaunch;
                _externalVerticalLaunch = 0f;
                jumped = true;
                JumpTriggered = true;
                grounded = false;
                _grounded = false;
                _airTime = Mathf.Max(groundSnapGraceTime, coyoteTime) + 0.1f;
                _jumpBufferTimer = 0f;
            }
            else if (_jumpBufferTimer > 0f && canCoyoteJump)
            {
                _verticalSpeed = Mathf.Sqrt(2f * profile.gravity * profile.jumpHeight);
                jumped = true;
                JumpTriggered = true;
                grounded = false;
                _grounded = false;
                _slideTimeRemaining = 0f;
                _diveTimeRemaining = 0f;
                _airTime = Mathf.Max(groundSnapGraceTime, coyoteTime) + 0.1f;
                _jumpBufferTimer = 0f;
            }
            else if (grounded)
            {
                _verticalSpeed = -profile.groundStickForce;
            }
            else
            {
                _verticalSpeed -= profile.gravity * dt;
            }

            UpdateSlideCapsule(dt);

            // Proyección tangencial sobre pendientes transitables: mantiene rapidez constante cuesta arriba/abajo
            // y elimina los micro-rebotes al bajar colinas.
            Vector3 moveStep = _planarVelocity;
            if (grounded && !jumped && _groundNormal.y < 0.999f && moveStep.sqrMagnitude > 0.0001f)
            {
                float speedMag = moveStep.magnitude;
                Vector3 tangent = Vector3.ProjectOnPlane(moveStep, _groundNormal);
                if (tangent.sqrMagnitude > 0.0001f)
                    moveStep = tangent.normalized * speedMag;
            }

            CollisionFlags flags = _controller.Move((moveStep + Vector3.up * _verticalSpeed) * dt);

            // Frena la subida si golpea un techo para no quedarse flotando pegado arriba
            if ((flags & CollisionFlags.Above) != 0 && _verticalSpeed > 0f)
                _verticalSpeed = 0f;

            if ((flags & CollisionFlags.Below) != 0 && _verticalSpeed <= 0f)
            {
                if (ProbeGround(groundProbeDistance + 0.08f, out RaycastHit landHit, out RaycastHit landSteep))
                {
                    grounded = true;
                    _groundNormal = landHit.normal;
                    _onSteepSlope = false;
                    _launchAirMomentumTimer = 0f;
                    if (_verticalSpeed < -profile.groundStickForce) _verticalSpeed = -profile.groundStickForce;
                }
                else if (landSteep.collider != null)
                {
                    _onSteepSlope = true;
                    _steepNormal = landSteep.normal;
                    grounded = false;
                }
                else
                {
                    grounded = true;
                    _groundNormal = Vector3.up;
                    _launchAirMomentumTimer = 0f;
                    if (_verticalSpeed < -profile.groundStickForce) _verticalSpeed = -profile.groundStickForce;
                }
            }

            // Pegado al suelo al bajar escalones o pendientes (sólo dentro de la ventana de gracia, nunca al caer de un salto)
            if (!grounded && !jumped && !_onSteepSlope && _airTime <= groundSnapGraceTime && _verticalSpeed <= 0f
                && ProbeGround(groundSnapDistance, out RaycastHit snapHit, out _))
            {
                float bottomY = transform.position.y + _controller.center.y - _controller.height * 0.5f;
                float gap = Mathf.Max(0f, bottomY - snapHit.point.y - _controller.skinWidth * 0.5f);
                if (gap > 0.001f && gap <= groundSnapDistance)
                {
                    _controller.Move(Vector3.down * gap);
                }
                _verticalSpeed = -profile.groundStickForce;
                _groundNormal = snapHit.normal;
                grounded = true;
            }

            if (!wasGrounded && grounded && _airTime > 0.08f)
                LandTriggered = true;

            _grounded = grounded;
            if (!grounded && !jumped && _verticalSpeed < -fastFallSpeed)
            {
                _slideTimeRemaining = 0f;
                _diveTimeRemaining = 0f;
                DiveTriggered = false;
            }

            float refRunSpeed = Mathf.Max(0.01f, profile.runSpeed);
            NormalizedMoveSpeed = Mathf.Clamp01(_planarVelocity.magnitude / refRunSpeed);

            Vector3 localPlanar = transform.InverseTransformDirection(_planarVelocity) / refRunSpeed;
            LocalMoveVelocity = Vector3.ClampMagnitude(new Vector3(localPlanar.x, 0f, localPlanar.z), 1.4f);
        }

        public void Configure(PlayerMovementProfile movementProfile, Transform cameraTransform, MonoBehaviour inputSource)
        {
            profile = movementProfile;
            cameraReference = cameraTransform;
            inputSourceComponent = inputSource;
            _input = inputSource as IPlayerInputSource;
        }
    }
}
