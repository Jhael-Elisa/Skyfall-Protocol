using System;
using UnityEngine;

namespace Skyfall.Paintball
{
    /// <summary>
    /// Diana abatible de entrenamiento de Paintball: al recibir un impacto se tiñe del color de la bola,
    /// se abate hacia atrás, suma aciertos a la racha y vuelve a levantarse tras unos segundos.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballTarget : MonoBehaviour, IPaintballHittable
    {
        public static int TotalTargetsHit { get; private set; }
        public static event Action<int> ScoreChanged;

        [SerializeField] private Transform platePivot;
        [SerializeField] private Renderer plateRenderer;
        [SerializeField, Min(0.5f)] private float resetDelay = 3.2f;
        [SerializeField] private bool swaySideToSide;
        [SerializeField] private float swayAmplitude = 1.6f;
        [SerializeField] private float swayFrequency = 1.15f;

        private Vector3 _basePosition;
        private float _swayPhase;
        private bool _knockedDown;
        private float _resetTimer;
        private float _currentAngle;
        private MaterialPropertyBlock _block;

        public void Configure(Transform pivot, Renderer targetRenderer, bool moving = false)
        {
            platePivot = pivot;
            plateRenderer = targetRenderer;
            swaySideToSide = moving;
        }

        private void Awake()
        {
            _basePosition = transform.position;
            _swayPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            _block = new MaterialPropertyBlock();

            if (platePivot == null)
            {
                Transform found = transform.Find("Pivot");
                platePivot = found != null ? found : transform;
            }

            if (plateRenderer == null)
            {
                Transform plate = platePivot.Find("Plate");
                if (plate != null) plateRenderer = plate.GetComponent<Renderer>();
                if (plateRenderer == null) plateRenderer = GetComponentInChildren<Renderer>();
            }
        }

        private void Update()
        {
            if (swaySideToSide && !_knockedDown)
            {
                float offset = Mathf.Sin(Time.time * swayFrequency + _swayPhase) * swayAmplitude;
                transform.position = _basePosition + transform.right * offset;
            }

            if (_knockedDown)
            {
                _resetTimer -= Time.deltaTime;
                if (_resetTimer <= 0f)
                {
                    _knockedDown = false;
                    ResetPlateTint();
                }
            }

            float desiredAngle = _knockedDown ? 86f : 0f;
            _currentAngle = Mathf.Lerp(_currentAngle, desiredAngle, 1f - Mathf.Exp(-14f * Time.deltaTime));
            if (platePivot != null)
                platePivot.localRotation = Quaternion.Euler(_currentAngle, 0f, 0f);
        }

        public void OnPaintballHit(PaintballHitInfo hit)
        {
            TintPlate(hit.PaintColor);

            if (!_knockedDown)
            {
                _knockedDown = true;
                _resetTimer = resetDelay;
                TotalTargetsHit++;
                ScoreChanged?.Invoke(TotalTargetsHit);
            }
            else
            {
                _resetTimer = resetDelay;
            }
        }

        private void TintPlate(Color color)
        {
            if (plateRenderer == null) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            plateRenderer.GetPropertyBlock(_block);
            _block.SetColor("_BaseColor", color);
            _block.SetColor("_Color", color);
            plateRenderer.SetPropertyBlock(_block);
        }

        private void ResetPlateTint()
        {
            if (plateRenderer == null) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            plateRenderer.GetPropertyBlock(_block);
            Color clean = new Color(0.95f, 0.96f, 0.98f, 1f);
            _block.SetColor("_BaseColor", clean);
            _block.SetColor("_Color", clean);
            plateRenderer.SetPropertyBlock(_block);
        }
    }
}
