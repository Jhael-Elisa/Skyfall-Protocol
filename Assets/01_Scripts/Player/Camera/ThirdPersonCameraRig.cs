using Skyfall.Player.Animation;
using Skyfall.Player.Input;
using Skyfall.Player.Movement;
using UnityEngine;

namespace Skyfall.Player.CameraRig
{
    [DefaultExecutionOrder(-100)]
    public sealed class ThirdPersonCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private MonoBehaviour inputSourceComponent;
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.25f, 0f);
        [SerializeField] private float distance = 3.8f;
        [SerializeField] private float sensitivity = 0.12f;
        [SerializeField] private float minPitch = -25f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField, Min(0.01f)] private float followSmoothTime = 0.08f;
        [SerializeField, Min(0.05f)] private float collisionRadius = 0.22f;
        [SerializeField, Min(0f)] private float collisionPadding = 0.12f;
        [SerializeField, Min(0.01f)] private float collisionRecoveryTime = 0.14f;
        [SerializeField] private LayerMask collisionLayers = ~(1 << 2);

        [Header("Primera persona")]
        [Tooltip("Altura (m, en espacio de mundo) de la cámara por encima del hueso de la cabeza durante el slide.")]
        [SerializeField] private float slideEyeAboveHead = 0.1f;
        [Tooltip("Tiempo (s) que tarda la cámara en acompañar la altura de la cabeza al entrar o salir del slide.")]
        [SerializeField, Min(0.01f)] private float slideEyeBlendTime = 0.12f;
        [Tooltip("Suavizado (1/s) con el que la cámara sigue la altura de la cabeza durante el slide.")]
        [SerializeField, Min(1f)] private float slideEyeFollowSpeed = 25f;

        [Header("Apuntado (Clic derecho)")]
        [SerializeField] private float aimDistance = 2.05f;
        [SerializeField] private Vector3 aimShoulderOffset = new Vector3(0.52f, 0.14f, 0f);
        [SerializeField, Range(30f, 75f)] private float aimFov = 48f;
        [SerializeField, Min(1f)] private float aimBlendSpeed = 12f;

        private Camera _camera;
        private float _baseFov = 60f;
        private float _aimBlend;
        private float _recoilPitch;
        private float _recoilYaw;
        private IPlayerInputSource _input;
        private PlayerMotor _motor;
        private CharacterController _capsule;
        private Animator _animator;
        private Transform _head;
        private PlayerSlideGrounding _slideGrounding;
        private Renderer[] _renderers;
        private bool[] _previousVisibility;
        private bool _firstPerson;
        private float _yaw;
        private float _pitch = 12f;
        private float _currentDistance;
        private float _distanceVelocity;
        private Vector3 _focusVelocity;
        private Vector3 _smoothedFocus;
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

        public void AddRecoil(float pitchDegrees, float yawDegrees)
        {
            _recoilPitch += pitchDegrees;
            _recoilYaw += yawDegrees;
        }

        public void Configure(Transform followTarget, MonoBehaviour inputSource)
        {
            SetFirstPerson(false);
            target = followTarget;
            inputSourceComponent = inputSource;
            _input = inputSource as IPlayerInputSource;
            _hasFocus = false;
            _currentDistance = distance;
            _distanceVelocity = 0f;
            CacheTarget();
        }

        private void CacheTarget()
        {
            if (target == null) return;
            _motor = target.GetComponent<PlayerMotor>();
            _capsule = target.GetComponent<CharacterController>();
            _animator = target.GetComponent<Animator>();
            if (_animator == null) _animator = target.GetComponentInChildren<Animator>();
            _slideGrounding = target.GetComponent<PlayerSlideGrounding>();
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

            // Al ocultar los renderers en primera persona Unity culea el Animator y deja de
            // actualizar los huesos: sin esto la cabeza no baja en el slide y el IK de suelo no se
            // evalúa. Se fuerza el animado completo sólo mientras dura la vista en primera persona.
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
            for (int i = 0; i < _renderers.Length; i++)
            {
                var renderer = _renderers[i];
                if (!renderer) continue;
                if (enabled) _previousVisibility[i] = renderer.forceRenderingOff;
                renderer.forceRenderingOff = enabled || _previousVisibility[i];
            }
            _hasFocus = false;
        }

        private void OnDisable() => SetFirstPerson(false);

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_camera != null) _baseFov = _camera.fieldOfView;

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
            {
                CacheTarget();
                _yaw = target.eulerAngles.y;
                _currentDistance = distance;
                _smoothedFocus = target.position + targetOffset;
                _hasFocus = true;
            }
            Cursor.lockState = CursorLockMode.Locked;
        }

        private void Update()
        {
            if (target == null || _input == null) return;
            if (_input.ToggleViewPressed) SetFirstPerson(!_firstPerson);

            float aimTarget = _input.AimHeld ? 1f : 0f;
            _aimBlend = Mathf.Lerp(_aimBlend, aimTarget, 1f - Mathf.Exp(-aimBlendSpeed * Time.deltaTime));
            if (_camera != null)
                _camera.fieldOfView = Mathf.Lerp(_baseFov, aimFov, _aimBlend);

            float recoilStep = 1f - Mathf.Exp(-18f * Time.deltaTime);
            float consumePitch = _recoilPitch * recoilStep;
            float consumeYaw = _recoilYaw * recoilStep;
            _recoilPitch -= consumePitch;
            _recoilYaw -= consumeYaw;

            float sensScale = Mathf.Lerp(1f, 0.72f, _aimBlend);
            _yaw += _input.Look.x * sensitivity * sensScale + consumeYaw;
            _pitch = Mathf.Clamp(_pitch - _input.Look.y * sensitivity * sensScale - consumePitch,
                _firstPerson ? -85f : minPitch, _firstPerson ? 85f : maxPitch);
            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (_firstPerson)
            {
                Vector3 eye = _capsule != null
                    ? target.TransformPoint(_capsule.center + Vector3.up * (_capsule.height * 0.39f))
                    : target.position + targetOffset;

                // Durante el slide la cámara baja con la cabeza real del esqueleto. El clip deja el
                // cuerpo a ras de suelo, así que el punto de vista debe acompañar esa altura para que
                // el deslizamiento se sienta, en vez de seguir a la altura de pie de la cápsula.
                bool sliding = _slideGrounding != null && _slideGrounding.IsSliding;
                ResolveHeadBone();
                float blendTarget = sliding && _head != null ? 1f : 0f;
                _slideEyeBlend = Mathf.SmoothDamp(_slideEyeBlend, blendTarget, ref _slideEyeBlendVelocity,
                    slideEyeBlendTime, Mathf.Infinity, Time.deltaTime);

                if (_head != null && _slideEyeBlend > 0.001f)
                {
                    float headEyeY = _head.position.y + slideEyeAboveHead;
                    if (!_slideEyeYReady)
                    {
                        _slideEyeY = headEyeY;
                        _slideEyeYReady = true;
                    }
                    _slideEyeY = Mathf.Lerp(_slideEyeY, headEyeY,
                        1f - Mathf.Exp(-slideEyeFollowSpeed * Time.deltaTime));
                    eye.y = Mathf.Lerp(eye.y, _slideEyeY, _slideEyeBlend);
                }
                else
                {
                    _slideEyeYReady = false;
                }

                transform.position = eye;
                return;
            }
            Quaternion orbit = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 shoulderWorld = orbit * Vector3.Lerp(Vector3.zero, new Vector3(aimShoulderOffset.x, 0f, 0f), _aimBlend)
                                  + Vector3.up * (aimShoulderOffset.y * _aimBlend);
            Vector3 targetFocus = target.position + targetOffset + shoulderWorld;
            if (!_hasFocus)
            {
                _smoothedFocus = targetFocus;
                _hasFocus = true;
            }
            _smoothedFocus = Vector3.SmoothDamp(_smoothedFocus, targetFocus, ref _focusVelocity,
                followSmoothTime, Mathf.Infinity, Time.deltaTime);

            float desiredDistance = Mathf.Lerp(distance, aimDistance, _aimBlend);
            Vector3 direction = -(orbit * Vector3.forward);
            float safeDistance = GetSafeDistance(_smoothedFocus, direction, desiredDistance);
            if (safeDistance < _currentDistance)
            {
                // Pull in immediately when a wall blocks the camera to prevent clipping and jitter.
                _currentDistance = safeDistance;
                _distanceVelocity = 0f;
            }
            else
            {
                // Ease back out after clearing an obstacle instead of popping to full distance.
                _currentDistance = Mathf.SmoothDamp(_currentDistance, safeDistance,
                    ref _distanceVelocity, collisionRecoveryTime, Mathf.Infinity, Time.deltaTime);
            }

            transform.position = _smoothedFocus + direction * _currentDistance;
            transform.rotation = orbit;
        }

        /// <summary>
        /// El avatar termina de enlazar los huesos tras el primer ciclo de animación, así que el
        /// hueso de la cabeza se resuelve de forma perezosa la primera vez que hace falta.
        /// </summary>
        private void ResolveHeadBone()
        {
            if (_head != null || _animator == null) return;
            if (_animator.avatar == null) return;
            _head = _animator.GetBoneTransform(HumanBodyBones.Head);
        }

        private float GetSafeDistance(Vector3 focus, Vector3 direction, float maxDistance)
        {
            float safeDistance = maxDistance;
            int hitCount = Physics.SphereCastNonAlloc(focus, collisionRadius, direction,
                _collisionHits, maxDistance, collisionLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                Collider hitCollider = _collisionHits[i].collider;
                if (hitCollider == null || IsPartOfTarget(hitCollider.transform)) continue;

                safeDistance = Mathf.Min(safeDistance,
                    Mathf.Max(0.05f, _collisionHits[i].distance - collisionPadding));
            }

            return safeDistance;
        }

        private bool IsPartOfTarget(Transform candidate)
        {
            return target != null && (candidate == target || candidate.IsChildOf(target));
        }
    }
}
