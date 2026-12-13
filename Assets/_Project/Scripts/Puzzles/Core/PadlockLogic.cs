using System;
using System.Collections.Generic;
using HorrorGame.Core;

namespace HorrorGame.Puzzles
{
    public enum PadlockRotateResult
    {
        Rotated = 0,
        Solved = 1,
        AlreadySolved = 2,
        InvalidWheel = 3
    }

    /// <summary>
    /// Pure C# 4-digit combination padlock model with 0-9 wrap-around wheels,
    /// selection wrapping, code preservation on exit, and ISaveable persistence.
    /// </summary>
    public sealed class PadlockLogic : ISaveable
    {
        public const int WheelCount = 4;

        private readonly EventBus _eventBus;
        private readonly Action _onSolvedLocal;
        private readonly Action _onRestored;
        private readonly int[] _targetDigits = new int[WheelCount];
        private readonly int[] _currentDigits = new int[WheelCount];

        public string UniqueId { get; }
        public bool IsSolved { get; private set; }
        public int SelectedWheelIndex { get; private set; }

        public PadlockLogic(
            string uniqueId,
            string targetCode = "1994",
            EventBus eventBus = null,
            Action onSolvedLocal = null,
            Action onRestored = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "padlock_unnamed" : uniqueId;
            _eventBus = eventBus;
            _onSolvedLocal = onSolvedLocal;
            _onRestored = onRestored;

            ParseTargetCode(targetCode);
        }

        public int GetDigit(int wheelIndex)
        {
            if (wheelIndex < 0 || wheelIndex >= WheelCount)
            {
                return 0;
            }
            return _currentDigits[wheelIndex];
        }

        public string GetCurrentCode()
        {
            var chars = new char[WheelCount];
            for (int i = 0; i < WheelCount; i++)
            {
                chars[i] = (char)('0' + _currentDigits[i]);
            }
            return new string(chars);
        }

        public void SelectWheel(int wheelIndex)
        {
            if (wheelIndex >= 0 && wheelIndex < WheelCount)
            {
                SelectedWheelIndex = wheelIndex;
            }
        }

        public void MoveSelection(int delta)
        {
            if (delta == 0)
            {
                return;
            }

            SelectedWheelIndex = Mod(SelectedWheelIndex + delta, WheelCount);
        }

        public PadlockRotateResult RotateSelectedWheel(int stepDelta)
        {
            return RotateWheel(SelectedWheelIndex, stepDelta);
        }

        public PadlockRotateResult RotateWheel(int wheelIndex, int stepDelta)
        {
            if (IsSolved)
            {
                return PadlockRotateResult.AlreadySolved;
            }

            if (wheelIndex < 0 || wheelIndex >= WheelCount)
            {
                return PadlockRotateResult.InvalidWheel;
            }

            if (stepDelta == 0)
            {
                return PadlockRotateResult.Rotated;
            }

            SelectedWheelIndex = wheelIndex;
            _currentDigits[wheelIndex] = Mod(_currentDigits[wheelIndex] + stepDelta, 10);

            if (IsCodeMatching())
            {
                IsSolved = true;
                // Invoke local scene reactions (e.g. unlocking linked Door) BEFORE publishing auto-save event.
                _onSolvedLocal?.Invoke();
                _eventBus?.Publish(new PuzzleSolvedEvent(UniqueId));
                return PadlockRotateResult.Solved;
            }

            return PadlockRotateResult.Rotated;
        }

        public string CaptureStateJson()
        {
            var digitsList = new List<int>(WheelCount);
            for (int i = 0; i < WheelCount; i++)
            {
                digitsList.Add(_currentDigits[i]);
            }

            var data = new Dictionary<string, object>
            {
                { "isSolved", IsSolved },
                { "digits", digitsList }
            };
            return SimpleJson.Serialize(data);
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> data = SimpleJson.DeserializeObject(stateJson);
            IsSolved = SimpleJson.GetBool(data, "isSolved", false);

            List<int> savedDigits = SimpleJson.GetIntList(data, "digits");
            for (int i = 0; i < WheelCount; i++)
            {
                _currentDigits[i] = i < savedDigits.Count ? Mod(savedDigits[i], 10) : 0;
            }

            _onRestored?.Invoke();
        }

        private bool IsCodeMatching()
        {
            for (int i = 0; i < WheelCount; i++)
            {
                if (_currentDigits[i] != _targetDigits[i])
                {
                    return false;
                }
            }
            return true;
        }

        private void ParseTargetCode(string targetCode)
        {
            string code = string.IsNullOrWhiteSpace(targetCode) ? "0000" : targetCode.Trim();
            for (int i = 0; i < WheelCount; i++)
            {
                if (i < code.Length && code[i] >= '0' && code[i] <= '9')
                {
                    _targetDigits[i] = code[i] - '0';
                }
                else
                {
                    _targetDigits[i] = 0;
                }
            }
        }

        private static int Mod(int value, int modulus)
        {
            int rem = value % modulus;
            return rem < 0 ? rem + modulus : rem;
        }
    }
}
