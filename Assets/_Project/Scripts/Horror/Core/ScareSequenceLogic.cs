using System;
using System.Collections.Generic;
using HorrorGame.Core;

namespace HorrorGame.Horror
{
    /// <summary>
    /// Pure C# sequential horror scare coordinator supporting triggerOnce, timed steps,
    /// and ISaveable replay prevention across Save/Load.
    /// </summary>
    public sealed class ScareSequenceLogic : ISaveable
    {
        private const float Epsilon = 0.00001f;

        private readonly float[] _stepDelays;
        private float _stepElapsed;

        public string UniqueId { get; }
        public bool TriggerOnce { get; }
        public bool HasTriggered { get; private set; }
        public bool IsRunning { get; private set; }
        public int CurrentStepIndex { get; private set; }

        public ScareSequenceLogic(
            string uniqueId,
            IReadOnlyList<float> stepDelays,
            bool triggerOnce = true)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "scare_unnamed" : uniqueId;
            TriggerOnce = triggerOnce;

            if (stepDelays == null || stepDelays.Count == 0)
            {
                _stepDelays = Array.Empty<float>();
            }
            else
            {
                _stepDelays = new float[stepDelays.Count];
                for (int i = 0; i < stepDelays.Count; i++)
                {
                    _stepDelays[i] = Math.Max(0f, stepDelays[i]);
                }
            }
        }

        public bool TryTrigger()
        {
            if (IsRunning)
            {
                return false;
            }

            if (TriggerOnce && HasTriggered)
            {
                return false;
            }

            HasTriggered = true;
            CurrentStepIndex = 0;
            _stepElapsed = 0f;
            IsRunning = _stepDelays.Length > 0;
            return true;
        }

        public void Tick(float deltaTime, Action<int> onStepTriggered)
        {
            if (!IsRunning || deltaTime < 0f)
            {
                return;
            }

            _stepElapsed += deltaTime;

            while (IsRunning && CurrentStepIndex < _stepDelays.Length)
            {
                float requiredDelay = _stepDelays[CurrentStepIndex];
                if (_stepElapsed + Epsilon < requiredDelay)
                {
                    break;
                }

                _stepElapsed = Math.Max(0f, _stepElapsed - requiredDelay);
                int firedIndex = CurrentStepIndex;
                CurrentStepIndex++;

                if (CurrentStepIndex >= _stepDelays.Length)
                {
                    IsRunning = false;
                }

                onStepTriggered?.Invoke(firedIndex);
            }
        }

        public string CaptureStateJson()
        {
            var data = new Dictionary<string, object>
            {
                { "hasTriggered", HasTriggered }
            };
            return SimpleJson.Serialize(data);
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> data = SimpleJson.DeserializeObject(stateJson);
            HasTriggered = SimpleJson.GetBool(data, "hasTriggered", false);
            IsRunning = false;
            CurrentStepIndex = 0;
            _stepElapsed = 0f;
        }
    }
}
