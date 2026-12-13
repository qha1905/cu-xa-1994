using System;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Inventory
{
    /// <summary>
    /// Thin Unity MonoBehaviour adapter owning InventoryModel, item/note catalogs for UI lookups,
    /// SaveManager registration, and R-key flashlight battery reloading.
    /// </summary>
    public sealed class InventoryManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private FlashlightController flashlightController;

        [Header("Battery Reload Settings")]
        [SerializeField] private string batteryItemId = BatteryReloadLogic.DefaultBatteryItemId;
        [SerializeField] private float batteryRechargeAmount = FlashlightModel.DefaultRechargeAmount;
        [SerializeField] private AudioClip rechargeSfx;

        [Header("Catalog (for restoring UI data after Save/Load)")]
        [SerializeField] private ItemData[] itemCatalog;
        [SerializeField] private NoteData[] noteCatalog;

        [Header("Persistence")]
        [SerializeField] private string saveUniqueId = "player_inventory";

        private readonly Dictionary<string, ItemData> _itemLookup = new Dictionary<string, ItemData>(StringComparer.Ordinal);
        private readonly Dictionary<string, NoteData> _noteLookup = new Dictionary<string, NoteData>(StringComparer.Ordinal);

        private BatteryReloadLogic _batteryReloadLogic;

        public InventoryModel Model { get; private set; }

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = GetComponentInParent<FirstPersonController>();
            }

            if (flashlightController == null && playerController != null)
            {
                flashlightController = playerController.FlashlightController;
            }

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            Model = new InventoryModel(events, saveUniqueId);

            IndexCatalogs();
        }

        private void Start()
        {
            if (flashlightController == null && playerController != null)
            {
                flashlightController = playerController.FlashlightController;
            }

            if (flashlightController != null && flashlightController.Model != null)
            {
                EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
                _batteryReloadLogic = new BatteryReloadLogic(
                    Model,
                    flashlightController.Model,
                    events,
                    batteryItemId,
                    batteryRechargeAmount);
            }

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(Model);
            }
        }

        private void OnDestroy()
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Unregister(Model);
            }
        }

        private void Update()
        {
            if (playerController == null || playerController.Input == null || _batteryReloadLogic == null)
            {
                return;
            }

            if (!playerController.Input.ReloadBatteryPressedThisFrame)
            {
                return;
            }

            PlayerMode currentMode = GameManager.Instance != null
                ? GameManager.Instance.CurrentMode
                : PlayerMode.Exploring;

            BatteryReloadResult result = _batteryReloadLogic.TryReload(currentMode);
            if (result == BatteryReloadResult.Recharged && AudioManager.Instance != null && rechargeSfx != null)
            {
                AudioManager.Instance.PlaySfx2D(rechargeSfx);
            }
        }

        public bool AddItem(ItemData itemData, int quantity = 1)
        {
            if (itemData == null || Model == null)
            {
                return false;
            }

            RegisterItemData(itemData);
            return Model.AddItem(itemData.ItemId, quantity);
        }

        public void RegisterItemData(ItemData itemData)
        {
            if (itemData != null && !string.IsNullOrWhiteSpace(itemData.ItemId))
            {
                _itemLookup[itemData.ItemId] = itemData;
            }
        }

        public void RegisterNoteData(NoteData noteData)
        {
            if (noteData != null && !string.IsNullOrWhiteSpace(noteData.NoteId))
            {
                _noteLookup[noteData.NoteId] = noteData;
            }
        }

        public bool HasItem(string itemId, int minQuantity = 1)
        {
            return Model != null && Model.HasItem(itemId, minQuantity);
        }

        public int GetItemCount(string itemId)
        {
            return Model != null ? Model.GetItemCount(itemId) : 0;
        }

        public bool TryConsumeItem(string itemId, int quantity = 1)
        {
            return Model != null && Model.TryConsumeItem(itemId, quantity);
        }

        public bool TryCollectNote(NoteData noteData)
        {
            if (noteData == null || Model == null)
            {
                return false;
            }

            RegisterNoteData(noteData);
            return Model.TryCollectNote(noteData.NoteId);
        }

        public bool HasCollectedNote(string noteId)
        {
            return Model != null && Model.HasCollectedNote(noteId);
        }

        public ItemData GetItemData(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return null;
            }
            return _itemLookup.TryGetValue(itemId, out ItemData data) ? data : null;
        }

        public NoteData GetNoteData(string noteId)
        {
            if (string.IsNullOrWhiteSpace(noteId))
            {
                return null;
            }
            return _noteLookup.TryGetValue(noteId, out NoteData data) ? data : null;
        }

        private void IndexCatalogs()
        {
            if (itemCatalog != null)
            {
                for (int i = 0; i < itemCatalog.Length; i++)
                {
                    RegisterItemData(itemCatalog[i]);
                }
            }

            if (noteCatalog != null)
            {
                for (int i = 0; i < noteCatalog.Length; i++)
                {
                    RegisterNoteData(noteCatalog[i]);
                }
            }
        }
    }
}
