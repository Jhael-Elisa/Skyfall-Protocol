using UnityEngine;

namespace Skyfall.Animals
{
    /// <summary>
    /// Vuelo autónomo del cuervo: circunvala su territorio alternando aleteo y planeo,
    /// se posa en el suelo para picotear, dar saltos y girar, y vuelve a despegar.
    /// </summary>
    public sealed class CrowFly : MonoBehaviour
    {
        private enum State
        {
            Flying,
            Landing,
            Grounded,
            TakeOff,
            Dead
        }

        private static readonly int FlightId = Animator.StringToHash("Flight");
        private static readonly int GroundedId = Animator.StringToHash("Grounded");
        private static readonly int EatId = Animator.StringToHash("Eat");
        private static readonly int HopId = Animator.StringToHash("Hop");
        private static readonly int TurnId = Animator.StringToHash("Turn");
        private static readonly int DieId = Animator.StringToHash("Die");

        [Header("Vuelo")]
        [SerializeField] private float flySpeed = 5.5f;
        [Tooltip("Radio del circuito que describe alrededor del punto inicial.")]
        [SerializeField] private float circleRadius = 32f;
        [Tooltip("Altura media sobre el terreno a la que vuela.")]
        [SerializeField] private float altitude = 16f;
        [SerializeField] private float altitudeVariation = 4f;
        [SerializeField] private float climbRate = 2.5f;
        [SerializeField] private float turnRate = 32f;
        [SerializeField] private float bankAngle = 22f;

        [Header("Aleteo")]
        [Tooltip("Duración de cada racha de aleteo (segundos).")]
        [SerializeField] private Vector2 flapDuration = new Vector2(1.6f, 3f);
        [Tooltip("Duración de cada planeo (segundos).")]
        [SerializeField] private Vector2 glideDuration = new Vector2(3f, 6f);
        [Tooltip("Tiempo de mezcla entre aleteo y planeo.")]
        [SerializeField] private float flightBlend = 0.35f;

        [Header("Rutina")]
        [SerializeField] private Vector2 airDuration = new Vector2(14f, 26f);
        [SerializeField] private Vector2 groundDuration = new Vector2(8f, 16f);
        [SerializeField] private Vector2 idleDuration = new Vector2(2f, 4f);
        [SerializeField] private float turnDuration = 1.333f;
        [Range(0f, 1f)] [SerializeField] private float landChance = 0.75f;

        [Header("Terreno")]
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private float groundProbe = 60f;
        [SerializeField] private float groundOffset;

        private Animator animator;
        private Transform visual;
        private float visualYaw;
        private Vector3 home;
        private Vector3 landingPoint;
        private State state;
        private float stateTimer;
        private float flapTimer;
        private float glideTimer;
        private float flightParam;
        private bool flapping;
        private float groundTimer;
        private float actionTimer;
        private float turnRemaining;
        private float turnRateNow;
        private float clock;
        private float verticalSpeed;
        private float lastYaw;
        private float fallSpeed;

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>(true);
            visual = transform.Find("Visual");
            if (visual != null) visualYaw = visual.localEulerAngles.y;
            home = transform.position;
            landingPoint = home;
        }

        private void Start()
        {
            EnterFlying();
        }

        private void Update()
        {
            // Igual que en los demás animales: un parón largo del editor no debe teletransportar al ave.
            float deltaTime = Mathf.Min(Time.deltaTime, 0.25f);
            clock += deltaTime;
            if (animator == null) return;

            if (state == State.Dead)
            {
                UpdateDead(deltaTime);
                return;
            }

            switch (state)
            {
                case State.Flying:
                    UpdateFlying(deltaTime);
                    break;

                case State.Landing:
                    UpdateLanding(deltaTime);
                    break;

                case State.TakeOff:
                    UpdateTakeOff(deltaTime);
                    break;

                case State.Grounded:
                    UpdateGrounded(deltaTime);
                    break;
            }
        }

        // ----------------------------------------------------------------- vuelo

        private void UpdateFlying(float deltaTime)
        {
            stateTimer -= deltaTime;
            if (stateTimer <= 0f)
            {
                if (Random.value < landChance) EnterLanding();
                else stateTimer = Random.Range(airDuration.x, airDuration.y);
                if (state != State.Flying) return;
            }

            UpdateFlightBlend(deltaTime);
            Steer(deltaTime, flySpeed, AltitudeTarget(), climbRate, 1f);
        }

        private void UpdateLanding(float deltaTime)
        {
            stateTimer -= deltaTime;
            UpdateFlightBlend(deltaTime, forceFlap: true);

            Vector3 flat = landingPoint - transform.position;
            flat.y = 0f;
            float horizontal = flat.magnitude;

            // Se acerca al punto de aterrizaje y desciende cuando ya está encima.
            float groundY = GroundHeight(landingPoint);
            float targetY = groundY + (horizontal > 3f ? 6f : 0.3f);
            float dy = Mathf.Clamp(targetY - transform.position.y, -2.2f * deltaTime, 2.2f * deltaTime);
            verticalSpeed = dy / Mathf.Max(deltaTime, 0.0001f);

            Vector3 desired = horizontal > 0.5f ? flat / horizontal : transform.forward;
            if (horizontal > 0.6f)
            {
                float speed = flySpeed * Mathf.Clamp01(horizontal / 8f) + 0.6f;
                RotateTowards(desired, deltaTime);
                transform.position += transform.forward * (speed * deltaTime) + Vector3.up * dy;
            }
            else
            {
                transform.position += Vector3.up * dy;
            }
            UpdateBank(deltaTime);

            float height = transform.position.y - groundY;
            if (height <= 0.35f && horizontal < 2.5f || stateTimer <= 0f)
                Land();
        }

        private void UpdateTakeOff(float deltaTime)
        {
            stateTimer -= deltaTime;
            UpdateFlightBlend(deltaTime, forceFlap: true);
            Steer(deltaTime, flySpeed * 0.6f, GroundHeight(transform.position) + altitude, climbRate * 1.8f, 0.6f);
            if (stateTimer <= 0f || transform.position.y - GroundHeight(transform.position) > altitude * 0.6f)
                EnterFlying();
        }

        private void UpdateFlightBlend(float deltaTime, bool forceFlap = false)
        {
            if (forceFlap)
            {
                flapping = true;
                flightParam = Mathf.MoveTowards(flightParam, 1f, deltaTime / flightBlend);
            }
            else
            {
                flapTimer -= deltaTime;
                glideTimer -= deltaTime;
                if (flapping)
                {
                    if (flapTimer <= 0f)
                    {
                        flapping = false;
                        glideTimer = Random.Range(glideDuration.x, glideDuration.y);
                    }
                }
                else if (glideTimer <= 0f)
                {
                    flapping = true;
                    flapTimer = Random.Range(flapDuration.x, flapDuration.y);
                }
                flightParam = Mathf.MoveTowards(flightParam, flapping ? 1f : 0f, deltaTime / flightBlend);
            }
            animator.SetFloat(FlightId, flightParam);
        }

        private float AltitudeTarget()
        {
            return GroundHeight(transform.position) + altitude
                   + altitudeVariation * Mathf.Sin(clock * 0.21f + 1.3f);
        }

        private void Steer(float deltaTime, float speed, float targetY, float climb, float turnScale)
        {
            // Tangente al círculo + corrección para no alejarse del radio objetivo.
            Vector3 flatPos = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 flatHome = new Vector3(home.x, 0f, home.z);
            Vector3 toCenter = flatHome - flatPos;
            float dist = toCenter.magnitude;
            Vector3 radial = dist > 0.01f ? toCenter / dist : Vector3.forward;
            Vector3 tangent = Vector3.Cross(Vector3.up, radial);
            Vector3 desired = (tangent + radial * ((dist - circleRadius) * 0.05f)).normalized;

            RotateTowards(desired, deltaTime * turnScale);

            float dy = Mathf.Clamp(targetY - transform.position.y, -climb * 1.4f * deltaTime, climb * deltaTime);
            verticalSpeed = dy / Mathf.Max(deltaTime, 0.0001f);
            transform.position += transform.forward * (speed * deltaTime) + Vector3.up * dy;
            UpdateBank(deltaTime);
        }

        private void RotateTowards(Vector3 direction, float deltaTime)
        {
            if (direction.sqrMagnitude < 0.0001f) return;
            Quaternion look = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnRate * deltaTime);
        }

        private void UpdateBank(float deltaTime)
        {
            if (visual == null) return;
            float yaw = transform.eulerAngles.y;
            float yawDelta = Mathf.DeltaAngle(lastYaw, yaw);
            lastYaw = yaw;
            float bank = Mathf.Clamp(yawDelta * -6f, -bankAngle, bankAngle);
            float pitch = Mathf.Clamp(-verticalSpeed * 4f, -12f, 12f);
            Quaternion target = Quaternion.Euler(pitch, visualYaw, bank);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, target, 1f - Mathf.Exp(-4f * deltaTime));
        }

        private void EnterFlying()
        {
            state = State.Flying;
            stateTimer = Random.Range(airDuration.x, airDuration.y);
            flapping = true;
            flapTimer = Random.Range(flapDuration.x, flapDuration.y);
            glideTimer = 0f;
            flightParam = 1f;
            animator.SetBool(GroundedId, false);
            animator.SetFloat(FlightId, 1f);
            lastYaw = transform.eulerAngles.y;
        }

        private void EnterLanding()
        {
            state = State.Landing;
            stateTimer = 18f;
            Vector3 p = home + new Vector3(Random.Range(-10f, 10f), 0f, Random.Range(-10f, 10f));
            p.y = GroundHeight(p);
            landingPoint = p;
            animator.SetBool(GroundedId, false);
        }

        private void Land()
        {
            state = State.Grounded;
            groundTimer = Random.Range(groundDuration.x, groundDuration.y);
            actionTimer = Random.Range(1f, 2.5f);
            verticalSpeed = 0f;
            if (visual != null) visual.localRotation = Quaternion.Euler(0f, visualYaw, 0f);
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            SnapToGround();
            animator.SetFloat(FlightId, 0f);
            animator.SetBool(GroundedId, true);
        }

        private void UpdateGrounded(float deltaTime)
        {
            groundTimer -= deltaTime;
            actionTimer -= deltaTime;
            SnapToGround();

            if (turnRemaining > 0f)
            {
                float step = Mathf.Min(turnRateNow * deltaTime, turnRemaining);
                transform.Rotate(0f, step, 0f, Space.World);
                turnRemaining -= step;
            }

            if (actionTimer <= 0f && turnRemaining <= 0f)
            {
                float roll = Random.value;
                if (roll < 0.18f)
                {
                    animator.SetTrigger(EatId);
                    actionTimer = 3.2f;
                }
                else if (roll < 0.3f)
                {
                    animator.SetTrigger(HopId);
                    actionTimer = 1.4f;
                }
                else if (roll < 0.42f)
                {
                    animator.SetTrigger(TurnId);
                    turnRemaining = 180f;
                    turnRateNow = 180f / Mathf.Max(0.01f, turnDuration);
                    actionTimer = turnDuration + 0.2f;
                }
                else
                {
                    actionTimer = Random.Range(idleDuration.x, idleDuration.y);
                }
            }

            if (groundTimer <= 0f) EnterTakeOff();
        }

        private void EnterTakeOff()
        {
            state = State.TakeOff;
            stateTimer = 5f;
            flapping = true;
            flightParam = 1f;
            animator.SetFloat(FlightId, 1f);
            animator.SetBool(GroundedId, false);
        }

        private void UpdateDead(float deltaTime)
        {
            // Si muere en el aire, cae hasta el suelo con el clip de muerte ya reproduciéndose.
            float groundY = GroundHeight(transform.position);
            if (transform.position.y > groundY + 0.01f)
            {
                fallSpeed = Mathf.Min(fallSpeed + 9.81f * deltaTime, 12f);
                float dy = Mathf.Min(fallSpeed * deltaTime, transform.position.y - groundY);
                transform.position += Vector3.down * dy;
            }
            else
            {
                transform.position = new Vector3(transform.position.x, groundY + groundOffset, transform.position.z);
                fallSpeed = 0f;
            }
            animator.SetFloat(FlightId, 0f);
        }

        /// <summary>Mata al cuervo (para futuras mecánicas de combate).</summary>
        public void Die()
        {
            if (state == State.Dead) return;
            state = State.Dead;
            fallSpeed = 1.5f;
            animator.SetBool(GroundedId, true);
            animator.SetTrigger(DieId);
        }

        private float GroundHeight(Vector3 position)
        {
            Vector3 origin = new Vector3(position.x, position.y + groundProbe, position.z);
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, groundProbe * 2f, groundMask, QueryTriggerInteraction.Ignore);
            if (hits.Length == 0) return position.y;

            float lowest = float.MaxValue;
            foreach (RaycastHit h in hits)
                if (h.point.y < lowest) lowest = h.point.y;
            return lowest;
        }

        private void SnapToGround()
        {
            float groundY = GroundHeight(transform.position);
            transform.position = new Vector3(transform.position.x, groundY + groundOffset, transform.position.z);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.7f, 1f, 0.5f);
            Gizmos.DrawWireSphere(Application.isPlaying ? home : transform.position, circleRadius);
        }
    }
}
