using System;
using Skyfall.Core;
using Skyfall.Player.CameraRig;
using Skyfall.Player.Input;
using Skyfall.Player.Movement;
using Skyfall.Survival;
using UnityEngine;

namespace Skyfall.Paintball
{
    /// <summary>
    /// Controlador de la marcadora de Paintball del jugador:
    /// - Clic izquierdo: dispara bolas de pintura con gravedad real y dispersión dinámica.
    /// - Clic derecho: apunta al hombro (zoom + menor dispersión).
    /// - R: recarga el hopper de bolas de pintura.
    /// - C: cambia entre colores de pintura.
    /// Construye automáticamente el modelo 3D estilizado de la marcadora con hopper coloreado.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PaintballShooter : MonoBehaviour
    {
        [Header("Balística")]
        [SerializeField, Min(5f)] private float muzzleSpeed = 36f;
        [SerializeField, Min(0.04f)] private float fireInterval = 0.13f;
        [SerializeField, Min(1f)] private float damagePerBall = 20f;
        [SerializeField, Range(0f, 5f)] private float hipSpreadDegrees = 1.35f;
        [SerializeField, Range(0f, 3f)] private float aimSpreadDegrees = 0.25f;

        [Header("Hopper (Cargador)")]
        [SerializeField, Min(1)] private int hopperCapacity = 40;
        [SerializeField, Min(0.2f)] private float reloadDuration = 1.35f;

        [Header("Granadas de Pintura (Paintball Royale)")]
        [SerializeField, Min(1)] private int maxGrenades = 3;
        [SerializeField, Min(1f)] private float grenadeRegenSeconds = 12f;
        [SerializeField, Min(5f)] private float grenadeThrowSpeed = 19f;

        [Header("Modelo 3D del arma")]
        [Tooltip("Prefab de la marcadora (por defecto carga PaintballArm (1) desde Resources/Paintball/PaintballArmWeapon).")]
        [SerializeField] private GameObject weaponModelPrefab;

        [Header("Agarre en tercera persona")]
        [Tooltip("Separación lateral (m) de la marcadora respecto al centro del cuerpo. Evita que el arma atraviese el pecho.")]
        [SerializeField, Min(0f)] private float gripOutwardOffset = 0.16f;
        [Tooltip("Desplazamiento frontal (m) de la marcadora para sacarla del torso.")]
        [SerializeField, Min(0f)] private float gripForwardOffset = 0.08f;
        [Tooltip("Altura extra (m) sobre la mano derecha al colocar la marcadora.")]
        [SerializeField] private float gripVerticalOffset = 0.02f;
        [Tooltip("Posición local del grip derecho dentro de la marcadora (ahí se coloca la mano).")]
        [SerializeField] private Vector3 rightGripLocal = new Vector3(0f, -0.03f, -0.07f);

        private IPlayerInputSource _input;
        private PlayerMotor _motor;
        private SurvivalStats _stats;
        private ThirdPersonCameraRig _cameraRig;
        private Camera _mainCamera;

        private int _ammo;
        private int _grenades;
        private float _grenadeRegenTimer;
        private float _grenadeThrowCooldown;
        private float _fireCooldown;
        private float _reloadTimer;
        private float _faceCameraHoldTimer;
        private float _rapidFireTimer;
        private float _speedBoostTimer;
        private int _paletteIndex;
        private Color _paintColor;
        private string _paintColorName;

        private Transform _markerRoot;
        public Transform MarkerVisual => _markerRoot;
        /// <summary>Indica si la IK de manos está sujetando la marcadora este frame.</summary>
        public bool HandIkActive { get; set; }

        /// <summary>Grip derecho en espacio local de la marcadora (lo sincroniza la IK de manos).</summary>
        public Vector3 RightGripLocal
        {
            get => rightGripLocal;
            set => rightGripLocal = value;
        }
        public void AlignMarkerToHand() => UpdateMarkerTransform(true);
        private Vector3 _handAnchor;
        private int _handAnchorFrame = -1;
        private Transform _muzzlePoint;
        private Renderer _hopperPodRenderer;
        private MaterialPropertyBlock _hopperBlock;
        private Transform _rightHandBone;
        private Vector3 _kickOffset;

        public int CurrentAmmo => _ammo;
        public int MaxAmmo => hopperCapacity;
        public int CurrentGrenades => _grenades;
        public int MaxGrenades => maxGrenades;
        public float SpeedBoostRemaining => _speedBoostTimer;
        public float RapidFireRemaining => _rapidFireTimer;
        public string ActivePowerUpLabel
        {
            get
            {
                if (_speedBoostTimer > 0f && _rapidFireTimer > 0f)
                    return $"TURBO + RÁFAGA ({Mathf.CeilToInt(Mathf.Max(_speedBoostTimer, _rapidFireTimer))}s)";
                if (_speedBoostTimer > 0f)
                    return $"TURBO ×1.45 ({Mathf.CeilToInt(_speedBoostTimer)}s)";
                if (_rapidFireTimer > 0f)
                    return $"RÁFAGA ×2 ({Mathf.CeilToInt(_rapidFireTimer)}s)";
                if (_stats != null && _stats.Shield > 0.5f)
                    return $"ESCUDO +{Mathf.CeilToInt(_stats.Shield)}";
                return string.Empty;
            }
        }
        public bool IsReloading => _reloadTimer > 0f;
        public float ReloadProgress01 => IsReloading ? 1f - Mathf.Clamp01(_reloadTimer / reloadDuration) : 1f;
        public Color PaintColor => _paintColor;
        public string PaintColorName => _paintColorName;
        public float SpreadNormalized { get; private set; }

        public event Action StateChanged;

        // --- Eventos para la interfaz (solo notificación; no alteran la lógica de disparo) ---
        /// <summary>Se dispara una vez por cada bola de pintura disparada por el jugador local.</summary>
        public event Action ShotFired;
        /// <summary>Se dispara al lanzar una granada de pintura.</summary>
        public event Action GrenadeThrown;
        public event Action ReloadStarted;
        public event Action ReloadCompleted;
        /// <summary>Power-Up aplicado. El valor es duración (s) para Speed/RapidFire, cantidad para granadas y escudo.</summary>
        public event Action<PaintPowerUpType, float> PowerUpGranted;

        /// <summary>Marcadora del jugador local de esta instancia del juego (null si no hay).</summary>
        public static PaintballShooter Local { get; private set; }

        public bool IsAiming { get; private set; }
        public float ReloadDuration => reloadDuration;
        public float GrenadeRegenSeconds => grenadeRegenSeconds;
        /// <summary>Progreso (0-1) hacia la siguiente granada regenerada; 1 si ya está al máximo.</summary>
        public float GrenadeRegenProgress01 => _grenades >= maxGrenades ? 1f : Mathf.Clamp01(_grenadeRegenTimer / Mathf.Max(0.01f, grenadeRegenSeconds));
        /// <summary>Tiempo de espera restante entre lanzamientos (0 = listo).</summary>
        public float GrenadeThrowCooldownRemaining => _grenadeThrowCooldown;
        public bool HasInfiniteAmmo => _rapidFireTimer > 0f;

        /// <summary>Reinicia munición, granadas y potenciadores (revancha).</summary>
        public void ResetLoadout()
        {
            _ammo = hopperCapacity;
            _grenades = Mathf.Min(2, maxGrenades);
            _grenadeRegenTimer = 0f;
            _grenadeThrowCooldown = 0f;
            _reloadTimer = 0f;
            _rapidFireTimer = 0f;
            _speedBoostTimer = 0f;
            if (_motor != null) _motor.SpeedMultiplier = 1f;
            StateChanged?.Invoke();
        }

        /// <summary>Garantiza que el jugador activo tenga su marcadora lista aunque la escena no haya sido regenerada.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoAttachOnSceneLoad()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnAnySceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnAnySceneLoaded;
            AttachToActivePlayer();
        }

        private static void OnAnySceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            AttachToActivePlayer();
        }

        public static PaintballShooter AttachToActivePlayer()
        {
            PlayerMotor motor = FindAnyObjectByType<PlayerMotor>();
            if (motor == null) return null;

            var shooter = motor.GetComponent<PaintballShooter>();
            if (shooter == null)
                shooter = motor.gameObject.AddComponent<PaintballShooter>();
            return shooter;
        }

        private void Awake()
        {
            Local = this;
            _ammo = hopperCapacity;
            _grenades = Mathf.Min(2, maxGrenades);
            _hopperBlock = new MaterialPropertyBlock();
            _motor = GetComponent<PlayerMotor>();
            _stats = GetComponent<SurvivalStats>();
            _input = GetComponent<IPlayerInputSource>();

            SetPaletteIndex(0);
        }

        private void Start()
        {
            PaintSplatManager.Ensure();
            ResolveCamera();
            BuildMarkerVisual();
            StateChanged?.Invoke();
        }

        private void OnDisable()
        {
            if (_motor != null)
            {
                _motor.ForceFaceViewDirection = false;
                _motor.SpeedMultiplier = 1f;
            }
            if (_markerRoot != null) _markerRoot.gameObject.SetActive(false);
        }

        public void GrantSpeedBoost(float duration = 7f)
        {
            _speedBoostTimer = Mathf.Max(_speedBoostTimer, duration);
            if (_motor != null) _motor.SpeedMultiplier = 1.45f;
            PowerUpGranted?.Invoke(PaintPowerUpType.SpeedBoost, duration);
            StateChanged?.Invoke();
        }

        public void GrantRapidFire(float duration = 7f)
        {
            _rapidFireTimer = Mathf.Max(_rapidFireTimer, duration);
            _ammo = hopperCapacity;
            _reloadTimer = 0f;
            PowerUpGranted?.Invoke(PaintPowerUpType.RapidFire, duration);
            StateChanged?.Invoke();
        }

        public void GrantGrenades(int count = 2)
        {
            int before = _grenades;
            _grenades = Mathf.Min(maxGrenades, _grenades + Mathf.Max(1, count));
            PowerUpGranted?.Invoke(PaintPowerUpType.GrenadePack, _grenades - before);
            StateChanged?.Invoke();
        }

        public void GrantPaintShield(float amount = 40f)
        {
            if (_stats != null) _stats.AddShield(amount);
            PowerUpGranted?.Invoke(PaintPowerUpType.PaintShield, amount);
            StateChanged?.Invoke();
        }

        private void OnEnable()
        {
            if (_markerRoot != null) _markerRoot.gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            if (Local == this) Local = null;
            if (_markerRoot != null) Destroy(_markerRoot.gameObject);
        }

        public void SetCustomColor(Color color, string label = "Equipo")
        {
            _paintColor = color;
            _paintColor.a = 1f;
            _paintColorName = label;
            TintHopper();
            StateChanged?.Invoke();
        }

        private void SetPaletteIndex(int index)
        {
            _paletteIndex = ((index % PaintSplatManager.Palette.Length) + PaintSplatManager.Palette.Length) % PaintSplatManager.Palette.Length;
            _paintColor = PaintSplatManager.Palette[_paletteIndex];
            _paintColorName = PaintSplatManager.PaletteNames[_paletteIndex];
            TintHopper();
            StateChanged?.Invoke();
        }

        private void Update()
        {
            if (_stats != null && _stats.IsDead)
            {
                if (_motor != null) _motor.ForceFaceViewDirection = false;
                return;
            }

            if (_input == null) _input = GetComponent<IPlayerInputSource>();
            if (_input == null) return;
            ResolveCamera();

            _fireCooldown = Mathf.Max(0f, _fireCooldown - Time.deltaTime);
            _grenadeThrowCooldown = Mathf.Max(0f, _grenadeThrowCooldown - Time.deltaTime);

            // Regeneración pasiva de granadas de pintura
            if (_grenades < maxGrenades)
            {
                _grenadeRegenTimer += Time.deltaTime;
                if (_grenadeRegenTimer >= grenadeRegenSeconds)
                {
                    _grenadeRegenTimer = 0f;
                    _grenades++;
                    StateChanged?.Invoke();
                }
            }
            else
            {
                _grenadeRegenTimer = 0f;
            }

            // Temporizadores de Power-Ups (Paintball Royale)
            if (_speedBoostTimer > 0f)
            {
                _speedBoostTimer = Mathf.Max(0f, _speedBoostTimer - Time.deltaTime);
                if (_motor != null) _motor.SpeedMultiplier = _speedBoostTimer > 0f ? 1.45f : 1f;
            }
            if (_rapidFireTimer > 0f)
                _rapidFireTimer = Mathf.Max(0f, _rapidFireTimer - Time.deltaTime);

            if (_input.CyclePaintColorPressed)
                SetPaletteIndex(_paletteIndex + 1);

            if (_input.ThrowGrenadePressed && _grenadeThrowCooldown <= 0f && _grenades > 0)
                ThrowPaintGrenade();

            if (IsReloading)
            {
                _reloadTimer -= Time.deltaTime;
                if (_reloadTimer <= 0f)
                {
                    _reloadTimer = 0f;
                    _ammo = hopperCapacity;
                    ReloadCompleted?.Invoke();
                    StateChanged?.Invoke();
                }
            }
            else if (_input.ReloadPressed && _ammo < hopperCapacity)
            {
                BeginReload();
            }

            bool aiming = _input.AimHeld;
            IsAiming = aiming;
            bool wantsFire = _input.FirePressed || (_input.FireHeld && _fireCooldown <= 0f);

            if (aiming || wantsFire)
                _faceCameraHoldTimer = 0.45f;
            else
                _faceCameraHoldTimer = Mathf.Max(0f, _faceCameraHoldTimer - Time.deltaTime);

            if (_motor != null)
                _motor.ForceFaceViewDirection = _faceCameraHoldTimer > 0f;

            float moveFactor = _motor != null ? _motor.NormalizedMoveSpeed : 0f;
            SpreadNormalized = Mathf.Clamp01(Mathf.Lerp(0.35f + moveFactor * 0.65f, 0.08f + moveFactor * 0.18f, aiming ? 1f : 0f));

            if (wantsFire && _fireCooldown <= 0f)
            {
                if (IsReloading) return;
                if (_ammo <= 0)
                {
                    BeginReload();
                    return;
                }

                FirePaintball(aiming);
            }
        }

        private void LateUpdate()
        {
            UpdateMarkerTransform(false);
        }

        private void BeginReload()
        {
            if (IsReloading || _ammo >= hopperCapacity) return;
            _reloadTimer = reloadDuration;
            PaintSplatManager.Ensure().PlayReloadSound(transform.position + Vector3.up * 1.3f);
            ReloadStarted?.Invoke();
            StateChanged?.Invoke();
        }

        private void FirePaintball(bool aiming)
        {
            foreach (Animator animator in GetComponentsInChildren<Animator>(false))
            {
                foreach (AnimatorControllerParameter parameter in animator.parameters)
                    if (parameter.name == "Fire" && parameter.type == AnimatorControllerParameterType.Trigger)
                    {
                        animator.SetTrigger("Fire");
                        break;
                    }
            }
            float currentInterval = _rapidFireTimer > 0f ? fireInterval * 0.48f : fireInterval;
            _fireCooldown = currentInterval;
            if (_rapidFireTimer <= 0f)
                _ammo = Mathf.Max(0, _ammo - 1);

            Vector3 spawnOrigin = GetMuzzleWorldPosition();
            Vector3 aimPoint = ResolveAimTargetPoint(spawnOrigin);
            Vector3 direction = (aimPoint - spawnOrigin).normalized;
            if (direction.sqrMagnitude < 0.001f)
                direction = _mainCamera != null ? _mainCamera.transform.forward : transform.forward;

            float spreadDeg = aiming ? aimSpreadDegrees : hipSpreadDegrees;
            if (_motor != null) spreadDeg += _motor.NormalizedMoveSpeed * (aiming ? 0.25f : 0.85f);

            Vector2 circle = UnityEngine.Random.insideUnitCircle * spreadDeg;
            Quaternion spreadRot = Quaternion.Euler(circle.y, circle.x, 0f);
            Vector3 finalDir = (Quaternion.LookRotation(direction) * spreadRot) * Vector3.forward;
            Vector3 velocity = finalDir * muzzleSpeed;

            PaintSplatManager.Ensure().PlayFireSound(spawnOrigin);
            _kickOffset = new Vector3(0f, 0.012f, -0.055f);

            if (_cameraRig != null)
            {
                float recoilScale = aiming ? 0.55f : 1f;
                _cameraRig.AddRecoil(0.55f * recoilScale, UnityEngine.Random.Range(-0.22f, 0.22f) * recoilScale);
            }

            if (OnlineRoom.Active && OnlinePlayer.Local != null)
            {
                OnlinePlayer.Local.FireNetworkPaintball(spawnOrigin, velocity, _paintColor, damagePerBall);
            }
            else
            {
                PaintballProjectile.Spawn(
                    spawnOrigin,
                    velocity,
                    _paintColor,
                    damagePerBall,
                    gameObject,
                    0UL,
                    isAuthoritative: true,
                    isLocalShooter: true);
            }

            ShotFired?.Invoke();
            if (_ammo == 0) BeginReload();
            else StateChanged?.Invoke();
        }

        private void ThrowPaintGrenade()
        {
            _grenades = Mathf.Max(0, _grenades - 1);
            _grenadeThrowCooldown = 0.65f;
            _faceCameraHoldTimer = 0.55f;
            GrenadeThrown?.Invoke();

            Vector3 origin = GetMuzzleWorldPosition() + Vector3.up * 0.12f;
            Vector3 forward = _mainCamera != null ? _mainCamera.transform.forward : transform.forward;
            Vector3 throwVelocity = (forward + Vector3.up * 0.24f).normalized * grenadeThrowSpeed;

            PaintSplatManager.Ensure().PlayFireSound(origin);

            if (OnlineRoom.Active && OnlinePlayer.Local != null)
            {
                OnlinePlayer.Local.ThrowNetworkPaintGrenade(origin, throwVelocity, _paintColor);
            }
            else
            {
                PaintGrenade.Spawn(
                    origin,
                    throwVelocity,
                    _paintColor,
                    gameObject,
                    0UL,
                    isAuthoritative: true,
                    isLocalThrower: true);
            }

            StateChanged?.Invoke();
        }

        private Vector3 GetMuzzleWorldPosition()
        {
            if (_muzzlePoint != null && _markerRoot != null && _markerRoot.gameObject.activeInHierarchy)
                return _muzzlePoint.position;

            if (_mainCamera != null && _cameraRig != null && _cameraRig.IsFirstPerson)
                return _mainCamera.transform.TransformPoint(new Vector3(0.24f, -0.18f, 0.55f));

            return transform.position + Vector3.up * 1.32f + transform.right * 0.24f + transform.forward * 0.48f;
        }

        private Vector3 ResolveAimTargetPoint(Vector3 muzzleOrigin)
        {
            if (_mainCamera == null)
                return muzzleOrigin + transform.forward * 50f;

            Ray ray = _mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit[] hits = Physics.RaycastAll(ray, 160f, ~0, QueryTriggerInteraction.Ignore);

            float closest = float.MaxValue;
            Vector3 targetPoint = ray.GetPoint(80f);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;
                if (col.transform == transform || col.transform.IsChildOf(transform)) continue;
                // Evita disparar hacia atrás si hay un obstáculo pegado a la espalda de la cámara en 3ª persona
                if (hits[i].distance < 1.1f && (_cameraRig == null || !_cameraRig.IsFirstPerson)) continue;

                if (hits[i].distance < closest)
                {
                    closest = hits[i].distance;
                    targetPoint = hits[i].point;
                }
            }

            // Compensación ligera de caída parabólica a media distancia para que la mira se sienta precisa
            float dist = Vector3.Distance(muzzleOrigin, targetPoint);
            float flightTime = dist / Mathf.Max(1f, muzzleSpeed);
            float dropCompensation = 0.32f * Mathf.Abs(Physics.gravity.y) * flightTime * flightTime;
            return targetPoint + Vector3.up * Mathf.Min(dropCompensation, 2.2f);
        }

        private void ResolveCamera()
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_cameraRig == null && _mainCamera != null)
                _cameraRig = _mainCamera.GetComponent<ThirdPersonCameraRig>();
        }

        private void ResolveRightHand()
        {
            if (_rightHandBone != null && _rightHandBone.gameObject.activeInHierarchy) return;
            _rightHandBone = null;

            Animator[] animators = GetComponentsInChildren<Animator>(false);
            for (int i = 0; i < animators.Length; i++)
            {
                Animator anim = animators[i];
                if (anim == null || !anim.gameObject.activeInHierarchy || anim.avatar == null) continue;
                Transform hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
                if (hand != null)
                {
                    _rightHandBone = hand;
                    return;
                }
            }
        }

        private void UpdateMarkerTransform(bool captureAnchor)
        {
            if (_markerRoot == null) return;

            _kickOffset = Vector3.Lerp(_kickOffset, Vector3.zero, 1f - Mathf.Exp(-20f * Time.deltaTime));
            float reloadTilt = IsReloading ? Mathf.Sin(ReloadProgress01 * Mathf.PI) * 28f : 0f;

            // En primera persona anclamos la marcadora al rincón inferior derecho de la cámara (estilo FPS de paintball)
            if (_cameraRig != null && _cameraRig.IsFirstPerson && _mainCamera != null)
            {
                Vector3 localPos = Vector3.Lerp(
                    new Vector3(0.26f, -0.24f, 0.46f),
                    new Vector3(0.0f, -0.19f, 0.40f),
                    _cameraRig.AimBlend) + _kickOffset;

                _markerRoot.position = _mainCamera.transform.TransformPoint(localPos);
                _markerRoot.rotation = _mainCamera.transform.rotation * Quaternion.Euler(-reloadTilt, 0f, reloadTilt * 0.5f);
                return;
            }

            // En tercera persona colocamos la marcadora junto a la mano derecha orientada hacia adelante
            ResolveRightHand();
            Vector3 aimForward = _mainCamera != null && _faceCameraHoldTimer > 0f
                ? _mainCamera.transform.forward
                : transform.forward;

            Quaternion markerRotation = aimForward.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(aimForward, Vector3.up) * Quaternion.Euler(-reloadTilt, 0f, 0f)
                : _markerRoot.rotation;

            // La IK de manos coloca la mano justo en el grip de la marcadora. Para no duplicar la
            // separación (el arma se alejaría de las manos) usamos siempre la posición de la mano
            // capturada antes de la IK y descontamos el offset del grip.
            Vector3 gripClearance = transform.right * gripOutwardOffset
                                    + transform.forward * gripForwardOffset
                                    + Vector3.up * gripVerticalOffset;
            if (!HandIkActive) gripClearance = Vector3.zero;

            if (_rightHandBone != null)
            {
                if (captureAnchor)
                {
                    _handAnchor = _rightHandBone.position;
                    _handAnchorFrame = Time.frameCount;
                }

                Vector3 anchor = _handAnchorFrame == Time.frameCount
                    ? _handAnchor
                    : _rightHandBone.position;

                _markerRoot.position = anchor
                                     - markerRotation * rightGripLocal
                                     + gripClearance
                                     + transform.TransformVector(_kickOffset);
            }
            else
            {
                _markerRoot.position = transform.position
                                     + Vector3.up * 1.18f
                                     + transform.right * (0.25f + gripOutwardOffset)
                                     + transform.forward * (0.28f + gripForwardOffset)
                                     + Vector3.up * gripVerticalOffset
                                     + transform.TransformVector(_kickOffset);
            }

            _markerRoot.rotation = markerRotation;
        }

        public static GameObject CreateMarkerVisualHierarchy(out Transform muzzle, out Renderer hopperRenderer, GameObject customPrefab = null)
        {
            GameObject prefab = customPrefab != null
                ? customPrefab
                : Resources.Load<GameObject>("Paintball/PaintballArmWeapon");

            if (prefab != null)
            {
                GameObject instance = Instantiate(prefab);
                instance.name = "PaintballMarkerVisual";

                // Garantizamos que ningún sub-mesh tenga colisionadores ni prefijo que se tiña por impacto al jugador
                foreach (Collider col in instance.GetComponentsInChildren<Collider>(true))
                    Destroy(col);

                foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.gameObject.name.StartsWith("PaintballMarker"))
                        r.gameObject.name = "PaintballMarker_" + r.gameObject.name;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }

                muzzle = FindDeepChild(instance.transform, "Muzzle");
                if (muzzle == null)
                {
                    var muzzleGo = new GameObject("Muzzle");
                    muzzleGo.transform.SetParent(instance.transform, false);
                    muzzleGo.transform.localPosition = new Vector3(0f, 0.03f, 0.34f);
                    muzzle = muzzleGo.transform;
                }

                Transform indicator = FindDeepChild(instance.transform, "PaintballMarkerColorPod");
                hopperRenderer = indicator != null ? indicator.GetComponent<Renderer>() : null;
                return instance;
            }

            // Respaldo procedural si aún no se generó el prefab en Resources
            var root = new GameObject("PaintballMarkerVisual");
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            var darkBody = new Material(lit) { name = "MarkerBody" };
            SetMatColor(darkBody, new Color(0.13f, 0.16f, 0.19f, 1f), 0.65f, 0.35f);

            var chromeBarrel = new Material(lit) { name = "MarkerBarrel" };
            SetMatColor(chromeBarrel, new Color(0.62f, 0.68f, 0.72f, 1f), 0.82f, 0.75f);

            var hopperMat = new Material(lit) { name = "MarkerHopper", enableInstancing = true };
            SetMatColor(hopperMat, PaintSplatManager.Palette[0], 0.75f, 0.05f);

            CreatePart("Body", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0f, 0.04f), Quaternion.identity, new Vector3(0.055f, 0.075f, 0.24f), darkBody);
            CreatePart("Grip", PrimitiveType.Cube, root.transform,
                new Vector3(0f, -0.075f, -0.02f), Quaternion.Euler(16f, 0f, 0f), new Vector3(0.042f, 0.11f, 0.05f), darkBody);
            CreatePart("Barrel", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, 0.015f, 0.28f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.028f, 0.16f, 0.028f), chromeBarrel);
            CreatePart("AirTank", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, -0.06f, -0.14f), Quaternion.Euler(82f, 0f, 0f), new Vector3(0.058f, 0.095f, 0.058f), darkBody);
            CreatePart("FeedNeck", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, 0.055f, 0.05f), Quaternion.identity, new Vector3(0.03f, 0.03f, 0.03f), chromeBarrel);

            GameObject hopper = CreatePart("PaintballMarkerHopper", PrimitiveType.Sphere, root.transform,
                new Vector3(0f, 0.115f, 0.03f), Quaternion.identity, new Vector3(0.11f, 0.085f, 0.16f), hopperMat);
            hopperRenderer = hopper.GetComponent<Renderer>();

            var fallbackMuzzle = new GameObject("Muzzle");
            fallbackMuzzle.transform.SetParent(root.transform, false);
            fallbackMuzzle.transform.localPosition = new Vector3(0f, 0.015f, 0.45f);
            muzzle = fallbackMuzzle.transform;

            return root;
        }

        private static Transform FindDeepChild(Transform parent, string targetName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == targetName || child.name == "PaintballMarker_" + targetName)
                    return child;
                Transform nested = FindDeepChild(child, targetName);
                if (nested != null) return nested;
            }
            return null;
        }

        private void BuildMarkerVisual()
        {
            if (_markerRoot != null) return;
            GameObject marker = CreateMarkerVisualHierarchy(out _muzzlePoint, out _hopperPodRenderer, weaponModelPrefab);
            _markerRoot = marker.transform;
            TintHopper();
        }

        private void TintHopper()
        {
            if (_hopperPodRenderer == null) return;
            if (_hopperBlock == null) _hopperBlock = new MaterialPropertyBlock();

            _hopperPodRenderer.GetPropertyBlock(_hopperBlock);
            _hopperBlock.SetColor("_BaseColor", _paintColor);
            _hopperBlock.SetColor("_Color", _paintColor);
            _hopperBlock.SetColor("_EmissionColor", _paintColor * 0.65f);
            _hopperPodRenderer.SetPropertyBlock(_hopperBlock);
        }

        private static GameObject CreatePart(string partName, PrimitiveType primitive, Transform parent,
            Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat)
        {
            GameObject part = GameObject.CreatePrimitive(primitive);
            part.name = "PaintballMarker_" + partName;
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localRotation = localRot;
            part.transform.localScale = localScale;

            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return part;
        }

        private static void SetMatColor(Material mat, Color col, float smoothness, float metallic)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        }
    }
}
