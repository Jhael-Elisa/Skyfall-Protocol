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

        private IPlayerInputSource _input;
        private PlayerMotor _motor;
        private CharacterController _capsule;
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
        private readonly RaycastHit[] _collisionHits = new RaycastHit[16];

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
            _renderers = target.GetComponentsInChildren<Renderer>(true);
            _previousVisibility = new bool[_renderers.Length];
        }

        private void SetFirstPerson(bool enabled)
        {
            if (_firstPerson == enabled) return;
            _firstPerson = enabled;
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
            _yaw += _input.Look.x * sensitivity;
            _pitch = Mathf.Clamp(_pitch - _input.Look.y * sensitivity,
                _firstPerson ? -85f : minPitch, _firstPerson ? 85f : maxPitch);
            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (_firstPerson)
            {
                transform.position = _capsule != null
                    ? target.TransformPoint(_capsule.center + Vector3.up * (_capsule.height * 0.39f))
                    : target.position + targetOffset;
                return;
            }
            Quaternion orbit = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 targetFocus = target.position + targetOffset;
            if (!_hasFocus)
            {
                _smoothedFocus = targetFocus;
                _hasFocus = true;
            }
            _smoothedFocus = Vector3.SmoothDamp(_smoothedFocus, targetFocus, ref _focusVelocity,
                followSmoothTime, Mathf.Infinity, Time.deltaTime);

            Vector3 direction = -(orbit * Vector3.forward);
            float safeDistance = GetSafeDistance(_smoothedFocus, direction);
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

        private float GetSafeDistance(Vector3 focus, Vector3 direction)
        {
            float safeDistance = distance;
            int hitCount = Physics.SphereCastNonAlloc(focus, collisionRadius, direction,
                _collisionHits, distance, collisionLayers, QueryTriggerInteraction.Ignore);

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
