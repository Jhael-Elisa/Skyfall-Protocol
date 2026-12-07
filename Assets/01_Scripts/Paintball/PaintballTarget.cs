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
        [SerializeField] private Transform swayTransform;
        [SerializeField] private bool knockdownOnHit = true;
        [SerializeField] private float swayAmplitude = 1.6f;
        [SerializeField] private float swayFrequency = 1.15f;

        private Vector3 _basePosition;
        private float _swayPhase;
        private bool _knockedDown;
        private float _resetTimer;
        private float _currentAngle;
        private MaterialPropertyBlock _block;
        private Renderer[] _paintRenderers;
        private Vector3 _swayBaseLocalPosition;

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
            if (swayTransform != null) _swayBaseLocalPosition = swayTransform.localPosition;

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

            var renderers = platePivot.GetComponentsInChildren<Renderer>(true);
            var visible = new System.Collections.Generic.List<Renderer>();
            foreach (Renderer renderer in renderers)
                if (renderer.enabled && renderer.gameObject.activeInHierarchy) visible.Add(renderer);
            if (visible.Count == 0 && plateRenderer != null) visible.Add(plateRenderer);
            _paintRenderers = visible.ToArray();
        }

        private void Update()
        {
            if (swaySideToSide && (!_knockedDown || !knockdownOnHit))
            {
                float offset = Mathf.Sin(Time.time * swayFrequency + _swayPhase) * swayAmplitude;
                if (swayTransform != null)
                    swayTransform.localPosition = _swayBaseLocalPosition + Vector3.right * offset;
                else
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

            float desiredAngle = _knockedDown && knockdownOnHit ? 86f : 0f;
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
            if (_paintRenderers == null || _paintRenderers.Length == 0) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            foreach (Renderer renderer in _paintRenderers)
            {
                renderer.GetPropertyBlock(_block);
                _block.SetColor("_BaseColor", color);
                _block.SetColor("_Color", color);
                renderer.SetPropertyBlock(_block);
            }
        }

        private void ResetPlateTint()
        {
            if (_paintRenderers == null) return;
            foreach (Renderer renderer in _paintRenderers)
                renderer.SetPropertyBlock(null);
        }
    }
}
