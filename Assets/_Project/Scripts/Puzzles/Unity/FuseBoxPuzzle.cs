using System;
using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Puzzles
{
    /// <summary>
    /// Modular electrical fuse box puzzle accepting N configurable fuse slots from Inventory,
    /// showing visual progress, flipping the breaker lever, and triggering OnPuzzleSolved + auto-save.
    /// </summary>
    public sealed class FuseBoxPuzzle : BasePuzzle
    {
        [Serializable]
        public struct FuseSlotConfig
        {
            public ItemData requiredItem;
            public string requiredItemIdOverride;
            public GameObject installedVisual;
        }

        [Header("Fuse Slots")]
        [SerializeField] private FuseSlotConfig[] slots = new FuseSlotConfig[3];

        [Header("Breaker Lever Visual (Optional)")]
        [SerializeField] private Transform leverTransform;
        [SerializeField] private Vector3 leverAxis = Vector3.right;
        [SerializeField] private float leverOffAngle = -35f;
        [SerializeField] private float leverOnAngle = 35f;

        [Header("Audio (3D Spatial)")]
        [SerializeField] private AudioClip insertFuseSfx;
        [SerializeField] private AudioClip missingFuseSfx;
        [SerializeField] private AudioClip powerRestoredSfx;

        private FuseBoxLogic _logic;
        private Quaternion _leverBaseRotation;

        public override bool IsSolved => _logic != null && _logic.IsSolved;
        public FuseBoxLogic Logic => _logic;

        protected override void InitializePuzzle()
        {
            if (leverTransform != null)
            {
                _leverBaseRotation = leverTransform.localRotation;
            }

            string[] requiredIds = BuildRequiredItemIds();
            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _logic = new FuseBoxLogic(
                UniqueId,
                requiredIds,
                events,
                onSolvedLocal: HandleLocalSolved,
                onRestored: RefreshVisuals);

            RefreshVisuals();
        }

        public override string GetInteractionPrompt()
        {
            return _logic != null ? _logic.GetInteractionPrompt() : "[E] Bảng cầu dao";
        }

        public override void Interact(FirstPersonController player)
        {
            if (_logic == null || IsSolved)
            {
                return;
            }

            InventoryModel inventory = player != null && player.InventoryManager != null
                ? player.InventoryManager.Model
                : null;

            FuseBoxInteractOutcome outcome = _logic.TryInteract(inventory);
            switch (outcome)
            {
                case FuseBoxInteractOutcome.InstalledPartial:
                    RefreshVisuals();
                    Play3D(insertFuseSfx);
                    break;
                case FuseBoxInteractOutcome.Solved:
                    RefreshVisuals();
                    Play3D(powerRestoredSfx != null ? powerRestoredSfx : insertFuseSfx);
                    break;
                case FuseBoxInteractOutcome.MissingFuse:
                    Play3D(missingFuseSfx);
                    break;
            }
        }

        public override string CaptureStateJson()
        {
            return _logic != null ? _logic.CaptureStateJson() : "{}";
        }

        public override void RestoreStateJson(string stateJson)
        {
            _logic?.RestoreStateJson(stateJson);
        }

        private void HandleLocalSolved()
        {
            RefreshVisuals();
            InvokeLocalSolvedEvent();
        }

        private void RefreshVisuals()
        {
            if (_logic == null)
            {
                return;
            }

            if (slots != null)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i].installedVisual != null)
                    {
                        slots[i].installedVisual.SetActive(_logic.IsSlotFilled(i));
                    }
                }
            }

            if (leverTransform != null)
            {
                Vector3 axis = leverAxis.sqrMagnitude > 0.0001f ? leverAxis.normalized : Vector3.right;
                float angle = _logic.IsSolved ? leverOnAngle : leverOffAngle;
                leverTransform.localRotation = _leverBaseRotation * Quaternion.AngleAxis(angle, axis);
            }
        }

        private string[] BuildRequiredItemIds()
        {
            if (slots == null || slots.Length == 0)
            {
                return new[] { "fuse" };
            }

            var ids = new string[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(slots[i].requiredItemIdOverride))
                {
                    ids[i] = slots[i].requiredItemIdOverride;
                }
                else if (slots[i].requiredItem != null && !string.IsNullOrWhiteSpace(slots[i].requiredItem.ItemId))
                {
                    ids[i] = slots[i].requiredItem.ItemId;
                }
                else
                {
                    ids[i] = "fuse";
                }
            }
            return ids;
        }

        private void Play3D(AudioClip clip)
        {
            if (clip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx3D(clip, transform.position);
            }
        }
    }
}
