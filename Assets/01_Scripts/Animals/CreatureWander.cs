using UnityEngine;

namespace Skyfall.Animals
{
    /// <summary>
    /// IA de paseo simple, basada en la del tutorial: el animal espera, elige una dirección al
    /// azar entre adelante, izquierda, derecha y atrás, camina durante un tiempo aleatorio y se
    /// detiene de nuevo. Incorpora lo que al script original le faltaba: se pega al terreno, gira
    /// con suavidad, no camina hacia un precipicio, solo se mueve por piso llano y no se aleja de
    /// su zona de paseo. Además se duerme cuando el jugador está lejos y no lo ve, para que decenas
    /// de animales repartidos por el mundo no consuman CPU.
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
        [Tooltip("Centro de la zona de paseo. Si está vacío, se usa la posición inicial del animal.")]
        [SerializeField] private Transform homeAnchor;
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
        [SerializeField, Min(0.1f)] private float maxStepUp = 0.35f;
        [Tooltip("Pendiente máxima (grados) del terreno por el que se mueve. Solo piso llano.")]
        [SerializeField, Range(1f, 45f)] private float maxSlope = 9f;
        [Tooltip("Distancia a la que comprueba que el suelo sigue siendo llano antes de avanzar.")]
        [SerializeField, Min(1f)] private float flatLookAhead = 2.5f;

        [Header("Rendimiento")]
        [Tooltip("Si está activo, el animal se congela cuando el jugador está lejos y no lo ve.")]
        [SerializeField] private bool sleepWhenUnseen = true;
        [Tooltip("Distancia a la que el animal se activa aunque el jugador no lo vea.")]
        [SerializeField, Min(5f)] private float detectionRadius = 45f;
        [Tooltip("Distancia máxima a la que se activa por estar dentro de la cámara.")]
        [SerializeField, Min(10f)] private float visibleDistance = 90f;
        [Tooltip("Cada cuántos segundos revisa si debe dormir o despertar.")]
        [SerializeField, Min(0.1f)] private float activationCheckInterval = 0.5f;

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

        private Camera playerCamera;
        private AnimatorCullingMode awakeCulling;
        private float nextActivationCheck;
        private bool active = true;

        /// <summary>El animal está caminando en este momento.</summary>
        public bool IsWalking => state == State.Walking;

        /// <summary>El animal está despierto (se mueve y anima).</summary>
        public bool IsActive => active;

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

            if (animator != null) awakeCulling = animator.cullingMode;
        }

        private void Start()
        {
            SnapToGround();
            home = homeAnchor != null ? homeAnchor.position : transform.position;
            EnterWait();

            // Reparte las comprobaciones de activación entre fotogramas para que decenas de
            // animales no despierten a la vez en el mismo instante.
            nextActivationCheck = Time.time + Random.Range(0f, activationCheckInterval);
        }

        private void Update()
        {
            if (sleepWhenUnseen && !EvaluateActivation()) return;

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

        /// <summary>
        /// Decide si el animal debe estar despierto. Se activa si el jugador está cerca o si el
        /// animal entra en la cámara a una distancia razonable. La comprobación no se hace cada
        /// fotograma, sino cada <see cref="activationCheckInterval"/> segundos.
        /// </summary>
        private bool EvaluateActivation()
        {
            if (Time.time < nextActivationCheck) return active;
            nextActivationCheck = Time.time + activationCheckInterval;

            if (playerCamera == null) playerCamera = Camera.main;

            bool shouldBeActive;
            if (playerCamera == null)
            {
                shouldBeActive = true;
            }
            else
            {
                Vector3 eye = playerCamera.transform.position;
                float distance = (transform.position - eye).magnitude;
                shouldBeActive = distance <= detectionRadius;

                if (!shouldBeActive && distance <= visibleDistance)
                    shouldBeActive = IsInsideView(eye);
            }

            if (shouldBeActive != active) SetActive(shouldBeActive);
            return active;
        }

        private bool IsInsideView(Vector3 eye)
        {
            // Punto a media altura del animal: es más rápido y fiable que usar los bounds del
            // SkinnedMeshRenderer, que en el primer fotograma todavía no son correctos.
            Vector3 point = transform.position + Vector3.up * 0.8f;
            Vector3 toCreature = point - eye;
            if (Vector3.Dot(playerCamera.transform.forward, toCreature) <= 0f) return false;

            Vector3 viewport = playerCamera.WorldToViewportPoint(point);
            const float margin = 0.15f;
            return viewport.z > 0f &&
                   viewport.x >= -margin && viewport.x <= 1f + margin &&
                   viewport.y >= -margin && viewport.y <= 1f + margin;
        }

        private void SetActive(bool value)
        {
            active = value;
            if (animator == null) return;

            // Dormido: Unity deja de evaluar el Animator por completo (CullCompletely).
            animator.cullingMode = value ? awakeCulling : AnimatorCullingMode.CullCompletely;

            if (!value)
            {
                // Congela en pose de espera para que al despertar no aparezca a medio paso.
                smoothSpeed = 0f;
                state = State.Waiting;
                ApplyAnimation();
            }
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
        /// Comprueba que delante hay suelo, que el desnivel inmediato es transitable y que el
        /// terreno sigue siendo llano hasta <see cref="flatLookAhead"/> metros. Se compara la
        /// altura real del impacto, no la normal del terreno: las normales de la malla de terreno
        /// dan pendientes falsas y dejaban a los animales clavados en cuestas suaves.
        /// </summary>
        private bool HasGroundAhead()
        {
            Vector3 ahead = transform.position + transform.forward * 0.6f;
            if (!TryGetGround(ahead, out RaycastHit hit)) return false;

            float step = hit.point.y - transform.position.y;
            if (step > maxStepUp || step < -maxStepDown) return false;

            // Vista larga: no basta con que el siguiente paso sea válido, el terreno debe seguir
            // siendo llano. Así no se suben a las colinas aunque el primer tramo sea suave.
            Vector3 far = transform.position + transform.forward * flatLookAhead;
            if (!TryGetGround(far, out RaycastHit farHit)) return false;

            float allowedRise = Mathf.Tan(maxSlope * Mathf.Deg2Rad) * flatLookAhead + 0.05f;
            return Mathf.Abs(farHit.point.y - transform.position.y) <= allowedRise;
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
