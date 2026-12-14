using System;
using System.Collections.Generic;
using HorrorGame.Core;

namespace HorrorGame.Horror
{
    public readonly struct StatueShiftStepResult
    {
        public readonly int PoseIndex;
        public readonly bool JustShifted;

        public StatueShiftStepResult(int poseIndex, bool justShifted)
        {
            PoseIndex = poseIndex;
            JustShifted = justShifted;
        }
    }

    /// <summary>
    /// Pure C# horror behavior for wooden puppets/statues that subtly turn their head or change pose
    /// only when the player has observed them and then looks away (out of camera view), persisting via ISaveable.
    /// </summary>
    public sealed class StatueShiftLogic : ISaveable
    {
        private readonly Action _onRestored;

        public string UniqueId { get; }
        public int PoseCount { get; }
        public float ShiftCooldownSeconds { get; }
        public bool RequirePriorObservation { get; }
        public bool LoopPoses { get; }

        public int CurrentPoseIndex { get; private set; }
        public bool HasBeenObserved { get; private set; }
        public float CooldownRemaining { get; private set; }
        public int TotalShifts { get; private set; }

        public StatueShiftLogic(
            string uniqueId,
            int poseCount = 3,
            float shiftCooldownSeconds = 3.0f,
            bool requirePriorObservation = true,
            bool loopPoses = false,
            Action onRestored = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "statue_shift" : uniqueId;
            PoseCount = Math.Max(2, poseCount);
            ShiftCooldownSeconds = Math.Max(0.1f, shiftCooldownSeconds);
            RequirePriorObservation = requirePriorObservation;
            LoopPoses = loopPoses;
            _onRestored = onRestored;
        }

        public StatueShiftStepResult Tick(float deltaTime, bool isPlayerLooking, bool isPlayerInRange)
        {
            if (deltaTime < 0f)
            {
                return new StatueShiftStepResult(CurrentPoseIndex, false);
            }

            if (CooldownRemaining > 0f)
            {
                CooldownRemaining = Math.Max(0f, CooldownRemaining - deltaTime);
            }

            if (!isPlayerInRange)
            {
                return new StatueShiftStepResult(CurrentPoseIndex, false);
            }

            if (isPlayerLooking)
            {
                HasBeenObserved = true;
                return new StatueShiftStepResult(CurrentPoseIndex, false);
            }

            // Player is in range and NOT looking at the statue
            if (RequirePriorObservation && !HasBeenObserved)
            {
                return new StatueShiftStepResult(CurrentPoseIndex, false);
            }

            if (CooldownRemaining > 0f)
            {
                return new StatueShiftStepResult(CurrentPoseIndex, false);
            }

            if (!LoopPoses && CurrentPoseIndex >= PoseCount - 1)
            {
                return new StatueShiftStepResult(CurrentPoseIndex, false);
            }

            CurrentPoseIndex = (CurrentPoseIndex + 1) % PoseCount;
            TotalShifts++;
            HasBeenObserved = false;
            CooldownRemaining = ShiftCooldownSeconds;
            return new StatueShiftStepResult(CurrentPoseIndex, true);
        }

        public string CaptureStateJson()
        {
            var dict = new Dictionary<string, object>
            {
                ["poseIndex"] = CurrentPoseIndex,
                ["observed"] = HasBeenObserved,
                ["shifts"] = TotalShifts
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

            int restoredPose = SimpleJson.GetInt(dict, "poseIndex", CurrentPoseIndex);
            CurrentPoseIndex = Math.Max(0, Math.Min(PoseCount - 1, restoredPose));
            HasBeenObserved = SimpleJson.GetBool(dict, "observed", HasBeenObserved);
            TotalShifts = Math.Max(0, SimpleJson.GetInt(dict, "shifts", TotalShifts));
            CooldownRemaining = 0f;
            _onRestored?.Invoke();
        }
    }
}
