using Skyfall.Player.Movement;
using UnityEngine;

namespace Skyfall.Player.Animation
{
    /// <summary>
    /// Limpia el braceo de forma procedural. El clip retargeteado traía las manos demasiado hacia la
    /// línea media y, en otras fases, los brazos abiertos hacia los lados. Aquí se mantiene cada mano
    /// a una distancia lateral estable del cuerpo y se guían los codos hacia atrás, respetando el
    /// ritmo y la altura que marca el clip.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerArmIK : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;

        [Header("Manos")]
        [Tooltip("Distancia lateral (m) a la que se mantiene cada mano respecto al centro del cuerpo.")]
        [SerializeField, Min(0f)] private float handHalfWidth = 0.16f;
        [Tooltip("Cuánto se corrige la posición lateral del clip (0 = nada, 1 = todo).")]
        [SerializeField, Range(0f, 1f)] private float lateralCorrection = 0.75f;
        [Tooltip("Velocidad de mezcla de la corrección al empezar o parar.")]
        [SerializeField, Min(1f)] private float smoothing = 10f;

        [Header("Codos")]
        [Tooltip("Echa los codos hacia atrás para que el brazo no se abra hacia los lados.")]
        [SerializeField] private bool guideElbows = true;
        [SerializeField, Range(0f, 1f)] private float elbowWeight = 0.35f;
        [Tooltip("Cuánto se echa el codo hacia atrás respecto al hombro (m).")]
        [SerializeField, Min(0f)] private float elbowBack = 0.15f;

        [Header("Sólo al correr")]
        [Tooltip("Cuánto se reduce el recorrido de las manos al correr (0 = como el clip, 1 = sin braceo).")]
        [SerializeField, Range(0f, 1f)] private float runSwingDamping = 0.4f;
        [Tooltip("Velocidad de la referencia del braceo (baja = promedio más estable).")]
        [SerializeField, Min(0.1f)] private float runSwingResponse = 2.5f;

        private Animator _animator;
        private Transform _leftUpperArm;
        private Transform _rightUpperArm;
        private readonly Vector3[] _swingCenter = new Vector3[2];
        private readonly bool[] _swingCenterReady = new bool[2];
        private float _blend;
        private float _runBlend;
        private bool _ready;

        private float NormalizedSpeed => motor != null ? motor.NormalizedMoveSpeed : 0f;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (motor == null) motor = GetComponentInParent<PlayerMotor>();
        }

        private void Start() => Initialize();

        private void Initialize()
        {
            if (_ready || _animator == null || _animator.avatar == null) return;
            _leftUpperArm = _animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _rightUpperArm = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _ready = _leftUpperArm != null && _rightUpperArm != null;
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0) return;
            if (!_ready) Initialize();
            if (!_ready) return;

            // Si TutorialShooterAvatar controla las manos para sostener la marcadora de paintball, no sobrescribirlas.
            if (GetComponent<Skyfall.Paintball.TutorialShooterAvatar>() != null) return;

            float deltaTime = Time.deltaTime > 0f ? Time.deltaTime : 0.02f;
            float target = motor != null && motor.IsGrounded && NormalizedSpeed > 0.12f ? 1f : 0f;
            _blend = Mathf.Lerp(_blend, target, 1f - Mathf.Exp(-smoothing * deltaTime));
            _runBlend = Mathf.Lerp(_runBlend, Mathf.InverseLerp(0.5f, 0.85f, NormalizedSpeed),
                1f - Mathf.Exp(-smoothing * deltaTime));

            ApplyArm(0, deltaTime);
            ApplyArm(1, deltaTime);
        }

        private void ApplyArm(int index, float deltaTime)
        {
            bool left = index == 0;
            AvatarIKGoal goal = left ? AvatarIKGoal.LeftHand : AvatarIKGoal.RightHand;
            AvatarIKHint elbow = left ? AvatarIKHint.LeftElbow : AvatarIKHint.RightElbow;

            if (_blend < 0.01f)
            {
                _animator.SetIKPositionWeight(goal, 0f);
                _animator.SetIKRotationWeight(goal, 0f);
                if (guideElbows) _animator.SetIKHintPositionWeight(elbow, 0f);
                return;
            }

            // Conservamos el braceo (adelante/atrás y altura) del clip y sólo corregimos la deriva lateral.
            float side = left ? -1f : 1f;
            Vector3 animated = _animator.GetIKPosition(goal);
            Vector3 local = transform.InverseTransformPoint(animated);
            local.x = Mathf.Lerp(local.x, side * handHalfWidth, lateralCorrection);

            // Al correr el clip bracea con mucha amplitud. Se guarda una referencia lenta del
            // recorrido y se comprime la mano hacia ella: mismo ritmo y altura media, menos viaje.
            if (!_swingCenterReady[index])
            {
                _swingCenter[index] = local;
                _swingCenterReady[index] = true;
            }
            _swingCenter[index] = Vector3.Lerp(_swingCenter[index], local,
                1f - Mathf.Exp(-runSwingResponse * deltaTime));
            if (_runBlend > 0.01f)
                local = _swingCenter[index] + (local - _swingCenter[index]) * (1f - runSwingDamping * _runBlend);

            _animator.SetIKPositionWeight(goal, _blend);
            _animator.SetIKPosition(goal, transform.TransformPoint(local));
            _animator.SetIKRotationWeight(goal, 0f);

            if (guideElbows)
            {
                Transform shoulder = left ? _leftUpperArm : _rightUpperArm;
                Vector3 hint = shoulder.position
                    - transform.forward * elbowBack
                    + Vector3.down * 0.2f
                    + transform.right * (side * 0.08f);
                _animator.SetIKHintPositionWeight(elbow, _blend * elbowWeight);
                _animator.SetIKHintPosition(elbow, hint);
            }
        }

        public void Configure(PlayerMotor playerMotor) => motor = playerMotor;
    }
}
