using UnityEngine;

namespace Skyfall.Paintball
{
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
        private Renderer[] _renderers;

        public void Configure(Color color, GameObject visuals)
        {
            barrelColor = color;
            visualGroup = visuals;
        }

        private void Awake()
        {
            _currentHp = hitPoints;
            _colliders = GetComponentsInChildren<Collider>(true);
            _renderers = GetComponentsInChildren<Renderer>(true);
            if (visualGroup == null && transform.childCount > 0)
                visualGroup = transform.Find("Visuals")?.gameObject ?? transform.GetChild(0).gameObject;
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

            // Tiñe el barril en el primer disparo antes de reventar en el segundo
            PaintCoatReceiver.ApplyCoat(gameObject, hit.PaintColor, 0.65f);

            _currentHp -= Mathf.Max(18f, hit.Damage);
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
            if (visualGroup != null && visualGroup != gameObject)
            {
                visualGroup.SetActive(active);
            }
            else if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                    if (_renderers[i] != null) _renderers[i].enabled = active;
            }

            if (_colliders == null) return;
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null) _colliders[i].enabled = active;
            }
        }
    }
}
