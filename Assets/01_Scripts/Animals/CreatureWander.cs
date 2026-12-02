using UnityEngine;

namespace Skyfall.Animals
{
    /// <summary>
    /// IA de paseo simple, basada en la del tutorial: el animal espera, elige una dirección al
    /// azar entre adelante, izquierda, derecha y atrás, camina durante un tiempo aleatorio y se
    /// detiene de nuevo. Incorpora lo que al script original le faltaba: se pega al terreno, gira
    /// con suavidad, no camina hacia un precipicio y no se aleja de su zona de paseo.
    ///
    /// Puede controlar tres tipos de Animator:
    /// <list type="bullet">
    /// <item><see cref="AnimationMode.BoolParameter"/>: un bool (p. ej. "isRunning").</item>
    /// <item><see cref="AnimationMode.SpeedParameter"/>: un float con la velocidad (p. ej. "Speed").</item>
    /// <item><see cref="AnimationMode.Ithappy"/>: los floats "Vert" y "State" del pack Animals FREE.</item>
    /// </list>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CreatureWander : MonoBehaviour
    {
        public enum AnimationMode
        {
            BoolParameter,
            SpeedParameter,
            Ithappy
        }

        private enum State
        {
            Waiting,
            Walking
        }

        [Header("Movimiento")]
        [Tooltip("Velocidad de caminata. Debe aproximarse a la zancada del clip para que no patine.")]
        [SerializeField, Min(0f)] private float walkSpeed = 0.85f;
        [Tooltip("Grados por segundo al girar hacia la nueva dirección.")]
        [SerializeField, Min(1f)] private float turnSpeed = 110f;
        [Tooltip("Tiempo que tarda la velocidad en entrar y salir; suaviza el arranque y la parada.")]
        [SerializeField, Min(0.01f)] private float speedSmoothTime = 0.3f;

        [Header("Rutina (segundos)")]
        [SerializeField] private Vector2 waitDuration = new Vector2(1.5f, 4.5f);
        [SerializeField] private Vector2 walkDuration = new Vector2(2.5f, 6f);

        [Header("Zona de paseo")]
        [Tooltip("Radio alrededor del punto inicial dentro del cual el animal deambula.")]
        [SerializeField, Min(1f)] private float leashRadius = 12f;
        [Tooltip("Fracción del radio a partir de la cual las nuevas direcciones apuntan a casa.")]
        [Range(0.1f, 1f)] [SerializeField] private float returnHomeAt = 0.6f;

        [Header("Animación")]
        [SerializeField] private AnimationMode animationMode = AnimationMode.BoolParameter;
        [SerializeField] private string movingParameter = "isRunning";
        [SerializeField] private string speedParameter = "Speed";
        [SerializeField] private string ithappyVerticalParameter = "Vert";
        [SerializeField] private string ithappyStateParameter = "State";

        [Header("Terreno")]
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private float groundProbe = 30f;
        [SerializeField] private float groundOffset;
        [Tooltip("Desnivel máximo (metros) que acepta delante para seguir caminando.")]
        [SerializeField, Min(0.1f)] private float maxStepDown = 1.5f;
        [Tooltip("Desnivel máximo (metros) que puede subir de golpe; evita escalar paredes.")]
        [SerializeField, Min(0.1f)] private float maxStepUp = 1f;

        private Animator animator;
        private Vector3 home;
        private State state;
        private float stateTimer;
        private float targetYaw;
        private float smoothSpeed;
        private float retryTimer;
        private int movingHash;
        private int speedHash;
        private int verticalHash;
        private int ithappyStateHash;

        /// <summary>El animal está caminando en este momento.</summary>
        public bool IsWalking => state == State.Walking;

        /// <summary>Ajusta los valores base desde código (colocación desde el editor).</summary>
        public void Configure(AnimationMode mode, float speed, float leash)
        {
            animationMode = mode;
            walkSpeed = speed;
            leashRadius = leash;
        }

        /// <summary>Segundos que quedan en la rutina actual (útil para depurar, como en el tutorial).</summary>
        public float WalkCounter => state == State.Walking ? stateTimer : 0f;
        public float WaitCounter => state == State.Waiting ? stateTimer : 0f;

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>(true);
            movingHash = Animator.StringToHash(movingParameter);
            speedHash = Animator.StringToHash(speedParameter);
            verticalHash = Animator.StringToHash(ithappyVerticalParameter);
            ithappyStateHash = Animator.StringToHash(ithappyStateParameter);
        }

        private void Start()
        {
            SnapToGround();
            home = transform.position;
            EnterWait();
        }

        private void Update()
        {
            // Un parón largo del editor no debe teletransportar al animal varios metros.
            float deltaTime = Mathf.Min(Time.deltaTime, 0.25f);
            if (deltaTime <= 0f) return;

            float targetSpeed = state == State.Walking ? walkSpeed : 0f;
            float acceleration = walkSpeed / Mathf.Max(0.01f, speedSmoothTime);
            smoothSpeed = Mathf.MoveTowards(smoothSpeed, targetSpeed, acceleration * deltaTime);
            ApplyAnimation();

            if (state == State.Waiting)
            {
                stateTimer -= deltaTime;
                if (stateTimer <= 0f) EnterWalk();
                return;
            }

            stateTimer -= deltaTime;

            // Si se ha alejado de su zona, vuelve a casa andando: no se detiene en el borde
            // (eso lo dejaba clavado justo en el límite, sin poder dar ni un paso).
            if (IsOutsideLeash()) targetYaw = YawTowards(home);

            // Gira suavemente hacia el rumbo elegido; si va muy de lado, avanza más despacio.
            float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, targetYaw, turnSpeed * deltaTime);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            float alignment = Mathf.Clamp01(Vector3.Dot(transform.forward,
                Quaternion.Euler(0f, targetYaw, 0f) * Vector3.forward));
            float speed = smoothSpeed * Mathf.Lerp(0.35f, 1f, alignment);

            if (!HasGroundAhead())
            {
                // Sin suelo, un escalón grande o una pared: gira a otro lado. Se espera un poco
                // entre intentos para que el giro se vea como un animal que cambia de idea y no
                // como una peonza girando sin parar.
                retryTimer -= deltaTime;
                if (retryTimer <= 0f)
                {
                    // Elige otro rumbo (cerca del límite de la zona, apunta a casa) en lugar de
                    // girar siempre en el mismo sentido.
                    targetYaw = ChooseYaw();
                    retryTimer = 0.7f;
                }

                return;
            }

            transform.position += transform.forward * (speed * deltaTime);
            SnapToGround();

            if (stateTimer <= 0f) EnterWait();
        }

        private void EnterWait()
        {
            state = State.Waiting;
            stateTimer = Random.Range(waitDuration.x, waitDuration.y);
            ApplyAnimation();
        }

        private void EnterWalk()
        {
            state = State.Walking;
            stateTimer = Random.Range(walkDuration.x, walkDuration.y);
            retryTimer = 0f;
            targetYaw = ChooseYaw();
            ApplyAnimation();
        }

        /// <summary>
        /// Elige una de las cuatro direcciones del tutorial (recto, izquierda, derecha, atrás)
        /// relativa al rumbo actual. Cerca del límite de la zona apunta de vuelta a casa.
        /// </summary>
        private float ChooseYaw()
        {
            Vector3 flat = transform.position - home;
            flat.y = 0f;
            if (flat.magnitude > leashRadius * returnHomeAt)
            {
                float jitter = Random.Range(-35f, 35f);
                return YawTowards(home) + jitter;
            }

            float[] offsets = { 0f, 90f, -90f, 180f };
            return transform.eulerAngles.y + offsets[Random.Range(0, offsets.Length)];
        }

        private void ApplyAnimation()
        {
            if (animator == null) return;

            switch (animationMode)
            {
                case AnimationMode.SpeedParameter:
                    animator.SetFloat(speedHash, smoothSpeed);
                    break;

                case AnimationMode.Ithappy:
                    animator.SetFloat(verticalHash,
                        Mathf.Clamp01(smoothSpeed / Mathf.Max(0.01f, walkSpeed)));
                    // 0 = caminar, 1 = correr en el blend tree del pack.
                    animator.SetFloat(ithappyStateHash, 0f);
                    break;

                default:
                    animator.SetBool(movingHash, state == State.Walking);
                    break;
            }
        }

        private void SnapToGround()
        {
            if (!TryGetGround(transform.position, out RaycastHit hit)) return;
            transform.position = new Vector3(transform.position.x, hit.point.y + groundOffset,
                transform.position.z);
        }

        /// <summary>
        /// Comprueba que delante hay suelo y que el desnivel es transitable. Se compara la altura
        /// real del impacto, no la normal del terreno: las normales de la malla de terreno dan
        /// pendientes falsas y dejaban a los animales clavados en cuestas suaves.
        /// </summary>
        private bool HasGroundAhead()
        {
            Vector3 ahead = transform.position + transform.forward * 0.6f;
            if (!TryGetGround(ahead, out RaycastHit hit)) return false;

            float step = hit.point.y - transform.position.y;
            return step <= maxStepUp && step >= -maxStepDown;
        }

        /// <summary>
        /// Se queda con el impacto más bajo: así troncos, rocas o arbustos que sobresalen del
        /// terreno no levantan al animal del suelo.
        /// </summary>
        private bool TryGetGround(Vector3 position, out RaycastHit ground)
        {
            Vector3 origin = position + Vector3.up * groundProbe;
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, groundProbe * 2f,
                groundMask, QueryTriggerInteraction.Ignore);

            ground = default;
            if (hits.Length == 0) return false;

            float lowest = float.MaxValue;
            foreach (RaycastHit hit in hits)
            {
                if (hit.point.y >= lowest) continue;
                lowest = hit.point.y;
                ground = hit;
            }

            return true;
        }

        private bool IsOutsideLeash()
        {
            Vector3 flat = transform.position - home;
            flat.y = 0f;
            return flat.magnitude > leashRadius;
        }

        private float YawTowards(Vector3 target)
        {
            Vector3 direction = target - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return transform.eulerAngles.y;
            return Quaternion.LookRotation(direction).eulerAngles.y;
        }

        private void OnValidate()
        {
            walkSpeed = Mathf.Max(0f, walkSpeed);
            groundProbe = Mathf.Max(1f, groundProbe);
            if (waitDuration.y < waitDuration.x) waitDuration.y = waitDuration.x;
            if (walkDuration.y < walkDuration.x) walkDuration.y = walkDuration.x;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.4f);
            Gizmos.DrawWireSphere(Application.isPlaying ? home : transform.position, leashRadius);
        }
    }
}
