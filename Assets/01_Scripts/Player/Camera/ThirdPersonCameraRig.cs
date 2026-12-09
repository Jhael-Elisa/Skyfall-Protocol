using Skyfall.Core;
using Skyfall.Player.Animation;
using Skyfall.Player.Input;
using Skyfall.Player.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Skyfall.Player.CameraRig
{
    [DefaultExecutionOrder(-100)]
    public sealed class ThirdPersonCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private MonoBehaviour inputSourceComponent;
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.38f, 0f);
        [SerializeField] private float distance = 3.8f;
        [SerializeField] private float minZoomDistance = 2.3f;
        [SerializeField] private float maxZoomDistance = 5.6f;
        [SerializeField] private float sensitivity = 0.13f;
        [SerializeField] private float minPitch = -32f;
        [SerializeField] private float maxPitch = 68f;
        [SerializeField, Min(0.005f)] private float followSmoothTime = 0.045f;
        [SerializeField, Min(0.01f)] private float verticalFollowSmoothTime = 0.075f;
        [SerializeField, Min(0.01f)] private float lookSmoothTime = 0.024f;
        [SerializeField, Min(0.05f)] private float collisionRadius = 0.22f;
        [SerializeField, Min(0f)] private float collisionPadding = 0.12f;
        [SerializeField, Min(0.01f)] private float collisionRecoveryTime = 0.13f;
        [SerializeField] private LayerMask collisionLayers = ~((1 << 2) | (1 << 5));

        [Header("Encuadre en tercera persona")]
        [Tooltip("Desplazamiento lateral ligero al explorar para no tapar la mira con la cabeza del jugador.")]
        [SerializeField] private float defaultShoulderOffset = 0.32f;
        [Tooltip("Adelanto sutil del foco en la dirección de marcha (look-ahead).")]
        [SerializeField, Range(0f, 0.45f)] private float movementLookAhead = 0.16f;
        [Tooltip("Aumento de FOV al esprintar para sensación de velocidad.")]
        [SerializeField, Range(0f, 12f)] private float sprintFovBoost = 4.5f;

        [Header("Primera persona")]
        [Tooltip("Altura (m, en espacio de mundo) de la cámara por encima del hueso de la cabeza durante el slide.")]
        [SerializeField] private float slideEyeAboveHead = 0.1f;
        [Tooltip("Tiempo (s) que tarda la cámara en acompañar la altura de la cabeza al entrar o salir del slide.")]
        [SerializeField, Min(0.01f)] private float slideEyeBlendTime = 0.12f;
        [Tooltip("Suavizado (1/s) con el que la cámara sigue la altura de la cabeza durante el slide.")]
        [SerializeField, Min(1f)] private float slideEyeFollowSpeed = 25f;

        [Header("Apuntado (Clic derecho)")]
        [SerializeField] private float aimDistance = 1.95f;
        [SerializeField] private Vector3 aimShoulderOffset = new Vector3(0.56f, 0.12f, 0f);
        [SerializeField, Range(30f, 75f)] private float aimFov = 48f;
        [SerializeField, Min(1f)] private float aimBlendSpeed = 14f;

        private Camera _camera;
        private float _baseFov = 60f;
        private float _currentFov = 60f;
        private float _aimBlend;
        private float _sprintBlend;
        private float _shoulderSide = 1f;
        private float _smoothedShoulderSide = 1f;
        private float _userZoomDistance;
        private float _recoilPitch;
        private float _recoilYaw;
        private float _landingDipOffset;
        private float _landingDipVelocity;
        private IPlayerInputSource _input;
        private PlayerMotor _motor;
        private CharacterController _capsule;
        private Animator _animator;
        private Transform _head;
        private PlayerSlideGrounding _slideGrounding;
        private Renderer[] _renderers = System.Array.Empty<Renderer>();
        private bool[] _previousVisibility = System.Array.Empty<bool>();
        private bool _firstPerson;
        private bool _ditherHidden;
        private float _targetYaw;
        private float _targetPitch = 12f;
        private float _yaw;
        private float _pitch = 12f;
        private float _yawVelocity;
        private float _pitchVelocity;
        private float _currentDistance;
        private float _distanceVelocity;
        private Vector2 _planarFocusVelocity;
        private float _verticalFocusVelocity;
        private Vector3 _smoothedFocus;
        private Vector3 _lookAheadOffset;
        private bool _hasFocus;
        private float _slideEyeBlend;
        private float _slideEyeBlendVelocity;
        private float _slideEyeY;
        private bool _slideEyeYReady;
        private AnimatorCullingMode _previousCullingMode;
        private bool _cullingOverridden;
        private readonly RaycastHit[] _collisionHits = new RaycastHit[16];

        public bool IsFirstPerson => _firstPerson;
        public float AimBlend => _aimBlend;
        public float PitchDegrees => _pitch;
        public float YawDegrees => _yaw;

        public void AddRecoil(float pitchDegrees, float yawDegrees)
        {
            _recoilPitch += pitchDegrees;
            _recoilYaw += yawDegrees;
        }

        /// <summary>Coloca inmediatamente la cámara detrás de la orientación actual del objetivo sin latigazo.</summary>
        public void SnapBehindTarget()
        {
            if (target == null) return;
            CacheTarget();
            _targetYaw = _yaw = target.eulerAngles.y;
            _targetPitch = _pitch = 12f;
            _yawVelocity = 0f;
            _pitchVelocity = 0f;
            _currentDistance = _userZoomDistance > 0.1f ? _userZoomDistance : distance;
            _distanceVelocity = 0f;
            _lookAheadOffset = Vector3.zero;
            _smoothedFocus = target.position + targetOffset;
            _planarFocusVelocity = Vector2.zero;
            _verticalFocusVelocity = 0f;
            _hasFocus = true;

            Quaternion orbit = Quaternion.Euler(_pitch, _yaw, 0f);
            transform.rotation = orbit;
            if (!_firstPerson)
                transform.position = _smoothedFocus - (orbit * Vector3.forward) * _currentDistance;
        }

        public void Configure(Transform followTarget, MonoBehaviour inputSource)
        {
            SetFirstPerson(false);
            target = followTarget;
            inputSourceComponent = inputSource;
            _input = inputSource as IPlayerInputSource;
            _userZoomDistance = Mathf.Clamp(distance, minZoomDistance, maxZoomDistance);
            SnapBehindTarget();
        }

        private void CacheTarget()
        {
            if (target == null) return;
            _motor = target.GetComponent<PlayerMotor>();
            _capsule = target.GetComponent<CharacterController>();
            _animator = null;
            foreach (Animator anim in target.GetComponentsInChildren<Animator>(false))
            {
                if (anim != null && anim.gameObject.activeInHierarchy)
                {
                    _animator = anim;
                    break;
                }
            }
            if (_animator == null) _animator = target.GetComponentInChildren<Animator>(true);

            _slideGrounding = _animator != null ? _animator.GetComponent<PlayerSlideGrounding>() : null;
            if (_slideGrounding == null) _slideGrounding = target.GetComponentInChildren<PlayerSlideGrounding>();
            _head = null;
            _slideEyeYReady = false;
            _renderers = target.GetComponentsInChildren<Renderer>(true);
            _previousVisibility = new bool[_renderers.Length];
        }

        private void SetFirstPerson(bool enabled)
        {
            if (_firstPerson == enabled) return;
            _firstPerson = enabled;
            _slideEyeBlend = 0f;
            _slideEyeBlendVelocity = 0f;
            _slideEyeYReady = false;

            if (_animator == null || !_animator.gameObject.activeInHierarchy)
                CacheTarget();

            if (_animator != null)
            {
                if (enabled)
                {
                    _previousCullingMode = _animator.cullingMode;
                    _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    _cullingOverridden = true;
                }
                else if (_cullingOverridden)
                {
                    _animator.cullingMode = _previousCullingMode;
                    _cullingOverridden = false;
                }
            }

            if (_motor != null) _motor.FaceViewDirection = enabled;
            ApplyModelVisibility(!enabled);
            _ditherHidden = false;
            _hasFocus = false;
        }

        private void ApplyModelVisibility(bool visible)
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                var renderer = _renderers[i];
                if (!renderer) continue;
                if (!visible)
                {
                    _previousVisibility[i] = renderer.forceRenderingOff;
                    renderer.forceRenderingOff = true;
                }
                else
                {
                    renderer.forceRenderingOff = _previousVisibility[i];
                }
            }
        }

        private void OnDisable()
        {
            if (_ditherHidden && !_firstPerson)
            {
                ApplyModelVisibility(true);
                _ditherHidden = false;
            }
            SetFirstPerson(false);
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_camera != null) _baseFov = _currentFov = _camera.fieldOfView;
            _userZoomDistance = Mathf.Clamp(distance, minZoomDistance, maxZoomDistance);

            // Asegura que la capa Default (0) siempre esté incluida en la máscara de colisión de cámara
            // y que Ignore Raycast (2) + UI (5) queden excluidas.
            collisionLayers = (collisionLayers.value | 1) & ~((1 << 2) | (1 << 5));

            if (target == null)
            {
                PlayerMotor player = FindAnyObjectByType<PlayerMotor>();
                if (player != null) target = player.transform;
            }

            _input = inputSourceComponent as IPlayerInputSource;
            if (_input == null && target != null)
            {
                MonoBehaviour[] components = target.GetComponents<MonoBehaviour>();
                for (int i = 0; i < components.Length; i++)
                {
                    if (components[i] is not IPlayerInputSource input) continue;
                    inputSourceComponent = components[i];
                    _input = input;
                    break;
                }
            }

            if (target != null)
                SnapBehindTarget();

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            if (target == null || _input == null) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Recuperación limpia del bloqueo de cursor al hacer clic dentro de la ventana de juego
            if (!GameUIState.BlocksGameplay && Cursor.lockState != CursorLockMode.Locked)
            {
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }

            if (_input.ToggleViewPressed) SetFirstPerson(!_firstPerson);

            // Tecla X o Alt izquierdo: cambio de hombro táctico (derecha <-> izquierda) en tercera persona
            if (!GameUIState.BlocksGameplay && !_firstPerson && Keyboard.current != null &&
                (Keyboard.current.xKey.wasPressedThisFrame || Keyboard.current.leftAltKey.wasPressedThisFrame))
            {
                _shoulderSide = -_shoulderSide;
            }
            _smoothedShoulderSide = Mathf.Lerp(_smoothedShoulderSide, _shoulderSide, 1f - Mathf.Exp(-14f * dt));

            // Rueda del ratón: ajuste suave de distancia de cámara cuando no se está apuntando
            if (!GameUIState.BlocksGameplay && !_firstPerson && !_input.AimHeld && Mouse.current != null)
            {
                float scroll = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    float step = Mathf.Sign(scroll) * 0.32f;
                    _userZoomDistance = Mathf.Clamp(_userZoomDistance - step, minZoomDistance, maxZoomDistance);
                }
            }

            // Reacción sutil de amortiguación al aterrizar de un salto
            if (_motor != null && _motor.LandTriggered)
                _landingDipVelocity -= 1.15f;
            _landingDipVelocity += (-_landingDipOffset * 75f - _landingDipVelocity * 14f) * dt;
            _landingDipOffset = Mathf.Clamp(_landingDipOffset + _landingDipVelocity * dt, -0.14f, 0.06f);

            float aimTarget = _input.AimHeld ? 1f : 0f;
            _aimBlend = Mathf.Lerp(_aimBlend, aimTarget, 1f - Mathf.Exp(-aimBlendSpeed * dt));

            float sprintTarget = (_motor != null && _motor.IsSprinting && _motor.NormalizedMoveSpeed > 0.55f && !_input.AimHeld) ? 1f : 0f;
            _sprintBlend = Mathf.Lerp(_sprintBlend, sprintTarget, 1f - Mathf.Exp(-7f * dt));

            if (_camera != null)
            {
                float desiredFov = Mathf.Lerp(_baseFov + sprintFovBoost * _sprintBlend, aimFov, _aimBlend);
                _currentFov = Mathf.Lerp(_currentFov, desiredFov, 1f - Mathf.Exp(-14f * dt));
                _camera.fieldOfView = _currentFov;
            }

            float recoilStep = 1f - Mathf.Exp(-20f * dt);
            float consumePitch = _recoilPitch * recoilStep;
            float consumeYaw = _recoilYaw * recoilStep;
            _recoilPitch -= consumePitch;
            _recoilYaw -= consumeYaw;

            float userSensSetting = Mathf.Clamp(GameSettings.MouseSensitivity, 0.25f, 2.5f);
            float sensScale = sensitivity * userSensSetting * Mathf.Lerp(1f, 0.7f, _aimBlend);

            Vector2 lookDelta = Vector2.ClampMagnitude(_input.Look, 95f);
            _targetYaw += lookDelta.x * sensScale + consumeYaw;
            _targetPitch = Mathf.Clamp(_targetPitch - lookDelta.y * sensScale - consumePitch,
                _firstPerson ? -85f : minPitch, _firstPerson ? 85f : maxPitch);

            if (lookSmoothTime <= 0.001f)
            {
                _yaw = _targetYaw;
                _pitch = _targetPitch;
            }
            else
            {
                _yaw = Mathf.SmoothDampAngle(_yaw, _targetYaw, ref _yawVelocity, lookSmoothTime, Mathf.Infinity, dt);
                _pitch = Mathf.SmoothDamp(_pitch, _targetPitch, ref _pitchVelocity, lookSmoothTime, Mathf.Infinity, dt);
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_animator == null || !_animator.gameObject.activeInHierarchy)
                CacheTarget();

            if (_firstPerson)
            {
                Vector3 eye = _capsule != null
                    ? target.TransformPoint(_capsule.center + Vector3.up * (_capsule.height * 0.39f))
                    : target.position + targetOffset;

                bool sliding = (_slideGrounding != null && _slideGrounding.IsSliding) || (_motor != null && _motor.IsSliding);
                ResolveHeadBone();
                float blendTarget = sliding && _head != null ? 1f : 0f;
                _slideEyeBlend = Mathf.SmoothDamp(_slideEyeBlend, blendTarget, ref _slideEyeBlendVelocity,
                    slideEyeBlendTime, Mathf.Infinity, dt);

                if (_head != null && _slideEyeBlend > 0.001f)
                {
                    float headEyeY = _head.position.y + slideEyeAboveHead;
                    if (!_slideEyeYReady)
                    {
                        _slideEyeY = headEyeY;
                        _slideEyeYReady = true;
                    }
                    _slideEyeY = Mathf.Lerp(_slideEyeY, headEyeY,
                        1f - Mathf.Exp(-slideEyeFollowSpeed * dt));
                    eye.y = Mathf.Lerp(eye.y, _slideEyeY, _slideEyeBlend);
                }
                else
                {
                    _slideEyeYReady = false;
                }

                eye.y += _landingDipOffset * 0.6f;
                transform.position = eye;
                transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
                return;
            }

            Quaternion orbit = Quaternion.Euler(_pitch, _yaw, 0f);
            Quaternion yawOnly = Quaternion.Euler(0f, _yaw, 0f);

            // Ajuste dinámico de altura del pivote durante deslizamiento
            float slideDrop = (_motor != null && _motor.IsSliding) ? -0.46f : 0f;

            // Look-ahead ligero en la dirección del movimiento cuando no apunta
            Vector3 desiredLookAhead = Vector3.zero;
            if (_motor != null && _aimBlend < 0.95f)
            {
                desiredLookAhead = _motor.PlanarVelocity * (movementLookAhead * 0.22f * (1f - _aimBlend));
                desiredLookAhead = Vector3.ClampMagnitude(desiredLookAhead, movementLookAhead);
            }
            _lookAheadOffset = Vector3.Lerp(_lookAheadOffset, desiredLookAhead, 1f - Mathf.Exp(-7f * dt));

            // Pivote central del cuerpo (seguro frente a paredes: siempre dentro de la cápsula del jugador)
            Vector3 bodyPivot = target.position + new Vector3(0f, targetOffset.y + slideDrop + _landingDipOffset, 0f) + _lookAheadOffset;
            if (!_hasFocus)
            {
                _smoothedFocus = bodyPivot;
                _planarFocusVelocity = Vector2.zero;
                _verticalFocusVelocity = 0f;
                _hasFocus = true;
            }

            // Seguimiento separado XZ (rápido y preciso) vs Y (suave en escalones y saltos)
            Vector2 currentXZ = new Vector2(_smoothedFocus.x, _smoothedFocus.z);
            Vector2 targetXZ = new Vector2(bodyPivot.x, bodyPivot.z);
            Vector2 nextXZ = Vector2.SmoothDamp(currentXZ, targetXZ, ref _planarFocusVelocity,
                followSmoothTime, Mathf.Infinity, dt);
            float nextY = Mathf.SmoothDamp(_smoothedFocus.y, bodyPivot.y, ref _verticalFocusVelocity,
                verticalFollowSmoothTime, Mathf.Infinity, dt);
            _smoothedFocus = new Vector3(nextXZ.x, nextY, nextXZ.y);

            // Desplazamiento lateral de hombro verificado contra paredes para que la cámara nunca atraviese esquinas laterales
            float desiredShoulderX = Mathf.Lerp(defaultShoulderOffset, aimShoulderOffset.x, _aimBlend) * _smoothedShoulderSide;
            float desiredShoulderY = aimShoulderOffset.y * _aimBlend;
            Vector3 shoulderRight = yawOnly * Vector3.right;
            float safeShoulderMag = GetSafeLateralOffset(_smoothedFocus, shoulderRight * Mathf.Sign(desiredShoulderX), Mathf.Abs(desiredShoulderX));
            Vector3 finalFocus = _smoothedFocus + shoulderRight * (safeShoulderMag * Mathf.Sign(desiredShoulderX)) + Vector3.up * desiredShoulderY;

            float baseDist = _userZoomDistance > 0.1f ? _userZoomDistance : distance;
            float desiredDistance = Mathf.Lerp(baseDist, aimDistance, _aimBlend);
            Vector3 direction = -(orbit * Vector3.forward);
            float safeDistance = GetSafeDistance(finalFocus, direction, desiredDistance);

            if (safeDistance < _currentDistance)
            {
                // Acercamiento inmediato cuando un muro bloquea la línea de visión para evitar clipping
                _currentDistance = safeDistance;
                _distanceVelocity = 0f;
            }
            else
            {
                _currentDistance = Mathf.SmoothDamp(_currentDistance, safeDistance,
                    ref _distanceVelocity, collisionRecoveryTime, Mathf.Infinity, dt);
            }

            // Si un muro empuja la cámara dentro de la malla del propio jugador (< 0.55 m), ocultamos temporalmente
            // los renderers para evitar ver el interior de la cabeza o el torso.
            bool tooCloseToMesh = _currentDistance < 0.52f;
            if (tooCloseToMesh != _ditherHidden)
            {
                _ditherHidden = tooCloseToMesh;
                ApplyModelVisibility(!tooCloseToMesh);
            }

            transform.position = finalFocus + direction * _currentDistance;
            transform.rotation = orbit;
        }

        private void ResolveHeadBone()
        {
            if (_head != null && _head.gameObject.activeInHierarchy) return;
            _head = null;
            if (_animator == null || _animator.avatar == null || !_animator.isHuman) return;
            _head = _animator.GetBoneTransform(HumanBodyBones.Head);
        }

        private float GetSafeLateralOffset(Vector3 origin, Vector3 lateralDir, float maxOffset)
        {
            if (maxOffset <= 0.001f || lateralDir.sqrMagnitude < 0.001f) return 0f;
            int hitCount = Physics.SphereCastNonAlloc(origin, collisionRadius * 0.85f, lateralDir.normalized,
                _collisionHits, maxOffset + collisionPadding, collisionLayers, QueryTriggerInteraction.Ignore);

            float safe = maxOffset;
            for (int i = 0; i < hitCount; i++)
            {
                Collider hitCollider = _collisionHits[i].collider;
                if (hitCollider == null || IsPartOfTarget(hitCollider.transform)) continue;
                if (_collisionHits[i].distance <= 0.0001f && _collisionHits[i].point.sqrMagnitude < 0.0001f) continue;
                safe = Mathf.Min(safe, Mathf.Max(0f, _collisionHits[i].distance - collisionPadding));
            }
            return safe;
        }

        private float GetSafeDistance(Vector3 focus, Vector3 direction, float maxDistance)
        {
            float safeDistance = maxDistance;
            int hitCount = Physics.SphereCastNonAlloc(focus, collisionRadius, direction,
                _collisionHits, maxDistance + collisionPadding, collisionLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                Collider hitCollider = _collisionHits[i].collider;
                if (hitCollider == null || IsPartOfTarget(hitCollider.transform)) continue;
                if (_collisionHits[i].distance <= 0.0001f && _collisionHits[i].point.sqrMagnitude < 0.0001f) continue;

                safeDistance = Mathf.Min(safeDistance,
                    Mathf.Max(0.12f, _collisionHits[i].distance - collisionPadding));
            }

            return safeDistance;
        }

        private bool IsPartOfTarget(Transform candidate)
        {
            return target != null && (candidate == target || candidate.IsChildOf(target));
        }
    }
}
