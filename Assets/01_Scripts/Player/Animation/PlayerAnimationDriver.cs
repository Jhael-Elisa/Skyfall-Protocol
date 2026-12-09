using Skyfall.Player.CameraRig;
using Skyfall.Player.Input;
using Skyfall.Player.Movement;
using UnityEngine;

namespace Skyfall.Player.Animation
{
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerAnimationDriver : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;

        [Header("Velocidad natural de cada clip (m/s)")]
        [Tooltip("Metros reales que avanza el clip de caminar en un ciclo completo.")]
        [SerializeField, Min(0.1f)] private float walkNaturalSpeed = 1.45f;
        [Tooltip("Velocidad a la que el clip de Running se reproduce a 1x.")]
        [SerializeField, Min(0.1f)] private float runNaturalSpeed = 5.0f;
        [SerializeField, Min(0.1f)] private float slideNaturalDuration = 0.95f;

        [Header("Inclinación dinámica al girar (Banking)")]
        [SerializeField, Range(0f, 14f)] private float maxTurnBankDegrees = 6.5f;
        [SerializeField, Min(1f)] private float bankSmoothSpeed = 9f;

        private const float MinPlayback = 0.62f;
        private const float MaxPlayback = 1.55f;

        private Animator _animator;
        private IPlayerInputSource _input;
        private ThirdPersonCameraRig _cameraRig;

        private bool _hasMoveX;
        private bool _hasMoveY;
        private bool _hasVerticalSpeed;
        private bool _hasAiming;
        private bool _hasSliding;
        private bool _hasDiving;
        private bool _hasSlidePlayback;
        private bool _hasUpperBodyLayer;
        private bool _shooterPackBlend;

        private float _previousYaw;
        private float _currentBankAngle;
        private float _upperBodyWeight;
        private Quaternion _baseLocalRotation;
        private bool _poseInitialized;

        private static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");
        private static readonly int MoveX = Animator.StringToHash("MoveX");
        private static readonly int MoveY = Animator.StringToHash("MoveY");
        private static readonly int VerticalSpeed = Animator.StringToHash("VerticalSpeed");
        private static readonly int Sprinting = Animator.StringToHash("Sprinting");
        private static readonly int Aiming = Animator.StringToHash("Aiming");
        private static readonly int WalkPlayback = Animator.StringToHash("WalkPlayback");
        private static readonly int RunPlayback = Animator.StringToHash("RunPlayback");
        private static readonly int Jump = Animator.StringToHash("Jump");
        private static readonly int Grounded = Animator.StringToHash("Grounded");
        private static readonly int Dive = Animator.StringToHash("Dive");
        private static readonly int Sliding = Animator.StringToHash("Sliding");
        private static readonly int Diving = Animator.StringToHash("Diving");
        private static readonly int SlidePlayback = Animator.StringToHash("SlidePlayback");

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (motor == null) motor = GetComponentInParent<PlayerMotor>();
            if (motor != null) _input = motor.GetComponent<IPlayerInputSource>();
            _baseLocalRotation = transform.localRotation;
            CacheAnimatorParameters();
        }

        private void Start()
        {
            if (motor != null) _previousYaw = motor.transform.eulerAngles.y;
            if (Camera.main != null) _cameraRig = Camera.main.GetComponent<ThirdPersonCameraRig>();
            _poseInitialized = true;
        }

        private void CacheAnimatorParameters()
        {
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            _hasMoveX = HasParameter(MoveX, AnimatorControllerParameterType.Float);
            _hasMoveY = HasParameter(MoveY, AnimatorControllerParameterType.Float);
            _hasVerticalSpeed = HasParameter(VerticalSpeed, AnimatorControllerParameterType.Float);
            _hasAiming = HasParameter(Aiming, AnimatorControllerParameterType.Bool);
            _hasSliding = HasParameter(Sliding, AnimatorControllerParameterType.Bool);
            _hasDiving = HasParameter(Diving, AnimatorControllerParameterType.Bool);
            _hasSlidePlayback = HasParameter(SlidePlayback, AnimatorControllerParameterType.Float);
            _hasUpperBodyLayer = _animator.layerCount > 1;
            _shooterPackBlend = _animator.runtimeAnimatorController.name == "ShooterPack_Tutorial";
        }

        private bool HasParameter(int hash, AnimatorControllerParameterType type)
        {
            foreach (AnimatorControllerParameter param in _animator.parameters)
            {
                if (param.nameHash == hash && param.type == type)
                    return true;
            }
            return false;
        }

        // PlayerMotor has already consumed input and updated movement by LateUpdate.
        private void LateUpdate()
        {
            if (motor == null || _animator == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_input == null) _input = motor.GetComponent<IPlayerInputSource>();
            if (_cameraRig == null && Camera.main != null) _cameraRig = Camera.main.GetComponent<ThirdPersonCameraRig>();

            float planarSpeed = motor.PlanarSpeed;
            Vector3 localVel = motor.LocalMoveVelocity;
            if (_shooterPackBlend && planarSpeed > 0.001f)
            {
                Vector3 localMeters = motor.transform.InverseTransformDirection(motor.PlanarVelocity);
                float walk = Mathf.Max(0.1f, motor.WalkSpeed);
                float run = Mathf.Max(walk + 0.1f, motor.RunSpeed);
                float blendMagnitude = planarSpeed <= walk
                    ? planarSpeed / walk
                    : 1f + (planarSpeed - walk) / (run - walk);
                localVel = localMeters.normalized * Mathf.Clamp(blendMagnitude, 0f, 2f);
            }
            bool isAiming = (_input != null && _input.AimHeld) || motor.FaceViewDirection || motor.ForceFaceViewDirection;

            _animator.SetFloat(MoveSpeed, motor.NormalizedMoveSpeed, 0.08f, dt);
            _animator.SetBool(Sprinting, motor.IsSprinting);
            _animator.SetFloat(WalkPlayback, Mathf.Clamp(planarSpeed / walkNaturalSpeed, MinPlayback, MaxPlayback));
            _animator.SetFloat(RunPlayback, Mathf.Clamp(planarSpeed / runNaturalSpeed, MinPlayback, MaxPlayback));
            _animator.SetBool(Grounded, motor.IsGrounded);

            if (_hasMoveX) _animator.SetFloat(MoveX, localVel.x, 0.085f, dt);
            if (_hasMoveY) _animator.SetFloat(MoveY, localVel.z, 0.085f, dt);
            if (_hasVerticalSpeed) _animator.SetFloat(VerticalSpeed, motor.VerticalSpeed, 0.06f, dt);
            if (_hasAiming) _animator.SetBool(Aiming, isAiming);
            if (_hasSliding) _animator.SetBool(Sliding, motor.IsSliding);
            if (_hasDiving) _animator.SetBool(Diving, motor.IsDiving);
            if (_hasSlidePlayback) _animator.SetFloat(SlidePlayback, slideNaturalDuration / Mathf.Max(0.1f, motor.SlideDuration));

            if (motor.JumpTriggered) _animator.SetTrigger(Jump);
            if (motor.DiveTriggered) _animator.SetTrigger(Dive);

            // Mezcla suave de la capa superior (disparo/apuntado) sin congelar las piernas ni interrumpir el slide
            if (_hasUpperBodyLayer)
            {
                bool firing = _animator.GetCurrentAnimatorStateInfo(1).IsName("Fire Rifle");
                bool fullBodyMotion = motor.IsSprinting || motor.IsSliding || !motor.IsGrounded;
                float targetUpper = fullBodyMotion ? (firing ? 0.65f : 0f)
                    : (isAiming || firing ? 1f : 0.35f);
                _upperBodyWeight = Mathf.Lerp(_upperBodyWeight, targetUpper, 1f - Mathf.Exp(-12f * dt));
                _animator.SetLayerWeight(1, _upperBodyWeight);
            }

            ApplyTurnBanking(dt, isAiming);
        }

        private void ApplyTurnBanking(float dt, bool isAiming)
        {
            if (transform == motor.transform) return;

            float currentYaw = motor.transform.eulerAngles.y;
            if (!_poseInitialized)
            {
                _previousYaw = currentYaw;
                _poseInitialized = true;
            }

            float yawSpeed = Mathf.DeltaAngle(_previousYaw, currentYaw) / Mathf.Max(0.001f, dt);
            _previousYaw = currentYaw;

            float targetBank = 0f;
            if (motor.IsGrounded && !motor.IsSliding && !isAiming && motor.NormalizedMoveSpeed > 0.25f)
            {
                float normalizedYaw = Mathf.Clamp(yawSpeed / 260f, -1f, 1f);
                targetBank = -normalizedYaw * maxTurnBankDegrees * motor.NormalizedMoveSpeed;
            }

            _currentBankAngle = Mathf.Lerp(_currentBankAngle, targetBank, 1f - Mathf.Exp(-bankSmoothSpeed * dt));
            transform.localRotation = _baseLocalRotation * Quaternion.Euler(0f, 0f, _currentBankAngle);
        }

        public void Configure(PlayerMotor playerMotor)
        {
            motor = playerMotor;
            if (motor != null) _input = motor.GetComponent<IPlayerInputSource>();
            CacheAnimatorParameters();
        }
    }
}
