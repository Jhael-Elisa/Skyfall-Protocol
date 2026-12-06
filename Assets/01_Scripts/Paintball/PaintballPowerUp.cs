using Skyfall.UI;
using UnityEngine;

namespace Skyfall.Paintball
{
    public enum PaintPowerUpType
    {
        SpeedBoost,
        RapidFire,
        GrenadePack,
        PaintShield
    }

    /// <summary>
    /// Power-Ups flotantes de Paintball Royale:
    /// - SpeedBoost: aumenta un +45% la velocidad durante 8 s.
    /// - RapidFire: cadencia doble y munición ilimitada en el hopper durante 8 s.
    /// - GrenadePack: recarga +2 granadas de pintura al instante.
    /// - PaintShield: otorga un escudo absorbente (+40) contra impactos de pintura.
    /// Se recogen al pasar por encima y reaparecen tras unos segundos.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballPowerUp : MonoBehaviour
    {
        [SerializeField] private PaintPowerUpType powerUpType = PaintPowerUpType.SpeedBoost;
        [SerializeField] private Transform floatingVisual;
        [SerializeField, Min(3f)] private float respawnSeconds = 18f;

        private Vector3 _baseLocalPos;
        private float _respawnTimer;
        private bool _available = true;
        private Collider _trigger;

        public void Configure(PaintPowerUpType type, Transform visual)
        {
            powerUpType = type;
            floatingVisual = visual;
        }

        private void Awake()
        {
            _trigger = GetComponent<Collider>();
            if (floatingVisual == null && transform.childCount > 0)
                floatingVisual = transform.Find("Visual") ?? transform.GetChild(0);

            if (floatingVisual != null)
                _baseLocalPos = floatingVisual.localPosition;
        }

        private void Update()
        {
            if (!_available)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    _available = true;
                    if (_trigger != null) _trigger.enabled = true;
                    if (floatingVisual != null) floatingVisual.gameObject.SetActive(true);
                }
                return;
            }

            if (floatingVisual != null)
            {
                floatingVisual.Rotate(0f, 95f * Time.deltaTime, 0f, Space.World);
                float bob = Mathf.Sin(Time.time * 2.8f + transform.position.x) * 0.14f;
                floatingVisual.localPosition = _baseLocalPos + Vector3.up * bob;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_available || other == null) return;

            var shooter = other.GetComponentInParent<PaintballShooter>();
            if (shooter == null) return;

            ApplyPowerUp(shooter);
            PaintSplatManager.Ensure().PlayPowerUpSound(transform.position);

            _available = false;
            _respawnTimer = respawnSeconds;
            if (_trigger != null) _trigger.enabled = false;
            if (floatingVisual != null) floatingVisual.gameObject.SetActive(false);
        }

        private void ApplyPowerUp(PaintballShooter shooter)
        {
            string message;
            switch (powerUpType)
            {
                case PaintPowerUpType.SpeedBoost:
                    shooter.GrantSpeedBoost(8f);
                    message = "POWER-UP · ¡Turbo de Velocidad activado (8s)!";
                    break;
                case PaintPowerUpType.RapidFire:
                    shooter.GrantRapidFire(8f);
                    message = "POWER-UP · ¡Ráfaga Infinita ×2 activada (8s)!";
                    break;
                case PaintPowerUpType.GrenadePack:
                    shooter.GrantGrenades(2);
                    message = "POWER-UP · +2 Granadas de Pintura (Pulsa G o Q)";
                    break;
                default:
                    shooter.GrantPaintShield(40f);
                    message = "POWER-UP · Escudo de Pintura +40 activado";
                    break;
            }

            var hud = FindAnyObjectByType<SurvivalHUD>();
            if (hud != null) hud.Toast(message);
        }

        public static Color ColorFor(PaintPowerUpType type)
        {
            return type switch
            {
                PaintPowerUpType.SpeedBoost => new Color(0.18f, 0.95f, 0.98f, 1f),
                PaintPowerUpType.RapidFire => new Color(1.00f, 0.56f, 0.12f, 1f),
                PaintPowerUpType.GrenadePack => new Color(0.96f, 0.20f, 0.55f, 1f),
                _ => new Color(0.45f, 0.96f, 0.28f, 1f)
            };
        }
    }
}
