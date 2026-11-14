using UnityEngine;

namespace Skyfall.Animals
{
    /// <summary>
    /// Paseo autónomo para el jabalí: alterna ratos quieto con tramos cortos de caminar
    /// dentro de un radio alrededor de su posición inicial. La velocidad de desplazamiento
    /// coincide con la zancada de la animación para que las pezuñas no patinen.
    /// </summary>
    public sealed class BoarWander : MonoBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");

        [Header("Movimiento")]
        [Tooltip("Velocidad real de desplazamiento. Debe coincidir con la zancada del clip Walk.")]
        [SerializeField] private float walkSpeed = 0.44f;

        [Tooltip("Giro máximo en grados por segundo.")]
        [SerializeField] private float turnSpeed = 80f;

        [Tooltip("Radio, alrededor del punto inicial, por el que deambula el animal.")]
        [SerializeField] private float wanderRadius = 14f;

        [Header("Rutina")]
        [SerializeField] private float idleDurationMin = 4f;
        [SerializeField] private float idleDurationMax = 11f;
        [SerializeField] private float walkDurationMin = 3f;
        [SerializeField] private float walkDurationMax = 8f;

        [Tooltip("Distancia a la que se considera alcanzado el destino.")]
        [SerializeField] private float arriveDistance = 1.5f;

        [Header("Terreno")]
        [Tooltip("Capas sobre las que se apoya el animal.")]
        [SerializeField] private LayerMask groundMask = ~0;

        [Tooltip("Altura desde la que se lanza el rayo de suelo.")]
        [SerializeField] private float groundProbe = 30f;

        [Tooltip("Desplazamiento vertical fino sobre la superficie.")]
        [SerializeField] private float groundOffset;

        private Animator animator;
        private Vector3 home;
        private Vector3 targetPoint;
        private float stateTimer;
        private bool walking;
        private float currentSpeed;

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>(true);
            home = transform.position;
        }

        private void Start()
        {
            SnapToGround();
            EnterIdle();
        }

        private void Update()
        {
            // Se limita el paso temporal para que un parón del editor (o un tirón) no
            // haga que el animal recorra metros de golpe.
            float deltaTime = Mathf.Min(Time.deltaTime, 0.05f);
            stateTimer -= deltaTime;

            if (walking)
                TickWalk(deltaTime);
            else
                TickIdle();

            if (animator != null)
                animator.SetFloat(SpeedId, currentSpeed);
        }

        private void TickIdle()
        {
            currentSpeed = 0f;

            if (stateTimer <= 0f)
                EnterWalk();
        }

        private void TickWalk(float deltaTime)
        {
            Vector3 toTarget = targetPoint - transform.position;
            toTarget.y = 0f;

            if (toTarget.sqrMagnitude <= arriveDistance * arriveDistance || stateTimer <= 0f)
            {
                EnterIdle();
                return;
            }

            Quaternion desired = Quaternion.LookRotation(toTarget, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, turnSpeed * deltaTime);

            float alignment = Mathf.Clamp01(Vector3.Dot(transform.forward, toTarget.normalized));
            currentSpeed = walkSpeed * Mathf.SmoothStep(0f, 1f, alignment);

            transform.position += transform.forward * (currentSpeed * deltaTime);
            SnapToGround();
        }

        private void EnterIdle()
        {
            walking = false;
            currentSpeed = 0f;
            stateTimer = Random.Range(idleDurationMin, idleDurationMax);
        }

        private void EnterWalk()
        {
            walking = true;
            stateTimer = Random.Range(walkDurationMin, walkDurationMax);

            Vector2 offset = Random.insideUnitCircle * wanderRadius;
            targetPoint = home + new Vector3(offset.x, 0f, offset.y);

            if (TrySampleGround(targetPoint, out float groundY))
                targetPoint.y = groundY;
        }

        private void SnapToGround()
        {
            if (TrySampleGround(transform.position, out float groundY))
                transform.position = new Vector3(transform.position.x, groundY + groundOffset, transform.position.z);
        }

        private bool TrySampleGround(Vector3 position, out float groundY)
        {
            Vector3 origin = new Vector3(position.x, position.y + groundProbe, position.z);
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, groundProbe * 2f, groundMask, QueryTriggerInteraction.Ignore))
            {
                groundY = hit.point.y;
                return true;
            }

            groundY = position.y;
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.5f, 0.9f, 0.4f, 0.5f);
            Gizmos.DrawWireSphere(Application.isPlaying ? home : transform.position, wanderRadius);
        }
    }
}
