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

        // LateUpdate para que PlayerMotor ya haya resuelto el input y el salto de este frame.
        private void LateUpdate()
        {
            // Los clips de Mixamo animan también la raíz del modelo con un desplazamiento
            // constante (la exportación deja el nodo Armature desplazado). Si se deja pasar,
            // el Animator mueve el modelo fuera del CharacterController. La raíz visual debe
            // quedarse siempre centrada en el jugador; el desplazamiento real lo aplica PlayerMotor.
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            if (motor == null || _animator == null) return;

            float planarSpeed = motor.PlanarSpeed;
            _animator.SetFloat(MoveSpeed, motor.NormalizedMoveSpeed, 0.1f, Time.deltaTime);
            _animator.SetBool(Sprinting, motor.IsSprinting);

            // Cada estado tiene su propia velocidad de reproducción: caminar y correr no comparten
            // un único parámetro, así cada clip conserva su cadencia natural.
            _animator.SetFloat(WalkPlayback, Mathf.Clamp(planarSpeed / walkNaturalSpeed, MinPlayback, MaxPlayback));
            _animator.SetFloat(RunPlayback, Mathf.Clamp(planarSpeed / runNaturalSpeed, MinPlayback, MaxPlayback));
            _animator.SetBool(Grounded, motor.IsGrounded);

            if (motor.JumpTriggered) _animator.SetTrigger(Jump);
            if (motor.DiveTriggered) _animator.SetTrigger(Dive);
        }

        public void Configure(PlayerMotor playerMotor) => motor = playerMotor;
    }
}
