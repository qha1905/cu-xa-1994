using System;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Inventory;

namespace HorrorGame.Puzzles
{
    public enum RadioInteractOutcome
    {
        OpenedTuner = 0,
        CassetteInsertedAndOpened = 1,
        MissingCassette = 2,
        AlreadySolved = 3
    }

    /// <summary>
    /// Pure C# radio frequency tuner puzzle logic with optional cassette tape prerequisite,
    /// continuous signal clarity calculation [0..1], hold-to-lock solve detection, auto-save event publishing,
    /// and ISaveable JSON persistence.
    /// </summary>
    public sealed class RadioTunerLogic : ISaveable
    {
        private readonly EventBus _eventBus;
        private readonly Action _onSolvedLocal;
        private readonly Action _onRestored;

        public string UniqueId { get; }
        public float MinFrequency { get; }
        public float MaxFrequency { get; }
        public float TargetFrequency { get; }
        public float Tolerance { get; }
        public float LockHoldDuration { get; }
        public string RequiredCassetteItemId { get; }
        public string RequiredCassetteDisplayName { get; }
        public bool ConsumeCassetteOnInsert { get; }
        public string ClueToastMessage { get; }

        public float CurrentFrequency { get; private set; }
        public float LockHoldElapsed { get; private set; }
        public bool HasCassetteInserted { get; private set; }
        public bool IsSolved { get; private set; }

        public float NormalizedDial =>
            MaxFrequency > MinFrequency
                ? CoreMath.Clamp01((CurrentFrequency - MinFrequency) / (MaxFrequency - MinFrequency))
                : 0f;

        public float SignalClarity
        {
            get
            {
                if (!HasCassetteInserted)
                {
                    return 0f;
                }

                float dist = Math.Abs(CurrentFrequency - TargetFrequency);
                float falloffRange = Math.Max(Tolerance * 4f, 1.5f);
                return CoreMath.Clamp01(1f - dist / falloffRange);
            }
        }

        public bool IsWithinTargetBand =>
            HasCassetteInserted && Math.Abs(CurrentFrequency - TargetFrequency) <= Tolerance;

        public RadioTunerLogic(
            string uniqueId,
            float minFrequency = 88.0f,
            float maxFrequency = 108.0f,
            float startFrequency = 89.0f,
            float targetFrequency = 94.5f,
            float tolerance = 0.6f,
            float lockHoldDuration = 1.2f,
            string requiredCassetteItemId = "",
            string requiredCassetteDisplayName = "Băng Cassette cổ",
            bool consumeCassetteOnInsert = true,
            string clueToastMessage = "Đã bắt được sóng đài 94.5 MHz! Giọng nói vọng lại: 'Cây kéo giấu trong gian bếp quê...'",
            EventBus eventBus = null,
            Action onSolvedLocal = null,
            Action onRestored = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "radio_tuner" : uniqueId;
            MinFrequency = minFrequency;
            MaxFrequency = maxFrequency > minFrequency ? maxFrequency : minFrequency + 20f;
            TargetFrequency = CoreMath.Clamp(targetFrequency, MinFrequency, MaxFrequency);
            CurrentFrequency = CoreMath.Clamp(startFrequency, MinFrequency, MaxFrequency);
            Tolerance = Math.Max(0.1f, tolerance);
            LockHoldDuration = Math.Max(0.1f, lockHoldDuration);
            RequiredCassetteItemId = requiredCassetteItemId ?? string.Empty;
            RequiredCassetteDisplayName = string.IsNullOrWhiteSpace(requiredCassetteDisplayName)
                ? RequiredCassetteItemId
                : requiredCassetteDisplayName;
            ConsumeCassetteOnInsert = consumeCassetteOnInsert;
            ClueToastMessage = clueToastMessage ?? string.Empty;
            HasCassetteInserted = string.IsNullOrWhiteSpace(RequiredCassetteItemId);
            _eventBus = eventBus;
            _onSolvedLocal = onSolvedLocal;
            _onRestored = onRestored;
        }

        public string GetInteractionPrompt()
        {
            if (IsSolved)
            {
                return string.Empty;
            }

            if (!HasCassetteInserted)
            {
                return "[E] Lắp " + RequiredCassetteDisplayName + " & dò sóng Radio";
            }

            return "[E] Dò sóng Radio (" + CurrentFrequency.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MHz)";
        }

        public RadioInteractOutcome TryOpen(InventoryModel inventory)
        {
            if (IsSolved)
            {
                return RadioInteractOutcome.AlreadySolved;
            }

            if (!HasCassetteInserted)
            {
                if (inventory == null || !inventory.HasItem(RequiredCassetteItemId, 1))
                {
                    _eventBus?.Publish(new ToastNotificationEvent(
                        "Đài radio hỏng băng từ — cần tìm " + RequiredCassetteDisplayName + "."));
                    return RadioInteractOutcome.MissingCassette;
                }

                if (ConsumeCassetteOnInsert)
                {
                    inventory.TryConsumeItem(RequiredCassetteItemId, 1);
                }

                HasCassetteInserted = true;
                _eventBus?.Publish(new ToastNotificationEvent("Đã lắp " + RequiredCassetteDisplayName + ". Hãy dò đúng tần số!"));
                return RadioInteractOutcome.CassetteInsertedAndOpened;
            }

            return RadioInteractOutcome.OpenedTuner;
        }

        public void AdjustFrequency(float deltaMhz)
        {
            if (IsSolved || !HasCassetteInserted)
            {
                return;
            }

            CurrentFrequency = CoreMath.Clamp(CurrentFrequency + deltaMhz, MinFrequency, MaxFrequency);
            if (!IsWithinTargetBand)
            {
                LockHoldElapsed = 0f;
            }
        }

        public bool Tick(float deltaTime)
        {
            if (IsSolved || !HasCassetteInserted || deltaTime <= 0f)
            {
                return false;
            }

            if (IsWithinTargetBand)
            {
                LockHoldElapsed += deltaTime;
                if (LockHoldElapsed >= LockHoldDuration)
                {
                    IsSolved = true;
                    CurrentFrequency = TargetFrequency;
                    if (!string.IsNullOrWhiteSpace(ClueToastMessage))
                    {
                        _eventBus?.Publish(new ToastNotificationEvent(ClueToastMessage));
                    }

                    _onSolvedLocal?.Invoke();
                    _eventBus?.Publish(new PuzzleSolvedEvent(UniqueId));
                    return true;
                }
            }
            else
            {
                LockHoldElapsed = Math.Max(0f, LockHoldElapsed - deltaTime * 2f);
            }

            return false;
        }

        public string CaptureStateJson()
        {
            var dict = new Dictionary<string, object>
            {
                ["isSolved"] = IsSolved,
                ["hasCassette"] = HasCassetteInserted,
                ["freq"] = CurrentFrequency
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
            HasCassetteInserted = SimpleJson.GetBool(dict, "hasCassette", HasCassetteInserted);
            CurrentFrequency = CoreMath.Clamp(
                SimpleJson.GetFloat(dict, "freq", CurrentFrequency),
                MinFrequency,
                MaxFrequency);
            LockHoldElapsed = IsSolved ? LockHoldDuration : 0f;
            _onRestored?.Invoke();
        }
    }
}
