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
    /// El ajuste se hace sobre el transform visual del modelo, así mueve la malla sin alterar el
    /// CharacterController que controla las colisiones.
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

        // Lyra's baked transform clips also work without a Humanoid Avatar.
        // Entries correspond to ContactBones, excluding IK helper bones.
        private static readonly string[] LyraBoneNames =
        {
            "pelvis", "spine_01", "spine_03", "Head",
            "thigh_l", "thigh_r", "calf_l", "calf_r",
            "foot_l", "foot_r", "ball_l", "ball_r",
            "upperarm_l", "upperarm_r", "lowerarm_l", "lowerarm_r",
            "hand_l", "hand_r"
        };

        [SerializeField] private PlayerMotor motor;

        [Header("Suelo")]
        [Tooltip("Capas que cuentan como suelo. La capa del propio personaje se excluye automáticamente.")]
        [SerializeField] private LayerMask groundMask = ~0;
        [Tooltip("Hueco (m) que se deja entre el punto más bajo del cuerpo y el suelo.")]
        [SerializeField, Range(0f, 0.15f)] private float groundClearance = 0.005f;
        [Tooltip("Distancia máxima (m) que se puede bajar o subir el cuerpo para encontrar el suelo.")]
        [SerializeField, Min(0.1f)] private float maxCorrection = 0.9f;
        [Tooltip("Velocidad de suavizado al bajar el cuerpo hasta el suelo.")]
        [SerializeField, Min(1f)] private float response = 60f;
        [Tooltip("Velocidad de suavizado al subir el cuerpo cuando la pose se endereza. " +
                 "Debe ser más rápida para que los pies no atraviesen el terreno al salir del slide.")]
        [SerializeField, Min(1f)] private float releaseResponse = 32f;

        private Animator _animator;
        private Transform[] _bones;
        private int _layers;
        private float _offset;
        private float _targetOffset;
        private Vector3 _visualBaseLocalPosition;
        private bool _visualBasePositionCaptured;
        private bool _hasHumanoidAvatar;
        private bool _avatarWarningLogged;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (motor == null) motor = GetComponentInParent<PlayerMotor>();
            int ignoreMask = (1 << gameObject.layer) | (motor != null ? (1 << motor.gameObject.layer) : 0);
            _layers = groundMask.value & ~ignoreMask;
        }

        private void Start()
        {
            CaptureVisualBasePosition();
            TryInitializeHumanoidBones();
        }

        private void CaptureVisualBasePosition()
        {
            if (_visualBasePositionCaptured || motor == null) return;
            _visualBaseLocalPosition = motor.transform.InverseTransformPoint(transform.position);
            _visualBasePositionCaptured = true;
        }

        private bool TryInitializeHumanoidBones()
        {
            if (_bones != null && _bones.Length == ContactBones.Length) return true;
            if (_animator == null) _animator = GetComponent<Animator>();
            Avatar avatar = _animator != null ? _animator.avatar : null;
            _hasHumanoidAvatar = avatar != null && avatar.isValid && avatar.isHuman;
            if (!_hasHumanoidAvatar)
            {
                Transform[] hierarchy = GetComponentsInChildren<Transform>(true);
                var mappedBones = new Transform[ContactBones.Length];
                for (int i = 0; i < LyraBoneNames.Length; i++)
                    foreach (Transform candidate in hierarchy)
                        if (candidate.name == LyraBoneNames[i])
                        {
                            mappedBones[i] = candidate;
                            break;
                        }

                if (mappedBones[0] != null && mappedBones[8] != null && mappedBones[9] != null)
                {
                    _bones = mappedBones;
                    return true;
                }
                if (!_avatarWarningLogged)
                {
                    Debug.LogWarning($"{nameof(PlayerSlideGrounding)} requires a Humanoid Avatar or Lyra skeleton; grounding is skipped on '{name}'.", this);
                    _avatarWarningLogged = true;
                }
                return false;
            }

            _bones = new Transform[ContactBones.Length];
            for (int i = 0; i < ContactBones.Length; i++)
                _bones[i] = _animator.GetBoneTransform(ContactBones[i].Bone);
            return true;
        }

        private void OnDisable()
        {
            _offset = _targetOffset = 0f;
            if (_visualBasePositionCaptured && motor != null)
                transform.position = motor.transform.TransformPoint(_visualBaseLocalPosition);
        }

        private void LateUpdate()
        {
            CaptureVisualBasePosition();
            if (!_visualBasePositionCaptured || motor == null) return;

            // Measure the uncorrected pose, then apply an absolute offset once.
            // Measuring last frame's corrected pose would converge to half the needed offset.
            transform.position = motor.transform.TransformPoint(_visualBaseLocalPosition);
            _targetOffset = IsSliding ? ComputeOffset() : 0f;
            float rate = _targetOffset < _offset ? releaseResponse : response;
            _offset = Mathf.Lerp(_offset, _targetOffset,
                1f - Mathf.Exp(-rate * Mathf.Max(Time.deltaTime, 0.02f)));
            transform.position = motor.transform.TransformPoint(_visualBaseLocalPosition) + Vector3.down * _offset;
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (_animator == null) _animator = GetComponent<Animator>();
            if ((!_hasHumanoidAvatar || _bones == null || _bones.Length == 0) &&
                !TryInitializeHumanoidBones()) return;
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
            // LateUpdate can run without OnAnimatorIK or before the avatar is ready.
            // Retry initialization and skip grounding until the bones are available.
            if (!TryInitializeHumanoidBones()) return 0f;

            // La pose Run To Dive / Running Slide puede tocar el suelo con mano, antebrazo,
            // rodilla o pie. Busca el punto inferior real entre los huesos visibles.
            float lowest = float.PositiveInfinity;
            for (int i = 0; i < _bones.Length; i++)
            {
                Transform bone = _bones[i];
                if (bone == null) continue;
                lowest = Mathf.Min(lowest, bone.position.y - ContactBones[i].Radius);
            }

            if (float.IsPositiveInfinity(lowest) || motor == null || !motor.IsGrounded) return 0f;
            Vector3 contactPoint = transform.position;
            for (int i = 0; i < _bones.Length; i++)
            {
                Transform bone = _bones[i];
                if (bone != null && bone.position.y - ContactBones[i].Radius <= lowest + 0.001f)
                {
                    contactPoint = bone.position;
                    break;
                }
            }

            Vector3 capsulePosition = motor.transform.position;
            Vector3 samplePoint = new Vector3(
                Mathf.Clamp(contactPoint.x, capsulePosition.x - 0.35f, capsulePosition.x + 0.35f),
                capsulePosition.y,
                Mathf.Clamp(contactPoint.z, capsulePosition.z - 0.35f, capsulePosition.z + 0.35f));
            if (!TrySampleGround(samplePoint, out float groundY)) return 0f;

            // gap > 0 significa que el cuerpo está por encima del suelo y hay que bajarlo.
            float gap = lowest - groundY - groundClearance;
            return Mathf.Clamp(gap, -maxCorrection, maxCorrection);
        }

        private bool TrySampleGround(Vector3 point, out float groundY)
        {
            CharacterController controller = motor != null ? motor.GetComponent<CharacterController>() : null;
            Vector3 origin = point + Vector3.up * (controller != null ? controller.height * 0.55f : 2f);
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 5f, _layers,
                    QueryTriggerInteraction.Ignore))
            {
                groundY = hit.point.y;
                return true;
            }

            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                if (terrain == null || terrain.terrainData == null) continue;
                Vector3 basePosition = terrain.transform.position;
                Vector3 size = terrain.terrainData.size;
                if (point.x < basePosition.x || point.x > basePosition.x + size.x ||
                    point.z < basePosition.z || point.z > basePosition.z + size.z) continue;
                groundY = terrain.SampleHeight(point) + basePosition.y;
                return true;
            }

            groundY = 0f;
            return false;
        }

        public void Configure(PlayerMotor playerMotor) => motor = playerMotor;
    }
}
