using System;
using System.Collections.Generic;
using HorrorGame.Core;

namespace HorrorGame.Puzzles
{
    /// <summary>
    /// Pure C# logic for the Zone 2B Room 301 Grandfather Clock puzzle (target 02:15).
    /// Hour [0..11], Minute [0..55] in 5-minute steps.
    /// </summary>
    public sealed class ClockPuzzleLogic : ISaveable
    {
        private readonly EventBus _eventBus;
        private readonly Action _onSolved;

        public string UniqueId { get; }
        public int TargetHour { get; }
        public int TargetMinute { get; }
        public int CurrentHour { get; private set; }
        public int CurrentMinute { get; private set; }
        public bool IsSolved { get; private set; }

        public ClockPuzzleLogic(
            string uniqueId,
            int targetHour = 2,
            int targetMinute = 15,
            int initialHour = 12,
            int initialMinute = 0,
            EventBus eventBus = null,
            Action onSolved = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "dt_clock_z2b" : uniqueId;
            TargetHour = ((targetHour % 12) + 12) % 12;
            TargetMinute = (((targetMinute / 5) * 5 % 60) + 60) % 60;
            CurrentHour = ((initialHour % 12) + 12) % 12;
            CurrentMinute = (((initialMinute / 5) * 5 % 60) + 60) % 60;
            _eventBus = eventBus;
            _onSolved = onSolved;
        }

        public bool AdjustHour(int deltaSteps)
        {
            if (IsSolved || deltaSteps == 0)
            {
                return false;
            }

            CurrentHour = (((CurrentHour + deltaSteps) % 12) + 12) % 12;
            CheckSolved();
            return true;
        }

        public bool AdjustMinute(int deltaSteps)
        {
            if (IsSolved || deltaSteps == 0)
            {
                return false;
            }

            CurrentMinute = (((CurrentMinute + deltaSteps * 5) % 60) + 60) % 60;
            CheckSolved();
            return true;
        }

        public string GetFormattedTime()
        {
            int displayHour = CurrentHour == 0 ? 12 : CurrentHour;
            return $"{displayHour:00}:{CurrentMinute:00}";
        }

        private void CheckSolved()
        {
            if (IsSolved || CurrentHour != TargetHour || CurrentMinute != TargetMinute)
            {
                return;
            }

            IsSolved = true;
            _onSolved?.Invoke();
            _eventBus?.Publish(new PuzzleSolvedEvent(UniqueId));
        }

        public string CaptureStateJson()
        {
            return SimpleJson.Serialize(new Dictionary<string, object>
            {
                ["hour"] = CurrentHour,
                ["minute"] = CurrentMinute,
                ["isSolved"] = IsSolved
            });
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> dict = SimpleJson.DeserializeObject(stateJson);
            if (dict == null)
            {
                return;
            }

            CurrentHour = ((SimpleJson.GetInt(dict, "hour", CurrentHour) % 12) + 12) % 12;
            CurrentMinute = (((SimpleJson.GetInt(dict, "minute", CurrentMinute) / 5) * 5 % 60) + 60) % 60;
            IsSolved = SimpleJson.GetBool(dict, "isSolved", IsSolved);
        }
    }
}
