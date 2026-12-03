using Skyfall.Player.Animation;
using Skyfall.Player.CameraRig;
using Skyfall.Player.Movement;
using Skyfall.Survival;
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
        private PlayerMotor local;
        private GameObject visual;
        private Animator animator;
        private bool attached;
        private float nextSend;
        private readonly Dictionary<string, InteractableItem> items = new();
        private readonly Dictionary<InteractableItem, string> itemKeys = new();
        public static OnlinePlayer Local { get; private set; }

        public override void OnNetworkSpawn()
        {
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
            else { transform.position = motor.transform.position; visual.SetActive(false); }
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

        public override void OnNetworkDespawn()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            if (Local == this) Local = null;
            if (visual != null) Destroy(visual);
        }
    }
}
