using Skyfall.Player.Movement;
using UnityEngine;

namespace Skyfall.Player.Animation
{
    /// <summary>
    /// Durante el estado "Running Slide" el clip de Mixamo deja el cuerpo flotando respecto al
    /// origen del personaje, porque la pose está pensada para avanzar en el sitio y no toca el
    /// suelo. Este componente mide en cada frame el punto más bajo del esqueleto y lo lleva al
    /// terreno real (raycast / Terrain), de modo que la cadera, la rodilla o el pie que apoyan en
    /// el clip quedan exactamente sobre el suelo, incluso en pendientes.
    /// El ajuste se hace sobre <see cref="Animator.bodyPosition"/>, así que no mueve el
    /// CharacterController ni afecta a la colisión.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerSlideGrounding : MonoBehaviour
    {
        private readonly struct ContactBone
        {
            public readonly HumanBodyBones Bone;
            public readonly float Radius;

            public ContactBone(HumanBodyBones bone, float radius)
            {
                Bone = bone;
                Radius = radius;
            }
        }

        // Radio aproximado del volumen del cuerpo en cada hueso (metros). Con ellos se estima el
        // punto visible más bajo de la pose, no sólo el centro del hueso.
        private static readonly ContactBone[] ContactBones =
        {
            new ContactBone(HumanBodyBones.Hips, 0.16f),
            new ContactBone(HumanBodyBones.Spine, 0.13f),
            new ContactBone(HumanBodyBones.Chest, 0.13f),
            new ContactBone(HumanBodyBones.Head, 0.11f),
            new ContactBone(HumanBodyBones.LeftUpperLeg, 0.085f),
            new ContactBone(HumanBodyBones.RightUpperLeg, 0.085f),
            new ContactBone(HumanBodyBones.LeftLowerLeg, 0.06f),
            new ContactBone(HumanBodyBones.RightLowerLeg, 0.06f),
            new ContactBone(HumanBodyBones.LeftFoot, 0.05f),
            new ContactBone(HumanBodyBones.RightFoot, 0.05f),
            new ContactBone(HumanBodyBones.LeftToes, 0.035f),
            new ContactBone(HumanBodyBones.RightToes, 0.035f),
            new ContactBone(HumanBodyBones.LeftUpperArm, 0.055f),
            new ContactBone(HumanBodyBones.RightUpperArm, 0.055f),
            new ContactBone(HumanBodyBones.LeftLowerArm, 0.045f),
            new ContactBone(HumanBodyBones.RightLowerArm, 0.045f),
            new ContactBone(HumanBodyBones.LeftHand, 0.035f),
            new ContactBone(HumanBodyBones.RightHand, 0.035f),
        };

        private static readonly int SlideState = Animator.StringToHash("Running Slide");

        [SerializeField] private PlayerMotor motor;

        [Header("Suelo")]
        [Tooltip("Capas que cuentan como suelo. La capa del propio personaje se excluye automáticamente.")]
        [SerializeField] private LayerMask groundMask = ~0;
        [Tooltip("Hueco (m) que se deja entre el punto más bajo del cuerpo y el suelo.")]
        [SerializeField, Range(0f, 0.15f)] private float groundClearance = 0.02f;
        [Tooltip("Distancia máxima (m) que se puede bajar o subir el cuerpo para encontrar el suelo.")]
        [SerializeField, Min(0.1f)] private float maxCorrection = 0.9f;
        [Tooltip("Velocidad de suavizado al bajar el cuerpo hasta el suelo.")]
        [SerializeField, Min(1f)] private float response = 14f;
        [Tooltip("Velocidad de suavizado al subir el cuerpo cuando la pose se endereza. " +
                 "Debe ser más rápida para que los pies no atraviesen el terreno al salir del slide.")]
        [SerializeField, Min(1f)] private float releaseResponse = 32f;

        private Animator _animator;
        private Transform[] _bones;
        private int _layers;
        private float _offset;
        private float _targetOffset;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (motor == null) motor = GetComponentInParent<PlayerMotor>();
            _layers = groundMask.value & ~(1 << gameObject.layer);
        }

        private void Start()
        {
            if (_animator.avatar == null) return;
            _bones = new Transform[ContactBones.Length];
            for (int i = 0; i < ContactBones.Length; i++)
                _bones[i] = _animator.GetBoneTransform(ContactBones[i].Bone);
        }

        private void OnDisable()
        {
            _offset = _targetOffset = 0f;
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (_animator == null) _animator = GetComponent<Animator>();
            if (_bones == null || _bones.Length == 0)
            {
                if (_animator != null && _animator.avatar != null) Start();
                if (_bones == null || _bones.Length == 0) return;
            }

            _targetOffset = IsSliding ? ComputeOffset() : 0f;

            float dt = Time.deltaTime > 0f ? Time.deltaTime : 0.02f;
            // Al enderezarse la pose hay que recuperar altura antes de que los pies se hundan,
            // por eso la corrección hacia arriba es más rápida que la de bajada.
            float rate = _targetOffset < _offset ? releaseResponse : response;
            _offset = Mathf.Lerp(_offset, _targetOffset, 1f - Mathf.Exp(-rate * dt));

            if (Mathf.Abs(_offset) > 0.0005f)
                _animator.bodyPosition += Vector3.down * _offset;
        }

        /// <summary>El estado actual es el slide o se está entrando en él.</summary>
        public bool IsSliding
        {
            get
            {
                if (_animator == null) return false;
                if (_animator.GetCurrentAnimatorStateInfo(0).shortNameHash == SlideState) return true;
                if (!_animator.IsInTransition(0)) return false;
                return _animator.GetNextAnimatorStateInfo(0).shortNameHash == SlideState;
            }
        }

        /// <summary>
        /// Devuelve cuánto hay que bajar (positivo) o subir (negativo) el cuerpo para que su
        /// punto más bajo quede a <see cref="groundClearance"/> del terreno.
        /// </summary>
        private float ComputeOffset()
        {
            float lowest = float.PositiveInfinity;
            Vector3 lowestPoint = transform.position;

            for (int i = 0; i < _bones.Length; i++)
            {
                Transform bone = _bones[i];
                if (bone == null) continue;
                Vector3 position = bone.position;
                float bottom = position.y - ContactBones[i].Radius;
                if (bottom < lowest)
                {
                    lowest = bottom;
                    lowestPoint = position;
                }
            }

            if (float.IsPositiveInfinity(lowest)) return 0f;
            if (!TrySampleGround(lowestPoint, out float groundY)) return 0f;

            // gap > 0 significa que el cuerpo está por encima del suelo y hay que bajarlo.
            float gap = lowest - groundY - groundClearance;
            return Mathf.Clamp(gap, -maxCorrection, maxCorrection);
        }

        private bool TrySampleGround(Vector3 point, out float groundY)
        {
            Vector3 origin = point + Vector3.up * 2f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 4f, _layers,
                    QueryTriggerInteraction.Ignore))
            {
                groundY = hit.point.y;
                return true;
            }

            Terrain terrain = Terrain.activeTerrain;
            if (terrain != null)
            {
                groundY = terrain.SampleHeight(point) + terrain.transform.position.y;
                return true;
            }

            groundY = 0f;
            return false;
        }

        public void Configure(PlayerMotor playerMotor) => motor = playerMotor;
    }
}
