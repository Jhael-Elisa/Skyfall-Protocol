using Skyfall.Player.Movement;
using UnityEngine;

namespace Skyfall.Player.Animation
{
    /// <summary>
    /// Ajustes procedurales sobre los clips de Mixamo:
    /// - Foot IK: cada pie apoyado se engancha al suelo real (SphereCast), se orienta según la
    ///   pendiente y las caderas bajan lo necesario para que la pierna alcance el terreno.
    /// - Carril de piernas al correr: cada pierna se mantiene en su carril lateral y la pelvis se
    ///   estabiliza, de modo que el sprint avanza con las piernas adelante/atrás y la cadera quieta.
    /// - Nivelado del torso: el balanceo lateral residual se cancela en la columna, de modo que el
    ///   pecho y la cabeza se mantienen estables sin forzar la postura del clip.
    /// - Al correr se recorta la inclinación frontal excesiva y se calma el vaivén de la cabeza.
    ///   El andar queda intacto: todas estas correcciones sólo se activan a velocidad de carrera.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerFootIK : MonoBehaviour
    {
        private const int Left = 0;
        private const int Right = 1;

        [SerializeField] private PlayerMotor motor;

        [Header("Sondeo del terreno")]
        [Tooltip("Capas que cuentan como suelo. La capa del propio personaje se excluye automáticamente.")]
        [SerializeField] private LayerMask groundMask = ~0;
        [Tooltip("Desnivel máximo (m) que el pie puede subir o bajar para adaptarse al terreno.")]
        [SerializeField, Min(0f)] private float maxStepHeight = 0.4f;
        [SerializeField, Min(0.01f)] private float probeRadius = 0.05f;

        [Header("Ajuste")]
        [Tooltip("Altura (m) desde la que el pie se considera apoyado y se engancha al suelo.")]
        [SerializeField, Min(0f)] private float plantThreshold = 0.06f;
        [Tooltip("Altura (m) sobre el umbral donde el enganche desaparece (pierna en el aire).")]
        [SerializeField, Min(0.01f)] private float plantFade = 0.12f;
        [Tooltip("Velocidad de suavizado del enganche (más alto = más rígido).")]
        [SerializeField, Min(1f)] private float smoothing = 14f;
        [Tooltip("Cuánto pueden bajar las caderas para que la pierna llegue al suelo.")]
        [SerializeField, Min(0f)] private float maxHipDrop = 0.3f;
        [Tooltip("Orienta la planta del pie según la pendiente del terreno.")]
        [SerializeField] private bool rotateFeetToSlope = true;

        [Header("Carril de las piernas")]
        [Tooltip("Distancia lateral (m) del pie respecto a la cadera al correr. Mantiene cada pierna en su carril.")]
        [SerializeField, Range(0f, 0.2f)] private float stanceWidth = 0.01f;
        [Tooltip("Cuánto tarda el carril en aplicarse o soltarse.")]
        [SerializeField, Min(1f)] private float stanceResponse = 9f;

        [Header("Nivelado del torso")]
        [Tooltip("Aplica también las correcciones de tronco/cadera a personajes Humanoid. " +
                 "Estaban calibradas para el rig Generic antiguo: en Humanoid pueden doblar el cuerpo. " +
                 "Déjalo desactivado para usar los clips del Shooter Pack tal cual.")]
        [SerializeField] private bool torsoCorrectionsOnHumanoid = false;
        [Tooltip("Cuánto se cancela el balanceo lateral del tronco (0 = como el clip, 1 = torso recto).")]
        [SerializeField, Range(0f, 1f)] private float torsoLeveling = 0.7f;

        [Header("Sólo al correr")]
        [Tooltip("Inclinación máxima (grados) del tronco al correr. El exceso se corrige en la columna.")]
        [SerializeField, Range(0f, 30f)] private float maxRunLean = 8f;
        [Tooltip("Cuánto se calma el vaivén propio de la cabeza al correr (0 = como el clip, 1 = quieta).")]
        [SerializeField, Range(0f, 1f)] private float headMotionDamping = 0.5f;
        [Tooltip("Velocidad con la que se calcula la referencia de la cabeza (baja = referencia más estable).")]
        [SerializeField, Min(0.1f)] private float headMotionResponse = 2.5f;
        [Tooltip("Cuánto se frena el giro y el balanceo de la cadera y del cuerpo al correr (0 = como el clip, 1 = fijos).")]
        [SerializeField, Range(0f, 1f)] private float hipsStabilization = 0.75f;

        private Animator _animator;
        private Transform _spine;
        private Transform _chest;
        private Transform _upperChest;
        private Transform _head;
        private Transform _hips;
        private readonly Transform[] _feet = new Transform[2];
        private readonly Transform[] _upperLegs = new Transform[2];
        private readonly float[] _soleOffset = new float[2];
        private readonly float[] _weight = new float[2];
        private readonly Vector3[] _targetPosition = new Vector3[2];
        private readonly Quaternion[] _targetRotation = new Quaternion[2];
        private readonly bool[] _hasTarget = new bool[2];
        private readonly Vector3[] _stanceFoot = new Vector3[2];

        private int _layers;
        private float _hipDrop;
        private float _torsoBlend;
        private float _runBlend;
        private float _headBlend;
        private Quaternion _headSmooth;
        private Quaternion _hipsDelta = Quaternion.identity;
        private Vector3 _hipsPivot;
        private bool _headSmoothReady;
        private bool _ready;
        private bool _useTorsoCorrections;

        private float NormalizedSpeed => motor != null ? motor.NormalizedMoveSpeed : 0f;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (motor == null) motor = GetComponentInParent<PlayerMotor>();
            int ignoreMask = (1 << gameObject.layer) | (motor != null ? (1 << motor.gameObject.layer) : 0);
            _layers = groundMask.value & ~ignoreMask;
        }

        private void Start() => Initialize();

        private void Initialize()
        {
            if (_ready || _animator == null || _animator.avatar == null) return;
            _hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
            _spine = _animator.GetBoneTransform(HumanBodyBones.Spine);
            _chest = _animator.GetBoneTransform(HumanBodyBones.Chest);
            _upperChest = _animator.GetBoneTransform(HumanBodyBones.UpperChest);
            _head = _animator.GetBoneTransform(HumanBodyBones.Head);
            _feet[Left] = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            _feet[Right] = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
            _upperLegs[Left] = _animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            _upperLegs[Right] = _animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            if (_hips == null || _feet[Left] == null || _feet[Right] == null) return;

            for (int i = 0; i < 2; i++) _soleOffset[i] = MeasureSoleOffset(_feet[i]);

            Avatar avatar = _animator.avatar;
            bool humanoid = avatar != null && avatar.isValid && avatar.isHuman;
            _useTorsoCorrections = !humanoid || torsoCorrectionsOnHumanoid;

            _ready = true;
        }

        /// <summary>Distancia entre el hueso del pie y la planta cuando el personaje está apoyado.</summary>
        private float MeasureSoleOffset(Transform foot)
        {
            Vector3 origin = foot.position + Vector3.up * 0.35f;
            if (Physics.SphereCast(origin, probeRadius, Vector3.down, out RaycastHit hit, 1.2f, _layers,
                    QueryTriggerInteraction.Ignore))
                return Mathf.Clamp(foot.position.y - hit.point.y, 0.02f, 0.25f);
            return 0.08f;
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0) return;
            if (!_ready) Initialize();
            if (!_ready) return;

            float deltaTime = Time.deltaTime > 0f ? Time.deltaTime : 0.02f;
            float blend = 1f - Mathf.Exp(-smoothing * deltaTime);

            bool sliding = motor != null && (motor.IsSliding || motor.IsDiving);
            if (!sliding && _useTorsoCorrections)
            {
                LevelTorso(deltaTime);
                DampHead(deltaTime);
                StabilizeHips();
                ApplyStance();
            }
            else
            {
                _hipsDelta = Quaternion.identity;
                _stanceFoot[Left] = _feet[Left].position;
                _stanceFoot[Right] = _feet[Right].position;
            }

            bool grounded = (motor == null || motor.IsGrounded) && !sliding;
            float lowestGap = float.PositiveInfinity;

            for (int i = 0; i < 2; i++)
            {
                AvatarIKGoal goal = i == Left ? AvatarIKGoal.LeftFoot : AvatarIKGoal.RightFoot;

                // En el aire no hay suelo que enganchar: se apaga el peso sin gastar dos SphereCast.
                if (!grounded)
                {
                    _hasTarget[i] = false;
                    _weight[i] = Mathf.Lerp(_weight[i], 0f, blend);
                    ApplyFoot(goal, i);
                    continue;
                }

                // Posición del hueso ya con la apertura de piernas aplicada (la caché de transforms
                // todavía no refleja la rotación hecha en ApplyStance).
                Vector3 footPosition = _stanceFoot[i];

                RaycastHit hit;
                bool hasGround = Physics.SphereCast(footPosition + Vector3.up * maxStepHeight, probeRadius,
                    Vector3.down, out hit, maxStepHeight * 2f, _layers, QueryTriggerInteraction.Ignore);
                float gap = hasGround ? footPosition.y - hit.point.y : float.PositiveInfinity;

                if (hasGround && Mathf.Abs(gap) <= maxStepHeight)
                {
                    // Sólo enganchamos el pie cuando está cerca del suelo: el pie en el aire
                    // conserva el arco natural del clip.
                    float plant = Mathf.Clamp01(1f - (gap - plantThreshold) / plantFade);

                    Vector3 target = hit.point + Vector3.up * _soleOffset[i];
                    _targetPosition[i] = _hasTarget[i] && _weight[i] > 0.01f
                        ? Vector3.Lerp(_targetPosition[i], target, blend)
                        : target;
                    _targetRotation[i] = rotateFeetToSlope
                        ? AlignToSlope(goal, hit.normal)
                        : _animator.GetIKRotation(goal);
                    _hasTarget[i] = true;
                    _weight[i] = Mathf.Lerp(_weight[i], plant, blend);

                    if (plant > 0.5f)
                        lowestGap = Mathf.Min(lowestGap, Mathf.Max(0f, footPosition.y - _targetPosition[i].y));
                }
                else
                {
                    _hasTarget[i] = false;
                    _weight[i] = Mathf.Lerp(_weight[i], 0f, blend);
                }

                ApplyFoot(goal, i);
            }

            // Si el suelo queda por debajo del pie apoyado, bajamos las caderas para que la pierna
            // llegue (bajadas, bordes, escalones). Nunca sube al personaje.
            float dropTarget = float.IsPositiveInfinity(lowestGap) ? 0f : Mathf.Clamp(lowestGap, 0f, maxHipDrop);
            _hipDrop = Mathf.Lerp(_hipDrop, dropTarget, blend);
            if (_hipDrop > 0.0005f) _animator.bodyPosition += Vector3.down * _hipDrop;
        }

        /// <summary>
        /// Nivela el tronco sobre el eje de avance. Se mide cuánto se ha desplazado el pecho hacia
        /// un lado respecto a la columna y se corrige sólo ahí: la pelvis conserva la rotación del
        /// clip (que es natural) pero el pecho y la cabeza dejan de mecererse de lado a lado.
        /// Nunca se toca la cadera con el personaje quieto.
        /// </summary>
        private void LevelTorso(float deltaTime)
        {
            float speedGate = Mathf.InverseLerp(0.05f, 0.3f, NormalizedSpeed) * torsoLeveling;
            _torsoBlend = Mathf.Lerp(_torsoBlend, speedGate, 1f - Mathf.Exp(-stanceResponse * deltaTime));
            _runBlend = Mathf.Lerp(_runBlend, Mathf.InverseLerp(0.5f, 0.85f, NormalizedSpeed),
                1f - Mathf.Exp(-stanceResponse * deltaTime));
            if (_spine == null || _chest == null || _spine.parent == null) return;

            Transform frame = motor != null ? motor.transform : transform;
            Vector3 right = frame.right;
            Vector3 up = Vector3.up;

            // Desplazamiento lateral real del pecho y palanca disponible desde la columna. El giro
            // necesario para dejar el pecho sobre la vertical es asin(lateral / palanca), no el
            // ángulo completo cadera-pecho: la columna está más arriba que la cadera.
            Vector3 lever = _chest.position - _spine.position;
            float leverUp = Vector3.Dot(lever, up);
            float angle = 0f;
            if (_torsoBlend > 0.01f && leverUp >= 0.05f)
            {
                float lateral = Vector3.Dot(lever, right);
                angle = Mathf.Asin(Mathf.Clamp(lateral / leverUp, -1f, 1f)) * Mathf.Rad2Deg * _torsoBlend;
            }

            // Inclinación frontal del tronco. En este rig Mixamo el hueso "Chest" es Spine1 y queda
            // pegado a la columna: la palanca buena para medir la inclinación es el pecho alto
            // (Spine2). Al correr el clip echa el pecho muy por delante de la vertical; se recorta
            // el exceso sobre maxRunLean sólo en la columna, así la pelvis conserva el ritmo del
            // clip y la cabeza/cadera no se hunden. Nada de esto toca el andar.
            Transform top = _upperChest != null ? _upperChest : _chest;
            Vector3 leanLever = top.position - _spine.position;
            float leanUp = Vector3.Dot(leanLever, up);
            float lean = 0f;
            float excess = 0f;
            if (leanUp >= 0.03f)
            {
                lean = Mathf.Atan2(Vector3.Dot(leanLever, frame.forward), leanUp) * Mathf.Rad2Deg;
                excess = Mathf.Max(0f, lean - maxRunLean) * _runBlend;
            }

            if (Mathf.Abs(angle) < 0.01f && excess < 0.01f) return;

            Quaternion desired = Quaternion.AngleAxis(angle, frame.forward)
                * Quaternion.AngleAxis(-excess, right)
                * _spine.rotation;
            _animator.SetBoneLocalRotation(HumanBodyBones.Spine,
                Quaternion.Inverse(_spine.parent.rotation) * desired);
        }

        /// <summary>
        /// Calma el vaivén de la cabeza al correr. La rotación se mide en el espacio del personaje
        /// (no del mundo) para no meter retardo al girar, se guarda una referencia lenta del ciclo y
        /// se comprime la rotación hacia ella: se conserva la postura media pero el cabeceo y el
        /// balanceo del clip pierden amplitud. Sólo actúa al correr; al andar queda intacta.
        /// </summary>
        private void DampHead(float deltaTime)
        {
            float target = _runBlend * headMotionDamping;
            _headBlend = Mathf.Lerp(_headBlend, target, 1f - Mathf.Exp(-stanceResponse * deltaTime));
            if (_head == null || _head.parent == null || _headBlend < 0.01f)
            {
                _headSmoothReady = false;
                return;
            }

            Transform frame = motor != null ? motor.transform : transform;
            Quaternion frameRotation = frame.rotation;
            Quaternion bodySpace = Quaternion.Inverse(frameRotation) * _head.rotation;

            if (!_headSmoothReady)
            {
                _headSmooth = bodySpace;
                _headSmoothReady = true;
            }

            _headSmooth = Quaternion.Slerp(_headSmooth, bodySpace,
                1f - Mathf.Exp(-headMotionResponse * deltaTime));
            Quaternion damped = frameRotation * Quaternion.Slerp(_headSmooth, bodySpace, 1f - _headBlend);
            _animator.SetBoneLocalRotation(HumanBodyBones.Head,
                Quaternion.Inverse(_head.parent.rotation) * damped);
        }

        /// <summary>
        /// Calma el giro y el balanceo de la pelvis al correr. El clip de sprint rota la cadera
        /// ±13° en guiñada y ±12° en balanceo, lo que se percibe como que la cadera "baila". Se
        /// conserva la inclinación frontal (el ritmo de la zancada) y se reducen guiñada/balanceo,
        /// de modo que la cadera queda casi fija respecto al avance. Los pies los devuelve al
        /// suelo el Foot IK, así que no se desplazan.
        /// </summary>
        private void StabilizeHips()
        {
            _hipsDelta = Quaternion.identity;
            if (_hips == null || _runBlend < 0.01f) return;

            Transform frame = motor != null ? motor.transform : transform;
            Quaternion frameRotation = frame.rotation;
            Quaternion local = Quaternion.Inverse(frameRotation) * _hips.rotation;

            // Postura "limpia": sólo la inclinación frontal que marca el ritmo de la zancada, sin
            // guiñada ni balanceo. Se interpola desde ella hacia la rotación real para conservar un
            // resto del movimiento original. Interpolar rotaciones evita el acoplamiento que tenía
            // descomponer en ángulos de Euler con la pelvis ya inclinada.
            Vector3 forward = local * Vector3.forward;
            float pitch = Mathf.Atan2(-forward.y, new Vector2(forward.x, forward.z).magnitude)
                * Mathf.Rad2Deg;
            Quaternion clean = Quaternion.AngleAxis(pitch, Vector3.right);
            float keep = 1f - hipsStabilization * _runBlend;

            Quaternion targetLocal = Quaternion.Slerp(clean, local, keep);
            Quaternion desired = frameRotation * targetLocal;
            _hipsDelta = desired * Quaternion.Inverse(_hips.rotation);
            _hipsPivot = _hips.position;
            _animator.SetBoneLocalRotation(HumanBodyBones.Hips,
                Quaternion.Inverse(_hips.parent.rotation) * desired);

            // La rotación de cuerpo que el Animator aplica por encima del hueso también trae el
            // vaivén lateral del clip. Se le quita la guiñada y el balanceo conservando la
            // inclinación frontal, igual que a la pelvis.
            Quaternion bodyLocal = Quaternion.Inverse(frameRotation) * _animator.bodyRotation;
            Vector3 bodyForward = bodyLocal * Vector3.forward;
            float bodyPitch = Mathf.Atan2(-bodyForward.y,
                new Vector2(bodyForward.x, bodyForward.z).magnitude) * Mathf.Rad2Deg;
            Quaternion bodyClean = Quaternion.AngleAxis(bodyPitch, Vector3.right);
            _animator.bodyRotation = frameRotation * Quaternion.Slerp(bodyClean, bodyLocal, keep);
        }

        /// <summary>
        /// Mantiene cada pierna en su carril al correr. El clip de sprint trae mucho recorrido
        /// lateral (las rodillas y los pies se abren y se cruzan hacia los costados). Aquí se mide
        /// cuánto se ha desviado el pie respecto a la vertical de la cadera en el plano frontal y se
        /// gira la pierna sobre el eje de avance justo lo necesario para devolverla a su carril: el
        /// balanceo adelante/atrás del clip se conserva intacto y desaparece el vaivén lateral.
        /// Sólo actúa a velocidad de carrera; el andar queda exactamente como estaba.
        /// Ojo: al rotar la pierna desde OnAnimatorIK la caché de transforms de los hijos aún no se
        /// actualiza, así que la nueva posición del pie se calcula aquí mismo.
        /// </summary>
        private void ApplyStance()
        {
            Transform frame = motor != null ? motor.transform : transform;
            Vector3 axis = frame.forward;
            Vector3 right = frame.right;

            for (int i = 0; i < 2; i++)
            {
                Vector3 foot = _feet[i].position;
                if (_upperLegs[i] == null)
                {
                    _stanceFoot[i] = foot;
                    continue;
                }

                HumanBodyBones bone = i == Left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg;
                // La pelvis ya se ha rotado en StabilizeHips, pero la caché de transforms todavía no
                // lo refleja. Se aplica ese delta a la pierna y al pie para medir y colocar todo en
                // el mismo espacio; si no, el Foot IK devolvería los pies a la pose sin estabilizar.
                Quaternion hipDelta = _hipsDelta;
                Vector3 pivot = _upperLegs[i].position;
                Vector3 pivotWorld = _hipsPivot + hipDelta * (pivot - _hipsPivot);
                Quaternion parentWorld = hipDelta * _upperLegs[i].parent.rotation;
                Quaternion desiredWorld = hipDelta * _upperLegs[i].rotation;
                Vector3 lever = hipDelta * (foot - pivot);

                if (_runBlend >= 0.001f)
                {
                    float down = Mathf.Max(-Vector3.Dot(lever, Vector3.up), 0.1f);
                    float lateral = Vector3.Dot(lever, right);
                    float sign = i == Left ? -1f : 1f;

                    // Ángulo frontal actual del pie respecto a la cadera y ángulo del carril deseado.
                    float current = Mathf.Atan2(lateral, down) * Mathf.Rad2Deg;
                    float track = Mathf.Atan2(sign * stanceWidth, down) * Mathf.Rad2Deg;
                    float correction = (track - current) * _runBlend;

                    Quaternion rotation = Quaternion.AngleAxis(correction, axis);
                    desiredWorld = rotation * desiredWorld;
                    _stanceFoot[i] = pivotWorld + rotation * lever;
                }
                else
                {
                    _stanceFoot[i] = pivotWorld + lever;
                }

                _animator.SetBoneLocalRotation(bone, Quaternion.Inverse(parentWorld) * desiredWorld);
            }
        }

        private void ApplyFoot(AvatarIKGoal goal, int index)
        {
            if (_hasTarget[index] && _weight[index] > 0.001f)
            {
                _animator.SetIKPositionWeight(goal, _weight[index]);
                _animator.SetIKRotationWeight(goal, rotateFeetToSlope ? _weight[index] : 0f);
                _animator.SetIKPosition(goal, _targetPosition[index]);
                _animator.SetIKRotation(goal, _targetRotation[index]);
            }
            else
            {
                _animator.SetIKPositionWeight(goal, 0f);
                _animator.SetIKRotationWeight(goal, 0f);
            }
        }

        /// <summary>
        /// Inclina el pie con la pendiente como una rotación delta sobre la pose del clip. Usar
        /// LookRotation aquí giraba el hueso del pie sobre su eje equivocado (los huesos de Mixamo
        /// apuntan a los dedos en +Y), retorciéndolo.
        /// </summary>
        private Quaternion AlignToSlope(AvatarIKGoal goal, Vector3 normal)
        {
            Quaternion animated = _animator.GetIKRotation(goal);
            if (normal.sqrMagnitude < 0.0001f) return animated;
            return Quaternion.FromToRotation(Vector3.up, normal) * animated;
        }

        public void Configure(PlayerMotor playerMotor) => motor = playerMotor;
    }
}
