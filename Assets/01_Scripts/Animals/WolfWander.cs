using UnityEngine;

namespace Skyfall.Animals
{
    /// <summary>
    /// Paseo autónomo del lobo: alterna reposo, paso, trote y galope, come del suelo,
    /// salta y da media vuelta al alcanzar el límite del cercado.
    /// La velocidad de desplazamiento coincide con la zancada de cada clip para que no patinen.
    /// </summary>
    public sealed class WolfWander : MonoBehaviour
    {
        private enum State
        {
            Idle,
            Walk,
            Trot,
            Gallop,
            Eat,
            Jump,
            Turn,
            Dead
        }

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int EatId = Animator.StringToHash("Eat");
        private static readonly int JumpId = Animator.StringToHash("Jump");
        private static readonly int TurnId = Animator.StringToHash("Turn");
        private static readonly int DieId = Animator.StringToHash("Die");

        [Header("Velocidades (deben cuadrar con la zancada de cada clip)")]
        [SerializeField] private float walkSpeed = 0.68f;
        [SerializeField] private float trotSpeed = 1.419f;
        [SerializeField] private float gallopSpeed = 3.188f;

        [Tooltip("Distancia máxima a la que se aleja del punto inicial antes de dar media vuelta.")]
        [SerializeField] private float leashRadius = 24f;

        [Header("Duración de cada rutina (segundos)")]
        [SerializeField] private Vector2 idleDuration = new Vector2(1.5f, 3.5f);
        [SerializeField] private Vector2 walkDuration = new Vector2(3f, 6f);
        [SerializeField] private Vector2 trotDuration = new Vector2(3f, 6f);
        [SerializeField] private Vector2 gallopDuration = new Vector2(1.2f, 2.5f);
        [SerializeField] private Vector2 eatDuration = new Vector2(3f, 5f);

        [Header("Probabilidades al salir del reposo")]
        [Range(0f, 1f)] [SerializeField] private float eatChance = 0.15f;
        [Range(0f, 1f)] [SerializeField] private float jumpChance = 0.08f;
        [Range(0f, 1f)] [SerializeField] private float gallopChance = 0.35f;

        [Header("Media vuelta")]
        [Tooltip("Duración del clip Turn; el animal gira 180° en ese tiempo.")]
        [SerializeField] private float turnDuration = 1.333f;

        [Tooltip("Tiempo que tarda la marcha en entrar y salir; evita el salto brusco entre clips.")]
        [SerializeField] private float speedSmoothTime = 0.3f;

        [Header("Terreno")]
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private float groundProbe = 30f;
        [SerializeField] private float groundOffset;

        private Animator animator;
        private Vector3 home;
        private State state;
        private float stateTimer;
        private float currentSpeed;
        private float smoothSpeed;
        private float turnRemaining;
        private float turnRate;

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
            // Un parón largo del editor no debe hacer que el animal recorra metros de golpe;
            // el límite es amplio para que a pocos FPS la marcha no se ralentice respecto al clip.
            float deltaTime = Mathf.Min(Time.deltaTime, 0.25f);
            if (state == State.Dead)
            {
                if (animator != null) animator.SetFloat(SpeedId, 0f);
                return;
            }

            stateTimer -= deltaTime;

            // Rampa suave: la velocidad real y el parámetro del blend tree avanzan juntos,
            // así la marcha entra y sale sin tirones y las patas no patinan.
            float rate = Mathf.Max(1f, gallopSpeed) / Mathf.Max(0.01f, speedSmoothTime);
            smoothSpeed = Mathf.MoveTowards(smoothSpeed, currentSpeed, rate * deltaTime);
            if (animator != null) animator.SetFloat(SpeedId, smoothSpeed);

            switch (state)
            {
                case State.Idle:
                    currentSpeed = 0f;
                    if (stateTimer <= 0f) ChooseNext();
                    break;

                case State.Walk:
                    Advance(walkSpeed, deltaTime);
                    break;

                case State.Trot:
                    Advance(trotSpeed, deltaTime);
                    break;

                case State.Gallop:
                    Advance(gallopSpeed, deltaTime);
                    break;

                case State.Jump:
                    // El salto desplaza algo hacia delante.
                    Advance(walkSpeed * 1.6f, deltaTime);
                    if (stateTimer <= 0f) EnterIdle();
                    break;

                case State.Eat:
                    currentSpeed = 0f;
                    if (stateTimer <= 0f) EnterIdle();
                    break;

                case State.Turn:
                    currentSpeed = 0f;
                    Rotate(deltaTime);
                    if (stateTimer <= 0f) EnterIdle();
                    break;
            }
        }

        private void Advance(float speed, float deltaTime)
        {
            currentSpeed = speed;
            transform.position += transform.forward * (smoothSpeed * deltaTime);
            SnapToGround();

            Vector3 flat = transform.position - home;
            flat.y = 0f;
            if (flat.magnitude >= leashRadius)
            {
                EnterTurn();
                return;
            }

            if (stateTimer <= 0f) EnterIdle();
        }

        private void Rotate(float deltaTime)
        {
            if (turnRemaining <= 0f) return;
            float step = Mathf.Min(turnRate * deltaTime, turnRemaining);
            transform.Rotate(0f, step, 0f, Space.World);
            turnRemaining -= step;
        }

        private void ChooseNext()
        {
            float roll = Random.value;
            if (roll < eatChance)
            {
                EnterEat();
                return;
            }
            if (roll < eatChance + jumpChance)
            {
                EnterJump();
                return;
            }

            float motion = Random.value;
            if (motion < gallopChance)
                EnterGallop();
            else if (motion < gallopChance + 0.35f)
                EnterTrot();
            else
                EnterWalk();
        }

        private void EnterIdle()
        {
            state = State.Idle;
            currentSpeed = 0f;
            stateTimer = Random.Range(idleDuration.x, idleDuration.y);
        }

        private void EnterWalk()
        {
            state = State.Walk;
            stateTimer = Random.Range(walkDuration.x, walkDuration.y);
        }

        private void EnterTrot()
        {
            state = State.Trot;
            stateTimer = Random.Range(trotDuration.x, trotDuration.y);
        }

        private void EnterGallop()
        {
            state = State.Gallop;
            stateTimer = Random.Range(gallopDuration.x, gallopDuration.y);
        }

        private void EnterEat()
        {
            state = State.Eat;
            currentSpeed = 0f;
            stateTimer = Random.Range(eatDuration.x, eatDuration.y);
            if (animator != null) animator.SetTrigger(EatId);
        }

        private void EnterJump()
        {
            state = State.Jump;
            stateTimer = 1.0f;
            if (animator != null) animator.SetTrigger(JumpId);
        }

        private void EnterTurn()
        {
            state = State.Turn;
            currentSpeed = 0f;
            stateTimer = turnDuration;
            turnRemaining = 180f;
            turnRate = turnRemaining / Mathf.Max(0.01f, turnDuration);
            if (animator != null) animator.SetTrigger(TurnId);
        }

        /// <summary>Mata al lobo (para futuras mecánicas de combate).</summary>
        public void Die()
        {
            if (state == State.Dead) return;
            state = State.Dead;
            currentSpeed = 0f;
            if (animator != null)
            {
                animator.SetFloat(SpeedId, 0f);
                animator.SetTrigger(DieId);
            }
        }

        private void SnapToGround()
        {
            // Se queda con el impacto más bajo: así los troncos y arbustos que sobresalen
            // por encima del terreno no levantan al lobo del suelo.
            Vector3 origin = new Vector3(transform.position.x, transform.position.y + groundProbe, transform.position.z);
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, groundProbe * 2f, groundMask, QueryTriggerInteraction.Ignore);
            if (hits.Length == 0) return;

            float lowest = float.MaxValue;
            foreach (RaycastHit h in hits)
                if (h.point.y < lowest) lowest = h.point.y;

            transform.position = new Vector3(transform.position.x, lowest + groundOffset, transform.position.z);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.9f, 0.6f, 0.4f, 0.5f);
            Gizmos.DrawWireSphere(Application.isPlaying ? home : transform.position, leashRadius);
        }
    }
}
