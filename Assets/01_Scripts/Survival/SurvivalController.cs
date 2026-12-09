using System;
using Skyfall.Core;
using Skyfall.Interaction;
using Skyfall.Paintball;
using Skyfall.Player.Input;
using Skyfall.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Skyfall.Survival
{
    /// <summary>
    /// Une inventario, estadísticas y guardado en el bucle de supervivencia del valle:
    /// recoge objetos, deja usar la barra rápida, guarda la partida y devuelve al jugador al
    /// refugio cuando cae. Vive en el mismo objeto que <see cref="PlayerMotor"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public sealed class SurvivalController : MonoBehaviour
    {
        private const float AutosaveInterval = 30f;

        [SerializeField] private Inventory inventory;
        [SerializeField] private SurvivalStats stats;
        [Tooltip("Punto al que vuelve el jugador al caer. Si está vacío se usa la posición inicial.")]
        [SerializeField] private Transform respawnPoint;

        private IPlayerInputSource input;
        private CharacterController controller;
        private SurvivalHUD hud;
        private Vector3 spawnPosition;
        private float autosaveTimer;
        private bool ready;

        public Inventory Inventory => inventory;
        public SurvivalStats Stats => stats;
        public SurvivalHUD Hud => hud;

        private void Awake()
        {
            if (inventory == null) inventory = GetComponent<Inventory>();
            if (stats == null) stats = GetComponent<SurvivalStats>();
            input = GetComponent<IPlayerInputSource>();
            controller = GetComponent<CharacterController>();

            spawnPosition = respawnPoint != null ? respawnPoint.position : transform.position;
        }

        private void Start()
        {
            var shooter = GetComponent<PaintballShooter>();
            if (shooter == null) shooter = gameObject.AddComponent<PaintballShooter>();

            hud = SurvivalHUD.Ensure(this);
            hud.Bind(stats, inventory);
            hud.BindPaintball(shooter);
            Skyfall.UI.PaintballHUD.PaintballHUDController.EnsureFor(this, hud, shooter);

            PlayerInteraction.ItemPickedUp += OnItemPickedUp;
            stats.Died += OnDied;

            bool loaded = GameSettings.ConsumeLoadRequest() && LoadFromDisk();
            if (!loaded) autosaveTimer = 0f;

            ready = true;
        }

        private void OnDestroy()
        {
            PlayerInteraction.ItemPickedUp -= OnItemPickedUp;
            if (stats != null) stats.Died -= OnDied;
        }

        private void Update()
        {
            if (!ready || stats == null || stats.IsDead) return;

            if (input != null && input.HotbarPressed > 0)
                UseHotbarSlot(input.HotbarPressed - 1);

            if (SceneManager.GetActiveScene().name == PaintballTutorial.SceneName) return;
            autosaveTimer += Time.deltaTime;
            if (autosaveTimer >= AutosaveInterval)
            {
                autosaveTimer = 0f;
                SaveGame(false);
            }
        }

        /// <summary>Guarda la posición, las estadísticas, la mochila y el estado de los recursos.</summary>
        public bool SaveGame(bool announce)
        {
            if (SceneManager.GetActiveScene().name == PaintballTutorial.SceneName) return false;
            if (OnlineRoom.Active) { if (announce && hud != null) hud.Toast("El guardado individual no está disponible en una sala."); return false; }
            if (stats == null || inventory == null || stats.IsDead) return false;

            var data = new SaveData
            {
                position = transform.position,
                yaw = transform.eulerAngles.y,
                health = stats.Health,
                hunger = stats.Hunger,
                thirst = stats.Thirst,
                inventory = inventory.ToSave()
            };

            ResourceNode.CollectSave(data.nodes);

            if (!SaveSystem.Save(data))
            {
                if (announce && hud != null) hud.Toast("No se pudo guardar la partida");
                return false;
            }

            GameSettings.MarkSaveAvailable();
            if (announce && hud != null) hud.Toast("Partida guardada");
            return true;
        }

        public void DeleteSaveAndRestart()
        {
            if (OnlineRoom.Active) { OnlineRoom.Instance.Leave(); return; }
            SaveSystem.Delete();
            GameSettings.ClearSave();
            GameSettings.StartFreshSession();
            Time.timeScale = 1f;
            GameUIState.BlocksGameplay = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void ReturnToMainMenu()
        {
            if (OnlineRoom.Active) { OnlineRoom.Instance.Leave(); return; }
            SaveGame(false);
            Time.timeScale = 1f;
            GameUIState.BlocksGameplay = false;
            SceneManager.LoadScene("MainMenu");
        }

        private bool LoadFromDisk()
        {
            if (!SaveSystem.TryLoad(out SaveData data) || data == null) return false;

            if (data.inventory != null) inventory.LoadFrom(data.inventory);
            if (stats != null) stats.Restore(data.health, data.hunger, data.thirst);

            Teleport(SafePosition(data.position, data.yaw));
            ResourceNode.ApplySave(data.nodes);
            return true;
        }

        private void UseHotbarSlot(int index)
        {
            InventorySlot slot = inventory.GetSlot(index);
            if (slot.IsEmpty)
            {
                hud.Toast("Ranura vacía");
                return;
            }

            if (!slot.Item.IsConsumable)
            {
                hud.Toast($"{slot.Item.DisplayName} no se puede consumir");
                return;
            }

            ItemDefinition consumed = inventory.ConsumeSlot(index);
            if (consumed == null) return;

            stats.ApplyConsumable(consumed);
            string effect = consumed.EffectSummary;
            hud.Toast(string.IsNullOrEmpty(effect)
                ? $"Has usado {consumed.DisplayName}"
                : $"{consumed.DisplayName}   {effect}");
        }

        private void OnItemPickedUp(InteractableItem item)
        {
            if (item == null || !item.Pickable) return;

            ItemDefinition definition = ItemDatabase.Get(item.ItemId) ??
                                        ItemDatabase.FindByName(item.ItemName);
            if (definition == null) return;

            int leftover = inventory.Add(definition, 1);
            if (leftover > 0) hud.Toast("La mochila está llena");
        }

        private void OnDied()
        {
            if (hud == null) return;
            hud.ShowDeath(Respawn);
        }

        private void Respawn()
        {
            Teleport(SafePosition(spawnPosition, transform.eulerAngles.y));
            stats.RecoverAfterDeath();
            if (hud != null) hud.HideDeath();
            SaveGame(false);
        }

        /// <summary>Restaura al jugador local al inicio de una revancha (posición, salud, escudo y equipo).</summary>
        public void ResetForRematch()
        {
            if (stats == null) return;
            Teleport(SafePosition(spawnPosition, transform.eulerAngles.y));
            stats.ResetToFull();
            stats.ClearShield();
            var shooter = GetComponent<PaintballShooter>();
            if (shooter != null) shooter.ResetLoadout();
            if (hud != null) hud.HideDeath();
        }

        private void Teleport(Vector3 position)
        {
            if (controller != null) controller.enabled = false;
            transform.position = position;
            if (controller != null) controller.enabled = true;
            var motor = GetComponent<Skyfall.Player.Movement.PlayerMotor>();
            if (motor != null) motor.SnapToGround();
            var rig = FindAnyObjectByType<Skyfall.Player.CameraRig.ThirdPersonCameraRig>();
            if (rig != null) rig.SnapBehindTarget();
        }

        /// <summary>Evita cargar una posición corrupta o bajo el terreno.</summary>
        private static Vector3 SafePosition(Vector3 position, float yaw)
        {
            if (float.IsNaN(position.x) || float.IsNaN(position.y) || float.IsNaN(position.z))
                return new Vector3(730f, 21f, 430f);

            Terrain terrain = Terrain.activeTerrain;
            if (terrain != null)
            {
                Vector3 origin = terrain.transform.position;
                Vector3 size = terrain.terrainData.size;
                bool inside = position.x >= origin.x && position.x <= origin.x + size.x &&
                              position.z >= origin.z && position.z <= origin.z + size.z;

                if (inside)
                {
                    float height = terrain.SampleHeight(position) + origin.y;
                    if (position.y < height - 1f || position.y > height + 40f)
                        position.y = height + 0.1f;
                }
            }

            return position;
        }
    }
}
