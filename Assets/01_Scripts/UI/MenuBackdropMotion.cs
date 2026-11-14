using UnityEngine;

namespace Skyfall.UI
{
    /// <summary>
    /// Deriva lenta de las islas y la cámara del menú. Los transforms conservan su pose base
    /// y oscilan alrededor de ella, de modo que la escena sigue siendo editable a mano.
    /// </summary>
    public sealed class MenuBackdropMotion : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Drifter
        {
            public Transform target;
            public Vector3 positionAmplitude = new Vector3(0f, 0.45f, 0f);
            public Vector3 rotationPerSecond = new Vector3(0f, 0.8f, 0f);
            public float period = 7f;
            public float phase;

            private Vector3 basePosition;
            private Quaternion baseRotation;

            public void Capture()
            {
                if (target == null)
                    return;
                basePosition = target.localPosition;
                baseRotation = target.localRotation;
            }

            public void Tick(float time)
            {
                if (target == null)
                    return;

                float wave = Mathf.Sin((time / Mathf.Max(period, 0.01f)) * Mathf.PI * 2f + phase);
                target.localPosition = basePosition + positionAmplitude * wave;
                target.localRotation = baseRotation * Quaternion.Euler(rotationPerSecond * time);
            }
        }

        [SerializeField] private Drifter[] drifters = new Drifter[0];
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float cameraSway = 0.35f;

        private Vector3 cameraBasePosition;
        private Quaternion cameraBaseRotation;

        /// <summary>Asigna cámara y derivas desde el builder de escena.</summary>
        public void Configure(Transform camera, Drifter[] values)
        {
            cameraTransform = camera;
            drifters = values;
        }

        private void Awake()
        {
            if (drifters != null)
                foreach (Drifter drifter in drifters)
                    drifter.Capture();

            if (cameraTransform != null)
            {
                cameraBasePosition = cameraTransform.localPosition;
                cameraBaseRotation = cameraTransform.localRotation;
            }
        }

        private void Update()
        {
            float time = Time.time;

            if (drifters != null)
                foreach (Drifter drifter in drifters)
                    drifter.Tick(time);

            if (cameraTransform == null)
                return;

            float swayX = Mathf.Sin(time * 0.16f) * cameraSway;
            float swayY = Mathf.Cos(time * 0.11f) * cameraSway * 0.4f;
            cameraTransform.localPosition = cameraBasePosition + new Vector3(swayX, swayY, 0f);
            cameraTransform.localRotation = cameraBaseRotation * Quaternion.Euler(swayY * 0.6f, swayX * 0.35f, 0f);
        }
    }
}
