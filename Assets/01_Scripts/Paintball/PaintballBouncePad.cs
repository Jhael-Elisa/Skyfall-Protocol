using Skyfall.Player.Movement;
using UnityEngine;

namespace Skyfall.Paintball
{
    /// <summary>
    /// Trampolín elástico ("Interactive Obstacle: Bounce off trampolines" de Paintball Royale).
    /// Impulsa al jugador al aire con animación elástica de compresión/rebote para reposicionarse
    /// sobre búnkeres o disparar desde el aire.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballBouncePad : MonoBehaviour
    {
        [SerializeField, Min(4f)] private float upwardVelocity = 15.5f;
        [SerializeField, Min(0f)] private float directionalBoost = 5.2f;
        [SerializeField, Min(0.4f)] private float padRadius = 1.18f;
        [SerializeField] private Transform padMembrane;

        private Vector3 _restingScale = Vector3.one;
        private float _springTimer;
        private float _lastBounceTime = -10f;
        private PlayerMotor _cachedPlayer;

        public void Configure(Transform membrane, float upward = 15.5f, float forwardPush = 5.2f)
        {
            padMembrane = membrane;
            upwardVelocity = upward;
            directionalBoost = forwardPush;
        }

        private void Awake()
        {
            if (padMembrane == null)
                padMembrane = transform.Find("Membrane") ?? transform.Find("ModelVisual");
            if (padMembrane == null && transform.childCount > 0)
                padMembrane = transform.GetChild(0);
            if (padMembrane != null)
                _restingScale = padMembrane.localScale;
        }

        private void Update()
        {
            CheckPlayerProximity();

            if (_springTimer <= 0f || padMembrane == null) return;

            _springTimer = Mathf.Max(0f, _springTimer - Time.deltaTime * 4.5f);
            float wave = Mathf.Sin((1f - _springTimer) * Mathf.PI * 3f) * _springTimer;
            padMembrane.localScale = new Vector3(
                _restingScale.x * (1f + wave * 0.10f),
                _restingScale.y * (1f - wave * 0.16f),
                _restingScale.z * (1f + wave * 0.10f));
        }

        private void CheckPlayerProximity()
        {
            if (Time.time - _lastBounceTime < 0.32f) return;

            if (_cachedPlayer == null || !_cachedPlayer.gameObject.activeInHierarchy)
                _cachedPlayer = FindAnyObjectByType<PlayerMotor>();
            if (_cachedPlayer == null || !_cachedPlayer.enabled) return;

            Vector3 playerPos = _cachedPlayer.transform.position;
            Vector3 padPos = transform.position;

            float dx = playerPos.x - padPos.x;
            float dz = playerPos.z - padPos.z;
            float horizontalSq = dx * dx + dz * dz;
            if (horizontalSq > padRadius * padRadius) return;

            float dy = playerPos.y - padPos.y;
            if (dy < -0.65f || dy > 1.45f) return;

            Bounce(_cachedPlayer);
        }

        private void OnTriggerEnter(Collider other) => TryTriggerBounce(other);
        private void OnTriggerStay(Collider other) => TryTriggerBounce(other);

        private void TryTriggerBounce(Collider other)
        {
            if (other == null || Time.time - _lastBounceTime < 0.32f) return;
            var motor = other.GetComponentInParent<PlayerMotor>();
            if (motor != null) Bounce(motor);
        }

        private void Bounce(PlayerMotor motor)
        {
            _lastBounceTime = Time.time;
            _springTimer = 1f;

            Vector3 boostDir = motor.PlanarSpeed > 0.35f ? motor.transform.forward : Vector3.zero;
            motor.Launch(upwardVelocity, boostDir * directionalBoost);
            PaintSplatManager.Ensure().PlayBounceSound(transform.position);
        }
    }
}
