using Skyfall.Player.CameraRig;
using Skyfall.Player.Movement;
using UnityEngine;

namespace Skyfall.Paintball
{
    /// <summary>
    /// Alinea las manos, el torso superior y la mirada de Lyra Vance con la marcadora de paintball y el ángulo de cámara.
    /// </summary>
    [DefaultExecutionOrder(2000)]
    [RequireComponent(typeof(Animator))]
    public sealed class TutorialShooterAvatar : MonoBehaviour
    {
        [SerializeField] private PaintballShooter shooter;
        [SerializeField] private SkinnedMeshRenderer body;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private bool normalizeLegacyVisual = false;
        [SerializeField] private Vector3 leftGrip = new Vector3(-0.045f, -0.03f, 0.17f);
        [SerializeField] private Vector3 rightGrip = new Vector3(0f, -0.03f, -0.07f);

        [Header("Apuntado procedural (Look & Spine Pitch)")]
        [SerializeField, Range(0f, 1f)] private float aimLookWeight = 0.72f;
        [SerializeField, Range(0f, 1f)] private float aimBodyPitchWeight = 0.42f;
        [SerializeField, Range(0f, 1f)] private float aimHeadWeight = 0.85f;

        private Animator _animator;
        private ThirdPersonCameraRig _cameraRig;
        private Camera _mainCamera;
        private bool _normalized;
        private float _ikBlend;
        private float _lookBlend;

        public bool NormalizeLegacyVisual
        {
            get => normalizeLegacyVisual;
            set => normalizeLegacyVisual = value;
        }

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (shooter == null) shooter = GetComponentInParent<PaintballShooter>();
            if (motor == null) motor = GetComponentInParent<PlayerMotor>();
            if (body == null) body = GetComponentInChildren<SkinnedMeshRenderer>();
            if (body != null) body.updateWhenOffscreen = true;
        }

        private void LateUpdate()
        {
            if (!normalizeLegacyVisual || motor == null || body == null) return;
            if (!_normalized)
            {
                float height = body.bounds.size.y;
                if (height < 0.01f) return;
                transform.localScale *= Mathf.Clamp(1.75f / height, 0.00001f, 10f);
                _normalized = true;
            }

            Bounds bounds = body.bounds;
            Vector3 targetCenter = motor.transform.position + Vector3.up * bounds.extents.y;
            Vector3 offset = bounds.center - transform.position;
            transform.position = targetCenter - offset;
        }

        private void OnAnimatorIK(int layerIndex)
        {
            // Evita ejecutar dos veces cuando el Animator tiene capa de torso superior con IK Pass
            if (layerIndex != 0) return;
            if (_animator == null || shooter == null || !_animator.isHuman) return;

            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_cameraRig == null && _mainCamera != null)
                _cameraRig = _mainCamera.GetComponent<ThirdPersonCameraRig>();

            float dt = Time.deltaTime > 0f ? Time.deltaTime : 0.02f;
            bool sliding = motor != null && (motor.IsSliding || motor.IsDiving);
            bool fullBodyMotion = sliding || (motor != null && (motor.IsSprinting || !motor.IsGrounded));
            bool reloading = shooter.IsReloading;
            bool facingAim = motor != null && (motor.FaceViewDirection || motor.ForceFaceViewDirection);

            // LookAt IK suave hacia el punto donde mira la cámara
            float targetLook = (!fullBodyMotion && _mainCamera != null) ? (facingAim ? aimLookWeight : aimLookWeight * 0.45f) : 0f;
            _lookBlend = Mathf.Lerp(_lookBlend, targetLook, 1f - Mathf.Exp(-12f * dt));
            if (_lookBlend > 0.01f && _mainCamera != null)
            {
                Vector3 lookTarget = _mainCamera.transform.position + _mainCamera.transform.forward * 25f;
                float bodyPitch = facingAim ? aimBodyPitchWeight : 0.12f;
                _animator.SetLookAtWeight(_lookBlend, bodyPitch, aimHeadWeight, 0.5f, 0.65f);
                _animator.SetLookAtPosition(lookTarget);
            }
            else
            {
                _animator.SetLookAtWeight(0f);
            }

            Transform marker = shooter.MarkerVisual;
            bool canGrip = marker != null && marker.gameObject.activeInHierarchy && !fullBodyMotion;
            float targetIk = canGrip ? 1f : 0f;
            _ikBlend = Mathf.Lerp(_ikBlend, targetIk, 1f - Mathf.Exp(-14f * dt));

            // Colocamos la marcadora antes de escribir la IK de manos: usamos la mano en su pose
            // animada y descontamos el offset del grip para que no se duplique la separación.
            shooter.RightGripLocal = rightGrip;
            shooter.HandIkActive = _ikBlend >= 0.01f && marker != null;
            shooter.AlignMarkerToHand();
            marker = shooter.MarkerVisual;

            if (_ikBlend < 0.01f || marker == null)
            {
                _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
                _animator.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
                _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
                _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
                return;
            }

            float leftWeight = reloading ? _ikBlend * 0.35f : _ikBlend;
            Quaternion rightHandRot = Quaternion.LookRotation(marker.forward, marker.right);
            Quaternion leftHandRot = Quaternion.LookRotation(marker.forward, -marker.right);

            _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, _ikBlend);
            _animator.SetIKRotationWeight(AvatarIKGoal.RightHand, _ikBlend * 0.65f);
            _animator.SetIKPosition(AvatarIKGoal.RightHand, marker.TransformPoint(rightGrip));
            _animator.SetIKRotation(AvatarIKGoal.RightHand, rightHandRot);

            _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, leftWeight);
            _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, leftWeight * 0.55f);
            _animator.SetIKPosition(AvatarIKGoal.LeftHand, marker.TransformPoint(leftGrip));
            _animator.SetIKRotation(AvatarIKGoal.LeftHand, leftHandRot);
        }
    }
}
