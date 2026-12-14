using System;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Inventory;

namespace HorrorGame.Puzzles
{
    public enum OfferingInstallOutcome
    {
        PlacedPartial = 0,
        AllOfferingsPlaced = 1,
        SolvedRitual = 2,
        MissingOfferings = 3,
        AlreadySolved = 4
    }

    /// <summary>
    /// Pure C# ritual puzzle combining brass-tray offerings placement (e.g. Incense, WaterCup, Talisman)
    /// and rotating wooden puppets (default 8 compass directions, 45 degrees per step) to their sacred target orientation.
    /// Supports either or both conditions cleanly and persists full progress via ISaveable.
    /// </summary>
    public sealed class AltarRitualLogic : ISaveable
    {
        public const int DefaultDirectionCount = 8;

        private static readonly string[] Compass8Labels =
        {
            "Bắc (▲)",
            "Đông Bắc (↗)",
            "Đông (→)",
            "Đông Nam (↘)",
            "Nam (▼)",
            "Tây Nam (↙)",
            "Tây (←)",
            "Tây Bắc (↖)"
        };

        private static readonly string[] RomanLabels = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII" };

        private readonly EventBus _eventBus;
        private readonly Action _onSolvedLocal;
        private readonly Action _onRestored;

        private readonly string[] _requiredOfferingIds;
        private readonly bool[] _offeringPlaced;
        private readonly int[] _puppetCurrentSteps;
        private readonly int[] _puppetTargetSteps;

        public string UniqueId { get; }
        public int DirectionCount { get; }
        public int OfferingCount => _requiredOfferingIds.Length;
        public int PlacedOfferingCount { get; private set; }
        public int PuppetCount => _puppetCurrentSteps.Length;
        public bool IsSolved { get; private set; }

        public bool AreAllOfferingsPlaced => PlacedOfferingCount >= _requiredOfferingIds.Length;

        public bool AreAllPuppetsAligned
        {
            get
            {
                for (int i = 0; i < _puppetCurrentSteps.Length; i++)
                {
                    if (_puppetCurrentSteps[i] != _puppetTargetSteps[i])
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public AltarRitualLogic(
            string uniqueId,
            IReadOnlyList<string> requiredOfferingIds,
            IReadOnlyList<int> puppetTargetSteps,
            IReadOnlyList<int> puppetInitialSteps = null,
            EventBus eventBus = null,
            Action onSolvedLocal = null,
            Action onRestored = null,
            int directionCount = DefaultDirectionCount)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "altar_ritual" : uniqueId;
            DirectionCount = directionCount >= 2 ? directionCount : DefaultDirectionCount;
            _eventBus = eventBus;
            _onSolvedLocal = onSolvedLocal;
            _onRestored = onRestored;

            int offLen = requiredOfferingIds != null ? requiredOfferingIds.Count : 0;
            _requiredOfferingIds = new string[offLen];
            _offeringPlaced = new bool[offLen];
            for (int i = 0; i < offLen; i++)
            {
                _requiredOfferingIds[i] = requiredOfferingIds[i] ?? string.Empty;
            }

            int pupLen = puppetTargetSteps != null ? puppetTargetSteps.Count : 0;
            _puppetTargetSteps = new int[pupLen];
            _puppetCurrentSteps = new int[pupLen];
            for (int i = 0; i < pupLen; i++)
            {
                _puppetTargetSteps[i] = WrapStep(puppetTargetSteps[i]);
                int init = (puppetInitialSteps != null && i < puppetInitialSteps.Count) ? puppetInitialSteps[i] : 0;
                _puppetCurrentSteps[i] = WrapStep(init);
            }
        }

        public bool IsOfferingPlaced(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < _offeringPlaced.Length && _offeringPlaced[slotIndex];
        }

        public int GetPuppetStep(int puppetIndex)
        {
            return puppetIndex >= 0 && puppetIndex < _puppetCurrentSteps.Length
                ? _puppetCurrentSteps[puppetIndex]
                : 0;
        }

        public int GetPuppetTargetStep(int puppetIndex)
        {
            return puppetIndex >= 0 && puppetIndex < _puppetTargetSteps.Length
                ? _puppetTargetSteps[puppetIndex]
                : 0;
        }

        public string GetDirectionLabel(int step)
        {
            int wrapped = WrapStep(step);
            if (DirectionCount == 8)
            {
                return Compass8Labels[wrapped];
            }

            return "Hướng " + (wrapped + 1) + "/" + DirectionCount;
        }

        public string GetTrayPrompt()
        {
            if (IsSolved)
            {
                return string.Empty;
            }

            if (!AreAllOfferingsPlaced)
            {
                return "[E] Đặt lễ vật lên mâm đồng (" + PlacedOfferingCount + "/" + OfferingCount + ")";
            }

            return "[E] Kiểm tra nghi lễ (cần xoay đúng hướng 4 tượng theo Pháp Đồ)";
        }

        public string GetPuppetPrompt(int puppetIndex)
        {
            if (IsSolved)
            {
                return string.Empty;
            }

            string name = puppetIndex >= 0 && puppetIndex < RomanLabels.Length
                ? RomanLabels[puppetIndex]
                : "#" + (puppetIndex + 1);
            int cur = GetPuppetStep(puppetIndex);
            return "[E] Xoay tượng " + name + " — " + GetDirectionLabel(cur);
        }

        public OfferingInstallOutcome TryPlaceOfferings(InventoryModel inventory)
        {
            if (IsSolved)
            {
                return OfferingInstallOutcome.AlreadySolved;
            }

            int placedNow = 0;
            if (inventory != null)
            {
                for (int i = 0; i < _requiredOfferingIds.Length; i++)
                {
                    if (_offeringPlaced[i])
                    {
                        continue;
                    }

                    string reqId = _requiredOfferingIds[i];
                    if (!string.IsNullOrWhiteSpace(reqId) && inventory.TryConsumeItem(reqId, 1))
                    {
                        _offeringPlaced[i] = true;
                        PlacedOfferingCount++;
                        placedNow++;
                    }
                }
            }

            if (placedNow == 0)
            {
                if (AreAllOfferingsPlaced)
                {
                    if (TryCompleteIfReady())
                    {
                        return OfferingInstallOutcome.SolvedRitual;
                    }

                    _eventBus?.Publish(new ToastNotificationEvent(
                        "Mâm đồng đã đủ lễ vật — hãy xoay 4 tượng rối gỗ theo Pháp Đồ Trấn Yêu."));
                    return OfferingInstallOutcome.AllOfferingsPlaced;
                }

                _eventBus?.Publish(new ToastNotificationEvent(
                    "Thiếu lễ vật cúng mâm đồng (" + PlacedOfferingCount + "/" + OfferingCount + ")."));
                return OfferingInstallOutcome.MissingOfferings;
            }

            if (TryCompleteIfReady())
            {
                return OfferingInstallOutcome.SolvedRitual;
            }

            if (AreAllOfferingsPlaced)
            {
                _eventBus?.Publish(new ToastNotificationEvent(
                    "Đã đặt đủ " + OfferingCount + "/" + OfferingCount + " lễ vật! Hãy xoay 4 tượng rối gỗ theo Pháp Đồ."));
                return OfferingInstallOutcome.AllOfferingsPlaced;
            }

            _eventBus?.Publish(new ToastNotificationEvent(
                "Đã đặt " + PlacedOfferingCount + "/" + OfferingCount + " lễ vật lên mâm đồng."));
            return OfferingInstallOutcome.PlacedPartial;
        }

        public bool RotatePuppet(int puppetIndex, int deltaSteps = 1)
        {
            if (IsSolved || puppetIndex < 0 || puppetIndex >= _puppetCurrentSteps.Length)
            {
                return false;
            }

            _puppetCurrentSteps[puppetIndex] = WrapStep(_puppetCurrentSteps[puppetIndex] + deltaSteps);
            return TryCompleteIfReady();
        }

        private bool TryCompleteIfReady()
        {
            if (IsSolved || !AreAllOfferingsPlaced || !AreAllPuppetsAligned)
            {
                return false;
            }

            IsSolved = true;
            _eventBus?.Publish(new ToastNotificationEvent("Phong ấn phòng thờ đã được giải trừ!"));
            _onSolvedLocal?.Invoke();
            _eventBus?.Publish(new PuzzleSolvedEvent(UniqueId));
            return true;
        }

        public string CaptureStateJson()
        {
            var offeringsList = new List<object>(_offeringPlaced.Length);
            for (int i = 0; i < _offeringPlaced.Length; i++)
            {
                offeringsList.Add(_offeringPlaced[i]);
            }

            var puppetsList = new List<object>(_puppetCurrentSteps.Length);
            for (int i = 0; i < _puppetCurrentSteps.Length; i++)
            {
                puppetsList.Add(_puppetCurrentSteps[i]);
            }

            var dict = new Dictionary<string, object>
            {
                ["isSolved"] = IsSolved,
                ["offerings"] = offeringsList,
                ["puppets"] = puppetsList
            };
            return SimpleJson.Serialize(dict);
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> dict = SimpleJson.DeserializeObject(stateJson);
            if (dict == null)
            {
                return;
            }

            IsSolved = SimpleJson.GetBool(dict, "isSolved", IsSolved);

            List<object> offRaw = dict.TryGetValue("offerings", out object offObj) ? offObj as List<object> : null;
            PlacedOfferingCount = 0;
            for (int i = 0; i < _offeringPlaced.Length; i++)
            {
                bool val = offRaw != null && i < offRaw.Count && offRaw[i] is bool b && b;
                _offeringPlaced[i] = val;
                if (val)
                {
                    PlacedOfferingCount++;
                }
            }

            List<object> pupRaw = dict.TryGetValue("puppets", out object pupObj) ? pupObj as List<object> : null;
            for (int i = 0; i < _puppetCurrentSteps.Length; i++)
            {
                if (pupRaw != null && i < pupRaw.Count)
                {
                    _puppetCurrentSteps[i] = WrapStep(Convert.ToInt32(pupRaw[i]));
                }
            }

            _onRestored?.Invoke();
        }

        private int WrapStep(int step)
        {
            int m = step % DirectionCount;
            return m < 0 ? m + DirectionCount : m;
        }
    }
}
