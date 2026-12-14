using System;
using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Inventory;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Puzzles
{
    /// <summary>
    /// Forbidden Altar Room puzzle combining brass-tray offerings placement and rotating wooden puppets.
    /// Individual puppets use AltarPuppetRotatable child components to delegate rotation into AltarRitualLogic.
    /// </summary>
    public sealed class AltarRitualPuzzle : BasePuzzle
    {
        [Serializable]
        public sealed class OfferingSlotConfig
        {
            public ItemData requiredItem;
            public string requiredItemIdOverride;
            public GameObject placedVisualObject;
        }

        [Serializable]
        public sealed class PuppetConfig
        {
            public Transform puppetTransform;
            public int initialStep;
            public int targetStep;
        }

        [Header("Brass Tray Offerings")]
        [SerializeField] private OfferingSlotConfig[] offeringSlots = new OfferingSlotConfig[0];

        [Header("Rotating Wooden Puppets")]
        [SerializeField] private PuppetConfig[] puppets = new PuppetConfig[0];
        [SerializeField] private int directionCount = AltarRitualLogic.DefaultDirectionCount;
        [SerializeField] private float rotateLerpSpeed = 10f;

        [Header("Audio (3D Spatial)")]
        [SerializeField] private AudioClip placeOfferingSfx;
        [SerializeField] private AudioClip puppetRotateSfx;
        [SerializeField] private AudioClip ritualSolvedSfx;

        private AltarRitualLogic _logic;
        private Quaternion[] _puppetBaseRotations;

        public AltarRitualLogic Logic => _logic;

        protected override void InitializePuzzle()
        {
            int offCount = offeringSlots != null ? offeringSlots.Length : 0;
            string[] reqIds = new string[offCount];
            for (int i = 0; i < offCount; i++)
            {
                OfferingSlotConfig cfg = offeringSlots[i];
                if (cfg == null)
                {
                    reqIds[i] = string.Empty;
                    continue;
                }

                reqIds[i] = !string.IsNullOrWhiteSpace(cfg.requiredItemIdOverride)
                    ? cfg.requiredItemIdOverride
                    : (cfg.requiredItem != null ? cfg.requiredItem.ItemId : string.Empty);
            }

            int pupCount = puppets != null ? puppets.Length : 0;
            int[] targetSteps = new int[pupCount];
            int[] initSteps = new int[pupCount];
            _puppetBaseRotations = new Quaternion[pupCount];
            for (int i = 0; i < pupCount; i++)
            {
                PuppetConfig p = puppets[i];
                targetSteps[i] = p != null ? p.targetStep : 0;
                initSteps[i] = p != null ? p.initialStep : 0;
                _puppetBaseRotations[i] = p != null && p.puppetTransform != null
                    ? p.puppetTransform.localRotation
                    : Quaternion.identity;
            }

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _logic = new AltarRitualLogic(
                UniqueId,
                reqIds,
                targetSteps,
                initSteps,
                events,
                HandleLocalSolved,
                HandleRestored,
                directionCount);

            SnapVisualsToState();
        }

        private void Update()
        {
            if (_logic == null || puppets == null || _puppetBaseRotations == null)
            {
                return;
            }

            float stepAngle = 360f / _logic.DirectionCount;
            float t = Mathf.Clamp01(rotateLerpSpeed * Time.deltaTime);
            for (int i = 0; i < puppets.Length; i++)
            {
                if (puppets[i] != null && puppets[i].puppetTransform != null)
                {
                    Quaternion targetRot = _puppetBaseRotations[i] * Quaternion.Euler(0f, _logic.GetPuppetStep(i) * stepAngle, 0f);
                    puppets[i].puppetTransform.localRotation = Quaternion.Slerp(
                        puppets[i].puppetTransform.localRotation,
                        targetRot,
                        t);
                }
            }
        }

        public override string GetInteractionPrompt()
        {
            return _logic != null ? _logic.GetTrayPrompt() : "[E] Đặt lễ vật lên mâm đồng";
        }

        public override void Interact(FirstPersonController player)
        {
            if (IsSolved || _logic == null)
            {
                return;
            }

            InventoryModel inv = player != null && player.InventoryManager != null
                ? player.InventoryManager.Model
                : null;

            OfferingInstallOutcome outcome = _logic.TryPlaceOfferings(inv);
            if (outcome == OfferingInstallOutcome.PlacedPartial || outcome == OfferingInstallOutcome.AllOfferingsPlaced)
            {
                Play3D(placeOfferingSfx);
                UpdateOfferingVisuals();
            }
            else if (outcome == OfferingInstallOutcome.SolvedRitual)
            {
                UpdateOfferingVisuals();
            }
        }

        public string GetPuppetPrompt(int puppetIndex)
        {
            return _logic != null ? _logic.GetPuppetPrompt(puppetIndex) : "[E] Xoay tượng rối gỗ";
        }

        public void RotatePuppetFromWorld(int puppetIndex)
        {
            if (IsSolved || _logic == null)
            {
                return;
            }

            Play3D(puppetRotateSfx);
            _logic.RotatePuppet(puppetIndex, 1);
        }

        public override string CaptureStateJson()
        {
            return _logic != null ? _logic.CaptureStateJson() : "{}";
        }

        public override void RestoreStateJson(string stateJson)
        {
            if (_logic != null)
            {
                _logic.RestoreStateJson(stateJson);
            }
        }

        private void HandleLocalSolved()
        {
            Play3D(ritualSolvedSfx);
            UpdateOfferingVisuals();
            ApplyLocalSolvedState();
        }

        private void HandleRestored()
        {
            if (_logic == null)
            {
                return;
            }

            SyncSolvedStateFromRestore(_logic.IsSolved);
            SnapVisualsToState();
        }

        private void UpdateOfferingVisuals()
        {
            if (_logic == null || offeringSlots == null)
            {
                return;
            }

            for (int i = 0; i < offeringSlots.Length; i++)
            {
                if (offeringSlots[i] != null && offeringSlots[i].placedVisualObject != null)
                {
                    offeringSlots[i].placedVisualObject.SetActive(_logic.IsOfferingPlaced(i));
                }
            }
        }

        private void SnapVisualsToState()
        {
            UpdateOfferingVisuals();
            if (_logic == null || puppets == null || _puppetBaseRotations == null)
            {
                return;
            }

            float stepAngle = 360f / _logic.DirectionCount;
            for (int i = 0; i < puppets.Length; i++)
            {
                if (puppets[i] != null && puppets[i].puppetTransform != null)
                {
                    puppets[i].puppetTransform.localRotation =
                        _puppetBaseRotations[i] * Quaternion.Euler(0f, _logic.GetPuppetStep(i) * stepAngle, 0f);
                }
            }
        }
    }
}
