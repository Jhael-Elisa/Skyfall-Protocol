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
        [SerializeField] private float groundProbeDistance = 0.15f;
        [Tooltip("Distancia máxima para pegarse al suelo al bajar cuestas o escalones.")]
        [SerializeField] private float groundSnapDistance = 0.45f;
        [Tooltip("Pendiente máxima (grados) que se considera suelo transitable.")]
        [SerializeField] private float maxGroundSlope = 55f;
        [Tooltip("Tiempo máximo (s) sin tocar suelo en el que se permite el ajuste de pegado. " +
                 "Evita que al caer de un salto el personaje se pegue al suelo antes de llegar.")]
        [SerializeField, Min(0f)] private float groundSnapGraceTime = 0.12f;
        [Tooltip("Velocidad de caída (m/s) a partir de la cual se aterriza por colisión de la cápsula y no por sondeo.")]
        [SerializeField, Min(0f)] private float fastFallSpeed = 4f;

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
        private bool _grounded;
        private float _slideTimeRemaining;
        private float _diveTimeRemaining;
        private Vector3 _slideDirection;
        private float _externalVerticalLaunch;
        private Vector3 _externalPlanarImpulse;
        private float _launchAirMomentumTimer;

        public float NormalizedMoveSpeed { get; private set; }
        public float PlanarSpeed => _planarVelocity.magnitude;
        public bool IsGrounded => _grounded;
        public bool IsSprinting => _input != null && _input.SprintHeld;
        public bool JumpTriggered { get; private set; }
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
        }

        public void ApplyCharacterSpeed(float speed)
        {
            profile = Instantiate(profile);
            float ratio = profile.walkSpeed / profile.runSpeed;
            profile.runSpeed = speed;
            profile.walkSpeed = speed * ratio;
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _groundLayers = groundMask.value & ~(1 << gameObject.layer);
            _probeRadius = Mathf.Max(0.05f, _controller.radius * 0.9f);
            PlaceOnTerrainSurface();
            _grounded = ProbeGround(groundProbeDistance, out _);
            _input = inputSourceComponent as IPlayerInputSource;
            if (_input == null) _input = GetComponent<IPlayerInputSource>();
            if (cameraReference == null && Camera.main != null) cameraReference = Camera.main.transform;
        }

        private void PlaceOnTerrainSurface()
        {
            Terrain[] terrains = Terrain.activeTerrains;
            Vector3 position = transform.position;
            Terrain bestTerrain = null;
            float bestHeight = float.NegativeInfinity;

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
                {
                    bestHeight = surfaceHeight;
                    bestTerrain = terrain;
                }
            }

            if (bestTerrain != null)
            {
                position.y = bestHeight + 0.04f;
                transform.position = position;
                return;
            }

            // Keep the player grounded in scenes that use mesh colliders instead of Unity Terrains.
            Vector3 rayOrigin = position + Vector3.up * 1000f;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 2000f,
                    _groundLayers, QueryTriggerInteraction.Ignore))
            {
                position.y = hit.point.y + 0.04f;
                transform.position = position;
            }
        }

        /// <summary>
        /// Lanza una esfera del tamaño de la base de la cápsula hacia abajo y comprueba el ángulo del impacto.
        /// Es más fiable que CharacterController.isGrounded en terrenos con pendientes o escalones.
        /// </summary>
        private bool ProbeGround(float distance, out RaycastHit hit)
        {
            hit = default;
            Vector3 origin = transform.position + _controller.center;
            origin.y -= _controller.height * 0.5f - _probeRadius;
            float castDistance = Mathf.Max(0.01f, distance) + _probeRadius;
            if (!Physics.SphereCast(origin, _probeRadius, Vector3.down, out hit, castDistance,
                    _groundLayers, QueryTriggerInteraction.Ignore))
                return false;

            return Vector3.Angle(hit.normal, Vector3.up) <= maxGroundSlope;
        }

        private void Update()
        {
            JumpTriggered = false;
            DiveTriggered = false;
            _diveTimeRemaining = Mathf.Max(0f, _diveTimeRemaining - Time.deltaTime);
            if (profile == null || _input == null) return;
            DiveTriggered = _input.DivePressed;
            bool startSlideRequested = DiveTriggered;
            bool slideStartedThisFrame = false;

            Vector3 forward = cameraReference != null ? cameraReference.forward : transform.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.001f ? forward.normalized : transform.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 desired = right * _input.Move.x + forward * _input.Move.y;
            if (desired.sqrMagnitude > 1f) desired.Normalize();

            // F comienza un deslizamiento sólo desde el suelo, y el movimiento de la cápsula
            // se mantiene en el motor para conservar colisiones y seguimiento de pendientes.
            float speed = (_input.SprintHeld ? profile.runSpeed : profile.walkSpeed) * Mathf.Max(0.25f, SpeedMultiplier);

            // Al girar en seco se reduce un poco el avance: evita que el pie "patine" al pivotar.
            bool faceCamera = FaceViewDirection || ForceFaceViewDirection;
            Vector3 moveDirection = desired.sqrMagnitude > 0.0001f ? desired.normalized : Vector3.zero;
            float alignment = moveDirection.sqrMagnitude > 0f ? Vector3.Dot(transform.forward, moveDirection) : 1f;
            float turnScale = faceCamera ? 1f : Mathf.Clamp01(0.8f + 0.2f * alignment);

            // Aceleración/frenada progresivas: arrancar y parar se sienten menos robóticos.
            if (IsSliding)
            {
                if (desired.sqrMagnitude > 0.01f)
                {
                    Vector3 steerTarget = desired.normalized;
                    _slideDirection = Vector3.Slerp(_slideDirection, steerTarget,
                        1f - Mathf.Exp(-slideSteering * Time.deltaTime)).normalized;
                }
                float downhill = 0f;
                if (ProbeGround(groundSnapDistance, out RaycastHit slopeHit))
                {
                    Vector3 downhillDirection = Vector3.ProjectOnPlane(Vector3.down, slopeHit.normal);
                    if (downhillDirection.sqrMagnitude > 0.001f)
                        downhill = Vector3.Dot(_slideDirection, downhillDirection.normalized) * downhillDirection.magnitude;
                }
                float slopeAcceleration = Mathf.Clamp(downhill, -0.5f, 0.5f) * profile.gravity * 0.35f;
                float slideSpeed = Mathf.Clamp(_planarVelocity.magnitude + (slopeAcceleration - slideFriction) * Time.deltaTime,
                    0f, slideMaxSpeed);
                _planarVelocity = _slideDirection * slideSpeed;
                _slideTimeRemaining = Mathf.Max(0f, _slideTimeRemaining - Time.deltaTime);
            }
            else
            {
                _launchAirMomentumTimer = Mathf.Max(0f, _launchAirMomentumTimer - Time.deltaTime);
                float baseAccel = desired.sqrMagnitude > 0.01f ? speed * 5f : speed * 7f;
                // En el aire tras un trampolín o explosión conservamos el impulso horizontal con control suave
                if (!_grounded && _launchAirMomentumTimer > 0f)
                    baseAccel *= desired.sqrMagnitude > 0.01f ? 0.35f : 0.12f;

                _planarVelocity = Vector3.MoveTowards(_planarVelocity, desired * speed * turnScale, baseAccel * Time.deltaTime);
            }
            if (faceCamera)
            {
                transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            }
            else if (IsSliding && _slideDirection.sqrMagnitude > 0.001f)
            {
                Quaternion target = Quaternion.LookRotation(_slideDirection, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-profile.rotationSpeed * Time.deltaTime));
            }
            else if (desired.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(desired, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-profile.rotationSpeed * Time.deltaTime));
            }

            // Tiempo desde que dejó de estar apoyado. El pegado al suelo sólo vale para huecos cortos
            // (bajar cuestas o escalones), nunca para la caída de un salto.
            _airTime = _grounded ? 0f : _airTime + Time.deltaTime;

            // Mientras sube (salto) no se considera apoyado: si no, el sondeo anularía el salto.
            bool canBeGrounded = _verticalSpeed <= 0.01f;
            // En caída rápida el aterrizaje lo resuelve la colisión de la cápsula: frenar por sondeo
            // dejaría al personaje flotando unos centímetros antes de tocar el suelo.
            bool canProbe = _grounded || _verticalSpeed > -fastFallSpeed;
            bool grounded = canBeGrounded && canProbe
                && (ProbeGround(groundProbeDistance, out _) || _controller.isGrounded);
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

            if (_externalVerticalLaunch > 0.01f)
            {
                _verticalSpeed = _externalVerticalLaunch;
                _externalVerticalLaunch = 0f;
                jumped = true;
                JumpTriggered = true;
                grounded = false;
                _grounded = false;
                _airTime = groundSnapGraceTime + 0.1f;
            }
            else if (grounded)
            {
                _verticalSpeed = -profile.groundStickForce;
                if (_input.JumpPressed)
                {
                    _verticalSpeed = Mathf.Sqrt(2f * profile.gravity * profile.jumpHeight);
                    jumped = true;
                    JumpTriggered = true;
                    grounded = false;
                }
            }
            else
            {
                _verticalSpeed -= profile.gravity * Time.deltaTime;
            }

            CollisionFlags flags = _controller.Move((_planarVelocity + Vector3.up * _verticalSpeed) * Time.deltaTime);
            if ((flags & CollisionFlags.Below) != 0 && _verticalSpeed <= 0f)
            {
                grounded = true;
                _launchAirMomentumTimer = 0f;
                if (_verticalSpeed < -profile.groundStickForce) _verticalSpeed = -profile.groundStickForce;
            }

            // Al bajar pendientes o escalones, pega al personaje al suelo para no "flotar" ni vibrar.
            // Sólo se permite en huecos cortos: al aterrizar de un salto el ajuste llegaba a bajar
            // al personaje hasta 0,45 m de golpe en un frame (se veía como un teletransporte).
            if (!grounded && !jumped && _airTime <= groundSnapGraceTime && _verticalSpeed <= 0f
                && ProbeGround(groundSnapDistance, out RaycastHit snapHit))
            {
                float gap = Mathf.Max(0f, snapHit.distance - _probeRadius);
                if (gap > 0.001f)
                {
                    _controller.Move(Vector3.down * Mathf.Min(gap, groundSnapDistance));
                    _verticalSpeed = -profile.groundStickForce;
                }
                grounded = true;
            }

            _grounded = grounded;
            if (!grounded && !jumped && _verticalSpeed < -fastFallSpeed)
            {
                _slideTimeRemaining = 0f;
                _diveTimeRemaining = 0f;
                DiveTriggered = false;
            }
            NormalizedMoveSpeed = Mathf.Clamp01(_planarVelocity.magnitude / Mathf.Max(0.01f, profile.runSpeed));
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
