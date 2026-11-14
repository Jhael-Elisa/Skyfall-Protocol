using Skyfall.Player.Movement;
using UnityEngine;

namespace Skyfall.Player.Animation
{
    /// <summary>
    /// Recrea de forma procedural la caída mortal hacia delante, sin depender de un clip de Mixamo.
    /// Al morir se congela la pose de locomoción, se apaga el movimiento y el cuerpo se compone en
    /// fases: impacto, rodillas vencidas, caída en bloque sobre los pies y golpe contra el suelo.
    /// Los huesos se animan en LateUpdate sobre la pose congelada, así el Animator no sobrescribe
    /// la caída. El giro del cuerpo usa los pies como pivote, que es donde está el origen del modelo.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerDeathAnimation : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;

        [Tooltip("Modelo completo que gira en bloque al caer. Si se deja vacío se usa el transform del Animator.")]
        [SerializeField] private Transform visuals;

        [Header("Fases de la caída (segundos)")]
        [SerializeField, Min(0.01f)] private float impactDuration = 0.12f;
        [SerializeField, Min(0.01f)] private float collapseDuration = 0.42f;
        [SerializeField, Min(0.01f)] private float fallDuration = 0.55f;
        [SerializeField, Min(0.01f)] private float settleDuration = 0.35f;

        [Header("Pose final")]
        [Tooltip("Grados que gira el cuerpo en bloque hasta quedar boca abajo.")]
        [SerializeField, Range(70f, 100f)] private float fallAngle = 90f;
        [Tooltip("Altura (m) que se separa el cuerpo del suelo cuando ya está tendido, para no atravesarlo.")]
        [SerializeField, Min(0f)] private float proneClearance = 0.12f;
        [Tooltip("Cuánto se doblan las rodillas al venirse abajo (grados).")]
        [SerializeField, Range(0f, 60f)] private float kneeBuckle = 28f;
        [Tooltip("Cuánto llegan a estirarse los brazos hacia delante para amortiguar el golpe (grados).")]
        [SerializeField, Range(0f, 110f)] private float armReach = 78f;
        [Tooltip("Rebote del cuerpo al golpear el suelo (grados).")]
        [SerializeField, Range(0f, 12f)] private float impactBounce = 4f;

        private const float CollapsePitch = 14f;
        private const float FallHeadLift = 20f;
        private const float BounceFrequency = 22f;
        private const float BounceDamping = 6f;

        private Animator _animator;
        private BoneState _spine;
        private BoneState _chest;
        private BoneState _upperChest;
        private BoneState _head;
        private BoneState _leftUpperArm;
        private BoneState _rightUpperArm;
        private BoneState _leftLowerArm;
        private BoneState _rightLowerArm;
        private BoneState _leftUpperLeg;
        private BoneState _rightUpperLeg;
        private BoneState _leftLowerLeg;
        private BoneState _rightLowerLeg;
        private BoneState _leftFoot;
        private BoneState _rightFoot;

        private Quaternion _visualsStartRotation;
        private Vector3 _visualsStartPosition;
        private Vector3 _worldRight;
        private float _time;
        private bool _playing;
        private bool _settled;
        private bool _ready;

        private void Awake() => Initialize();

        private void Initialize()
        {
            if (_ready) return;
            _animator = GetComponent<Animator>();
            if (motor == null) motor = GetComponentInParent<PlayerMotor>();
            if (visuals == null) visuals = transform;
            _ready = _animator != null && visuals != null && _animator.avatar != null;
        }

        /// <summary>Inicia la muerte procedural una sola vez.</summary>
        [ContextMenu("Probar muerte procedural")]
        public void Play()
        {
            if (_playing) return;
            Initialize();
            if (!_ready) return;

            _playing = true;
            _settled = false;
            _time = 0f;
            _visualsStartRotation = visuals.rotation;
            _visualsStartPosition = visuals.position;
            _worldRight = (motor != null ? motor.transform : transform).right;

            // Congelamos el clip de locomoción y apagamos todo lo que escribe sobre el esqueleto.
            _animator.speed = 0f;
            StopGameplay();
            CapturePose();
            UpdatePose(0f);
        }

        private void StopGameplay()
        {
            PlayerAnimationDriver driver = GetComponent<PlayerAnimationDriver>();
            if (driver != null) driver.enabled = false;
            PlayerFootIK footIK = GetComponent<PlayerFootIK>();
            if (footIK != null) footIK.enabled = false;
            PlayerArmIK armIK = GetComponent<PlayerArmIK>();
            if (armIK != null) armIK.enabled = false;

            if (motor == null) return;
            CharacterController controller = motor.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            motor.enabled = false;
        }

        private void CapturePose()
        {
            _spine = Capture(HumanBodyBones.Spine);
            _chest = Capture(HumanBodyBones.Chest);
            _upperChest = Capture(HumanBodyBones.UpperChest);
            _head = Capture(HumanBodyBones.Head);
            _leftUpperArm = Capture(HumanBodyBones.LeftUpperArm);
            _rightUpperArm = Capture(HumanBodyBones.RightUpperArm);
            _leftLowerArm = Capture(HumanBodyBones.LeftLowerArm);
            _rightLowerArm = Capture(HumanBodyBones.RightLowerArm);
            _leftUpperLeg = Capture(HumanBodyBones.LeftUpperLeg);
            _rightUpperLeg = Capture(HumanBodyBones.RightUpperLeg);
            _leftLowerLeg = Capture(HumanBodyBones.LeftLowerLeg);
            _rightLowerLeg = Capture(HumanBodyBones.RightLowerLeg);
            _leftFoot = Capture(HumanBodyBones.LeftFoot);
            _rightFoot = Capture(HumanBodyBones.RightFoot);
        }

        /// <summary>
        /// Guarda la rotación local de la pose congelada y los ejes de giro expresados en el espacio
        /// local del hueso. Así cada hueso puede inclinarse alrededor del eje derecho del personaje
        /// (caída frontal) sin depender de cómo esté orientado el hueso en el rig de Mixamo.
        /// </summary>
        private BoneState Capture(HumanBodyBones bone)
        {
            Transform boneTransform = _animator.GetBoneTransform(bone);
            if (boneTransform == null) return default;

            Quaternion inverseWorld = Quaternion.Inverse(boneTransform.rotation);
            return new BoneState
            {
                Bone = boneTransform,
                LocalRotation = boneTransform.localRotation,
                PitchAxis = inverseWorld * _worldRight,
                YawAxis = inverseWorld * Vector3.up
            };
        }

        private void LateUpdate()
        {
            if (!_playing || _settled) return;
            _time += Time.deltaTime;
            UpdatePose(_time);
        }

        private void UpdatePose(float t)
        {
            float impactEnd = impactDuration;
            float collapseEnd = impactEnd + collapseDuration;
            float fallEnd = collapseEnd + fallDuration;
            float settleEnd = fallEnd + settleDuration;

            float rootPitch = Sample(t, impactEnd, collapseEnd, fallEnd, settleEnd,
                0f, CollapsePitch, fallAngle, fallAngle - 2f);
            float bounce = t > fallEnd
                ? Mathf.Sin((t - fallEnd) * BounceFrequency) * Mathf.Exp(-(t - fallEnd) * BounceDamping) * impactBounce
                : 0f;
            rootPitch += bounce;

            // El cuerpo gira sobre el origen del modelo (los pies). Sólo se separa del suelo al
            // final, cuando ya está tumbado, para que el pecho y la cara no atraviesen el terreno.
            float fallProgress = Mathf.Clamp01(rootPitch / fallAngle);
            visuals.position = _visualsStartPosition + Vector3.up * (proneClearance * fallProgress * fallProgress);
            visuals.rotation = Quaternion.AngleAxis(rootPitch, _worldRight) * _visualsStartRotation;

            float spine = Sample(t, impactEnd, collapseEnd, fallEnd, settleEnd, -8f, 16f, 8f, 2f);
            float chest = Sample(t, impactEnd, collapseEnd, fallEnd, settleEnd, -4f, 10f, 4f, 0f);
            float upperChest = Sample(t, impactEnd, collapseEnd, fallEnd, settleEnd, -2f, 6f, 2f, 0f);
            float head = Sample(t, impactEnd, collapseEnd, fallEnd, settleEnd, -14f, 4f, -FallHeadLift, 10f)
                + bounce * 0.8f;

            float upperLeg = Sample(t, impactEnd, collapseEnd, fallEnd, settleEnd, 0f, -kneeBuckle, -6f, -2f);
            float lowerLeg = Sample(t, impactEnd, collapseEnd, fallEnd, settleEnd, 0f, kneeBuckle * 1.8f, 10f, 4f);
            float foot = Sample(t, impactEnd, collapseEnd, fallEnd, settleEnd, 0f, -12f, 16f, 6f);

            float upperArm = Sample(t, impactEnd, collapseEnd, fallEnd, settleEnd, 10f, -30f, -armReach, -armReach * 0.7f);
            float lowerArm = Sample(t, impactEnd, collapseEnd, fallEnd, settleEnd, 8f, -12f, -25f, -8f);
            float splay = Sample(t, impactEnd, collapseEnd, fallEnd, settleEnd, 0f, 4f, 10f, 14f);

            Apply(_spine, spine);
            Apply(_chest, chest);
            Apply(_upperChest, upperChest);
            Apply(_head, head);

            Apply(_leftUpperArm, upperArm, splay);
            Apply(_rightUpperArm, upperArm, -splay);
            Apply(_leftLowerArm, lowerArm);
            Apply(_rightLowerArm, lowerArm);

            Apply(_leftUpperLeg, upperLeg);
            Apply(_rightUpperLeg, upperLeg);
            Apply(_leftLowerLeg, lowerLeg);
            Apply(_rightLowerLeg, lowerLeg);
            Apply(_leftFoot, foot);
            Apply(_rightFoot, foot);

            // La pose final ya está aplicada: dejar de escribir huesos cada frame.
            _settled = t >= settleEnd && Mathf.Abs(bounce) < 0.01f;
        }

        /// <summary>
        /// Interpola una pista entre las cuatro fases de la muerte. Todas parten de la pose viva (0)
        /// y usan SmoothStep para que el movimiento no tenga tirones en los cambios de fase.
        /// </summary>
        private static float Sample(float t, float impactEnd, float collapseEnd, float fallEnd, float settleEnd,
            float atImpact, float atCollapse, float atFall, float atSettle)
        {
            if (t <= impactEnd)
                return Mathf.Lerp(0f, atImpact, Smooth(t / impactEnd));
            if (t <= collapseEnd)
                return Mathf.Lerp(atImpact, atCollapse, Smooth((t - impactEnd) / (collapseEnd - impactEnd)));
            if (t <= fallEnd)
                return Mathf.Lerp(atCollapse, atFall, Smooth((t - collapseEnd) / (fallEnd - collapseEnd)));
            if (t <= settleEnd)
                return Mathf.Lerp(atFall, atSettle, Smooth((t - fallEnd) / (settleEnd - fallEnd)));
            return atSettle;
        }

        private static float Smooth(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));

        private static void Apply(BoneState state, float pitch, float yaw = 0f)
        {
            if (state.Bone == null) return;
            Quaternion offset = Quaternion.AngleAxis(yaw, state.YawAxis)
                * Quaternion.AngleAxis(pitch, state.PitchAxis);
            state.Bone.localRotation = state.LocalRotation * offset;
        }

        public void Configure(PlayerMotor playerMotor) => motor = playerMotor;

        private struct BoneState
        {
            public Transform Bone;
            public Quaternion LocalRotation;
            public Vector3 PitchAxis;
            public Vector3 YawAxis;
        }
    }
}
