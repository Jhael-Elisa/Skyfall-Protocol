using Skyfall.Paintball;
using Skyfall.Player.Animation;
using Skyfall.Player.CameraRig;
using Skyfall.Player.Movement;
using Skyfall.Survival;
using Skyfall.UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using Skyfall.Interaction;
using System.Collections.Generic;

namespace Skyfall.Core
{
    public struct PlayerPose : INetworkSerializable
    {
        public Vector3 position;
        public Quaternion rotation;
        public float speed;
        public bool sprinting, grounded, sliding, diving;
        public int animationState;
        public float animationTime;
        public Vector3 visualPosition;
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref position); serializer.SerializeValue(ref rotation);
            serializer.SerializeValue(ref speed); serializer.SerializeValue(ref sprinting);
            serializer.SerializeValue(ref grounded); serializer.SerializeValue(ref sliding);
            serializer.SerializeValue(ref diving);
            serializer.SerializeValue(ref animationState); serializer.SerializeValue(ref animationTime);
            serializer.SerializeValue(ref visualPosition);
        }
    }

    // A persistent network proxy; the existing motor still owns local movement.
    [DefaultExecutionOrder(200)]
    public sealed class OnlinePlayer : NetworkBehaviour
    {
        public readonly NetworkVariable<FixedString64Bytes> CharacterId = new();
        public readonly NetworkVariable<PlayerPose> Pose = new(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<int> PaintballScore = new(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableReadWriteSafety());
        private PlayerMotor local;
        private GameObject visual;
        private Animator animator;
        private CapsuleCollider remoteHitbox;
        private Transform remoteMarker;
        private bool attached;
        private float nextSend;
        private readonly Dictionary<string, InteractableItem> items = new();
        private readonly Dictionary<InteractableItem, string> itemKeys = new();
        private static readonly List<OnlinePlayer> activePlayers = new();
        public static IReadOnlyList<OnlinePlayer> ActivePlayers => activePlayers;
        public static OnlinePlayer Local { get; private set; }

        private static NetworkVariableWritePermission NetworkVariableReadWriteSafety() => NetworkVariableWritePermission.Server;

        public override void OnNetworkSpawn()
        {
            if (!activePlayers.Contains(this)) activePlayers.Add(this);
            if (IsOwner) Local = this;
            if (IsServer) CharacterId.Value = new FixedString64Bytes(OnlineRoom.Instance.CharacterFor(OwnerClientId));
            SceneManager.sceneLoaded += SceneLoaded;
        }

        private void SceneLoaded(Scene scene, LoadSceneMode mode) { attached = false; }

        private void LateUpdate()
        {
            if (!IsSpawned || CharacterId.Value.IsEmpty) return;
            if (!attached)
            {
                var motor = FindAnyObjectByType<PlayerMotor>();
                if (motor == null) return;
                Attach(motor);
            }
            if (IsOwner && local != null)
            {
                if (Time.unscaledTime < nextSend) return;
                nextSend = Time.unscaledTime + 0.05f;
                Pose.Value = new PlayerPose { position = local.transform.position, rotation = local.transform.rotation,
                    speed = local.NormalizedMoveSpeed, sprinting = local.IsSprinting, grounded = local.IsGrounded,
                    sliding = local.IsSliding, diving = local.IsDiving,
                    animationState = animator != null ? animator.GetCurrentAnimatorStateInfo(0).fullPathHash : 0,
                    animationTime = animator != null ? animator.GetCurrentAnimatorStateInfo(0).normalizedTime : 0,
                    visualPosition = visual.transform.localPosition };
            }
            else if (visual != null)
            {
                var pose = Pose.Value;
                if (pose.rotation == default) return;
                visual.SetActive(true);
                transform.position = Vector3.Lerp(transform.position, pose.position, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
                transform.rotation = Quaternion.Slerp(transform.rotation, pose.rotation, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
                visual.transform.localPosition = pose.visualPosition;
                if (animator != null)
                {
                    animator.SetFloat("MoveSpeed", pose.speed); animator.SetBool("Sprinting", pose.sprinting);
                    animator.SetBool("Grounded", pose.grounded); animator.SetBool("Sliding", pose.sliding);
                    animator.SetBool("Diving", pose.diving);
                    animator.SetFloat("WalkPlayback", 1); animator.SetFloat("RunPlayback", 1); animator.SetFloat("SlidePlayback", 1);
                    if (pose.animationState != 0 && animator.GetCurrentAnimatorStateInfo(0).fullPathHash != pose.animationState)
                        animator.Play(pose.animationState, 0, pose.animationTime);
                }
            }
        }

        private void Attach(PlayerMotor motor)
        {
            var definition = CharacterRegistry.Load().GetCharacter(CharacterId.Value.ToString());
            Transform parent = IsOwner ? motor.transform : transform;
            if (IsOwner)
            {
                local = motor;
                foreach (var old in motor.GetComponentsInChildren<Animator>()) old.gameObject.SetActive(false);
                var controller = motor.GetComponent<CharacterController>();
                controller.enabled = false;
                motor.transform.position += Vector3.right * (IsHost ? -1.5f : 1.5f);
                controller.enabled = true;
                motor.ApplyCharacterSpeed(definition.speed);
                motor.GetComponent<SurvivalStats>()?.ConfigureHealth(definition.health);
                var shooter = motor.GetComponent<PaintballShooter>() ?? motor.gameObject.AddComponent<PaintballShooter>();
                shooter.SetCustomColor(definition.color, definition.displayName);
            }
            if (definition.visualPrefab != null) visual = Instantiate(definition.visualPrefab, parent, false);
            else
            {
                visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                visual.transform.SetParent(parent, false);
                visual.transform.localPosition = Vector3.up;
                Destroy(visual.GetComponent<Collider>());
                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.color = definition.color;
                visual.GetComponent<Renderer>().material = material;
            }
            visual.name = definition.displayName;
            animator = visual.GetComponentInChildren<Animator>();
            if (IsOwner && animator != null)
            {
                var driver = animator.gameObject.AddComponent<PlayerAnimationDriver>(); driver.Configure(motor);
                var grounding = animator.gameObject.AddComponent<PlayerSlideGrounding>(); grounding.Configure(motor);
            }
            if (IsOwner)
            {
                var rig = FindAnyObjectByType<ThirdPersonCameraRig>();
                if (rig != null) rig.Configure(motor.transform, motor.GetComponent<Skyfall.Player.Input.PlayerInputReader>());
            }
            else
            {
                transform.position = motor.transform.position;
                visual.SetActive(false);

                // Cápsula de impacto en el proxy remoto para que las bolas de pintura colisionen limpiamente en Online.
                if (remoteHitbox == null)
                {
                    remoteHitbox = gameObject.AddComponent<CapsuleCollider>();
                    remoteHitbox.center = new Vector3(0f, 0.92f, 0f);
                    remoteHitbox.radius = 0.36f;
                    remoteHitbox.height = 1.82f;
                }

                if (remoteMarker == null)
                {
                    GameObject markerGo = PaintballShooter.CreateMarkerVisualHierarchy(out _, out Renderer hopper);
                    markerGo.transform.SetParent(visual.transform, false);
                    markerGo.transform.localPosition = new Vector3(0.24f, 1.15f, 0.28f);
                    if (hopper != null)
                    {
                        var block = new MaterialPropertyBlock();
                        hopper.GetPropertyBlock(block);
                        block.SetColor("_BaseColor", definition.color);
                        block.SetColor("_Color", definition.color);
                        hopper.SetPropertyBlock(block);
                    }
                    remoteMarker = markerGo.transform;
                }
            }
            attached = true;
            items.Clear(); itemKeys.Clear();
            foreach (var item in FindObjectsByType<InteractableItem>(FindObjectsInactive.Include))
            {
                string key = "";
                for (var t = item.transform; t != null; t = t.parent)
                    key = (t.parent == null ? t.name : t.GetSiblingIndex() + ":" + t.name) + "/" + key;
                items[key] = item; itemKeys[item] = key;
            }
        }

        public void RequestPickup(InteractableItem item)
        {
            if (IsOwner && itemKeys.TryGetValue(item, out var key)) PickupRpc(key);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void PickupRpc(string key)
        {
            if (!items.TryGetValue(key, out var item) || item == null || !item.gameObject.activeInHierarchy || !item.Pickable) return;
            if (Vector3.Distance(Pose.Value.position, item.transform.position) > 10f) return;
            var node = item.GetComponent<ResourceNode>();
            if (node != null && !node.Available) return;
            if (node != null) node.Harvest();
            else item.gameObject.SetActive(false);
            ConfirmPickupRpc(key, node != null ? node.RemainingRespawn : 0);
            if (node == null) items.Remove(key);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void ConfirmPickupRpc(string key, float respawn)
        {
            if (!items.TryGetValue(key, out var item) || item == null) return;
            if (IsOwner && local != null) local.GetComponent<PlayerInteraction>().CompletePickup(item);
            var node = item.GetComponent<ResourceNode>();
            if (node != null) node.RestoreTimer(respawn);
            else if (item.DestroyOnPickup) Destroy(item.gameObject);
            else if (item.DeactivateOnPickup) item.gameObject.SetActive(false);
        }

        public void FireNetworkPaintball(Vector3 origin, Vector3 velocity, Color paintColor, float damage)
        {
            if (!IsOwner) return;

            // Predicción local inmediata para el tirador; el servidor valida el daño.
            PaintballProjectile.Spawn(
                origin,
                velocity,
                paintColor,
                damage,
                local != null ? local.gameObject : gameObject,
                OwnerClientId,
                isAuthoritative: IsServer,
                isLocalShooter: true);

            FirePaintballServerRpc(origin, velocity, new Vector3(paintColor.r, paintColor.g, paintColor.b), damage);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void FirePaintballServerRpc(Vector3 origin, Vector3 velocity, Vector3 rgb, float damage)
        {
            float safeDamage = Mathf.Clamp(damage, 1f, 50f);
            Vector3 clampedVelocity = Vector3.ClampMagnitude(velocity, 60f);

            // Si el dueño no es el host, el servidor también simula el proyectil con autoridad de impacto.
            if (!IsOwner)
            {
                Color c = new Color(rgb.x, rgb.y, rgb.z, 1f);
                PaintballProjectile.Spawn(
                    origin,
                    clampedVelocity,
                    c,
                    safeDamage,
                    gameObject,
                    OwnerClientId,
                    isAuthoritative: true,
                    isLocalShooter: false);
            }

            BroadcastPaintballRpc(origin, clampedVelocity, rgb, safeDamage, OwnerClientId);
        }

        public void ThrowNetworkPaintGrenade(Vector3 origin, Vector3 velocity, Color paintColor)
        {
            if (!IsOwner) return;

            PaintGrenade.Spawn(
                origin,
                velocity,
                paintColor,
                local != null ? local.gameObject : gameObject,
                OwnerClientId,
                isAuthoritative: IsServer,
                isLocalThrower: true);

            ThrowGrenadeServerRpc(origin, velocity, new Vector3(paintColor.r, paintColor.g, paintColor.b));
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void ThrowGrenadeServerRpc(Vector3 origin, Vector3 velocity, Vector3 rgb)
        {
            Vector3 clamped = Vector3.ClampMagnitude(velocity, 35f);
            if (!IsOwner)
            {
                Color c = new Color(rgb.x, rgb.y, rgb.z, 1f);
                PaintGrenade.Spawn(origin, clamped, c, gameObject, OwnerClientId, isAuthoritative: true, isLocalThrower: false);
            }
            BroadcastGrenadeRpc(origin, clamped, rgb, OwnerClientId);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void BroadcastGrenadeRpc(Vector3 origin, Vector3 velocity, Vector3 rgb, ulong throwerId)
        {
            if (IsServer || (NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClientId == throwerId))
                return;

            Color c = new Color(rgb.x, rgb.y, rgb.z, 1f);
            PaintGrenade.Spawn(origin, velocity, c, gameObject, throwerId, isAuthoritative: false, isLocalThrower: false);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void BroadcastPaintballRpc(Vector3 origin, Vector3 velocity, Vector3 rgb, float damage, ulong shooterId)
        {
            // El tirador ya lanzó la bola localmente y el servidor ya la lanzó en FirePaintballServerRpc.
            if (IsServer || (NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClientId == shooterId))
                return;

            Color c = new Color(rgb.x, rgb.y, rgb.z, 1f);
            PaintballProjectile.Spawn(
                origin,
                velocity,
                c,
                damage,
                gameObject,
                shooterId,
                isAuthoritative: false,
                isLocalShooter: false);
        }

        public void ApplyServerPaintballHit(float damage, ulong attackerClientId, Color paintColor)
        {
            if (!IsServer || attackerClientId == OwnerClientId) return;
            ReceivePaintballDamageRpc(damage, attackerClientId, new Vector3(paintColor.r, paintColor.g, paintColor.b));
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void ReceivePaintballDamageRpc(float damage, ulong attackerClientId, Vector3 rgb)
        {
            Color c = new Color(rgb.x, rgb.y, rgb.z, 1f);
            if (visual != null) PaintCoatReceiver.ApplyCoat(visual, c, 0.85f);

            if (!IsOwner || local == null) return;
            var stats = local.GetComponent<SurvivalStats>();
            if (stats == null || stats.IsDead) return;

            PaintCoatReceiver.ApplyCoat(local.gameObject, c, 0.85f);
            bool wasAlive = !stats.IsDead;
            stats.Damage(damage);

            if (wasAlive && stats.IsDead)
                NotifyEliminationServerRpc(attackerClientId);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void NotifyEliminationServerRpc(ulong attackerClientId)
        {
            for (int i = 0; i < activePlayers.Count; i++)
            {
                OnlinePlayer player = activePlayers[i];
                if (player != null && player.OwnerClientId == attackerClientId)
                {
                    player.PaintballScore.Value += 1;
                    AnnounceEliminationRpc(player.CharacterId.Value.ToString(), CharacterId.Value.ToString());
                    break;
                }
            }
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void AnnounceEliminationRpc(string winnerId, string defeatedId)
        {
            var hud = FindAnyObjectByType<SurvivalHUD>();
            if (hud == null) return;

            string attackerName = winnerId;
            string victimName = defeatedId;
            try
            {
                var reg = CharacterRegistry.Load();
                attackerName = reg.GetCharacter(winnerId).displayName;
                victimName = reg.GetCharacter(defeatedId).displayName;
            }
            catch { /* Fallback to IDs */ }

            hud.Toast($"¡{attackerName} marcó a {victimName}!");
        }

        public override void OnNetworkDespawn()
        {
            activePlayers.Remove(this);
            SceneManager.sceneLoaded -= SceneLoaded;
            if (Local == this) Local = null;
            if (visual != null) Destroy(visual);
        }
    }
}
