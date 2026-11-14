using Skyfall.Player.Movement;
using UnityEngine;

namespace Skyfall.Player.Animation
{
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerAnimationDriver : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;

        [Header("Velocidad natural de cada clip (m/s)")]
        [Tooltip("Metros reales que avanza el clip de caminar en un ciclo completo. Sirve para que el pie no deslice.")]
        [SerializeField, Min(0.1f)] private float walkNaturalSpeed = 1.53f;
        [Tooltip("Metros reales que avanza el clip de correr en un ciclo completo.")]
        [SerializeField, Min(0.1f)] private float runNaturalSpeed = 5.54f;

        private const float MinPlayback = 0.55f;
        private const float MaxPlayback = 1.6f;

        private Animator _animator;
        private static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");
        private static readonly int WalkPlayback = Animator.StringToHash("WalkPlayback");
        private static readonly int RunPlayback = Animator.StringToHash("RunPlayback");

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (motor == null) motor = GetComponentInParent<PlayerMotor>();
        }

        private void Update()
        {
            if (motor == null || _animator == null) return;

            float planarSpeed = motor.PlanarSpeed;
            _animator.SetFloat(MoveSpeed, motor.NormalizedMoveSpeed, 0.1f, Time.deltaTime);

            // Speed matching: la animación avanza tantos metros por segundo como el personaje se mueve,
            // así el pie apoyado se queda quieto en el suelo (sin patinar).
            _animator.SetFloat(WalkPlayback, Mathf.Clamp(planarSpeed / walkNaturalSpeed, MinPlayback, MaxPlayback));
            _animator.SetFloat(RunPlayback, Mathf.Clamp(planarSpeed / runNaturalSpeed, MinPlayback, MaxPlayback));
        }

        public void Configure(PlayerMotor playerMotor) => motor = playerMotor;
    }
}
