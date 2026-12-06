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
        [SerializeField, Min(4f)] private float upwardVelocity = 12.8f;
        [SerializeField, Min(0f)] private float directionalBoost = 3.2f;
        [SerializeField] private Transform padMembrane;

        private Vector3 _restingScale = Vector3.one;
        private float _springTimer;
        private float _lastBounceTime = -10f;

        public void Configure(Transform membrane, float upward = 12.8f, float forwardPush = 3.2f)
        {
            padMembrane = membrane;
            upwardVelocity = upward;
            directionalBoost = forwardPush;
        }

        private void Awake()
        {
            if (padMembrane == null)
                padMembrane = transform.Find("Membrane");
            if (padMembrane != null)
                _restingScale = padMembrane.localScale;
        }

        private void Update()
        {
            if (_springTimer <= 0f || padMembrane == null) return;

            _springTimer = Mathf.Max(0f, _springTimer - Time.deltaTime * 4.5f);
            float wave = Mathf.Sin((1f - _springTimer) * Mathf.PI * 3f) * _springTimer;
            padMembrane.localScale = new Vector3(
                _restingScale.x * (1f + wave * 0.18f),
                _restingScale.y * (1f - wave * 0.35f),
                _restingScale.z * (1f + wave * 0.18f));
        }

        private void OnTriggerEnter(Collider other) => TryBounce(other);
        private void OnTriggerStay(Collider other) => TryBounce(other);

        private void TryBounce(Collider other)
        {
            if (other == null || Time.time - _lastBounceTime < 0.28f) return;

            var motor = other.GetComponentInParent<PlayerMotor>();
            if (motor == null) return;

            _lastBounceTime = Time.time;
            _springTimer = 1f;

            Vector3 forwardDir = motor.PlanarSpeed > 0.4f ? motor.transform.forward : Vector3.zero;
            motor.Launch(upwardVelocity, forwardDir * directionalBoost);
            PaintSplatManager.Ensure().PlayBounceSound(transform.position);
        }
    }

    /// <summary>
    /// Trampa ambiental explosiva ("Environmental Traps" de Paintball Royale):
    /// Barril presurizado de pintura que estalla al recibir disparos, bañando toda el área
    /// circundante en pintura y dañando/empujando a quien esté escondido cerca; reaparece tras unos segundos.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballBarrelTrap : MonoBehaviour, IPaintballHittable
    {
        [SerializeField] private Color barrelColor = new Color(1f, 0.55f, 0.12f, 1f);
        [SerializeField, Min(1f)] private float hitPoints = 35f;
        [SerializeField, Min(2f)] private float blastRadius = 5.8f;
        [SerializeField, Min(5f)] private float blastDamage = 60f;
        [SerializeField, Min(3f)] private float respawnDelay = 16f;
        [SerializeField] private GameObject visualGroup;

        private float _currentHp;
        private bool _detonated;
        private float _respawnTimer;
        private Collider[] _colliders;

        public void Configure(Color color, GameObject visuals)
        {
            barrelColor = color;
            visualGroup = visuals;
        }

        private void Awake()
        {
            _currentHp = hitPoints;
            _colliders = GetComponentsInChildren<Collider>(true);
            if (visualGroup == null && transform.childCount > 0)
                visualGroup = transform.GetChild(0).gameObject;
        }

        private void Update()
        {
            if (!_detonated) return;

            _respawnTimer -= Time.deltaTime;
            if (_respawnTimer <= 0f)
            {
                _detonated = false;
                _currentHp = hitPoints;
                SetTrapActive(true);
            }
        }

        public void OnPaintballHit(PaintballHitInfo hit)
        {
            if (_detonated) return;

            _currentHp -= Mathf.Max(10f, hit.Damage);
            if (_currentHp > 0f) return;

            _detonated = true;
            _respawnTimer = respawnDelay;
            Color splashColor = hit.PaintColor.a > 0.1f ? hit.PaintColor : barrelColor;

            SetTrapActive(false);

            Vector3 center = transform.position + Vector3.up * 0.65f;
            PaintSplatManager.Ensure().SpawnRadialExplosion(center, splashColor, blastRadius, 16);
            PaintGrenade.ApplyAreaDamageAndKnockback(
                center,
                splashColor,
                blastRadius,
                blastDamage,
                gameObject,
                hit.ShooterClientId,
                hit.HasNetworkAuthority,
                notifyLocalHitmarker: true);
        }

        private void SetTrapActive(bool active)
        {
            if (visualGroup != null) visualGroup.SetActive(active);
            if (_colliders == null) return;
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null) _colliders[i].enabled = active;
            }
        }
    }
}
