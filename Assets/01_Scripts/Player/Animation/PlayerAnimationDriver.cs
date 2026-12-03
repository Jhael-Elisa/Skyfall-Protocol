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
        [SerializeField, Min(0.1f)] private float walkNaturalSpeed = 1.34f;
        [Tooltip("Velocidad a la que el clip de Running se reproduce a 1x.")]
        [SerializeField, Min(0.1f)] private float runNaturalSpeed = 5.2f;
        [SerializeField, Min(0.1f)] private float slideNaturalDuration = 0.95f;

        private const float MinPlayback = 0.55f;
        private const float MaxPlayback = 1.6f;

        private Animator _animator;

        private static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");
        private static readonly int Sprinting = Animator.StringToHash("Sprinting");
        private static readonly int WalkPlayback = Animator.StringToHash("WalkPlayback");
        private static readonly int RunPlayback = Animator.StringToHash("RunPlayback");
        private static readonly int Jump = Animator.StringToHash("Jump");
        private static readonly int Grounded = Animator.StringToHash("Grounded");
        private static readonly int Dive = Animator.StringToHash("Dive");

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (motor == null) motor = GetComponentInParent<PlayerMotor>();
        }

        // PlayerMotor has already consumed input and updated movement by LateUpdate.
        private void LateUpdate()
        {
            // Never reset or offset the Transform that PlayerMotor moves through the world.
            if (motor == null || _animator == null) return;

            float planarSpeed = motor.PlanarSpeed;
            _animator.SetFloat(MoveSpeed, motor.NormalizedMoveSpeed, 0.1f, Time.deltaTime);
            _animator.SetBool(Sprinting, motor.IsSprinting);
            _animator.SetFloat(WalkPlayback, Mathf.Clamp(planarSpeed / walkNaturalSpeed, MinPlayback, MaxPlayback));
            _animator.SetFloat(RunPlayback, Mathf.Clamp(planarSpeed / runNaturalSpeed, MinPlayback, MaxPlayback));
            _animator.SetBool(Grounded, motor.IsGrounded);
            _animator.SetBool("Sliding", motor.IsSliding);
            _animator.SetBool("Diving", motor.IsDiving);

            if (motor.JumpTriggered) _animator.SetTrigger(Jump);
            if (motor.DiveTriggered) _animator.SetTrigger(Dive);
            _animator.SetFloat("SlidePlayback", slideNaturalDuration / Mathf.Max(0.1f, motor.SlideDuration));
        }

        public void Configure(PlayerMotor playerMotor) => motor = playerMotor;
    }
}
