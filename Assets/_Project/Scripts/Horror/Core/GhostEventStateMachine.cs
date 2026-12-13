using System;
using System.Collections.Generic;
using HorrorGame.Core;

namespace HorrorGame.Horror
{
    public enum GhostEventState
    {
        Dormant = 0,
        Appearing = 1,
        Active = 2,
        Vanishing = 3
    }

    public enum GhostScenarioType
    {
        FlashAppear = 0,
        PeekAndVanish = 1
    }

    public readonly struct GhostEventStepResult
    {
        public readonly GhostEventState State;
        public readonly float VisibilityAlpha;
        public readonly bool JustStartedAppearing;
        public readonly bool JustStartedVanishing;
        public readonly bool JustCompleted;

        public GhostEventStepResult(
            GhostEventState state,
            float visibilityAlpha,
            bool justStartedAppearing,
            bool justStartedVanishing,
            bool justCompleted)
        {
            State = state;
            VisibilityAlpha = visibilityAlpha;
            JustStartedAppearing = justStartedAppearing;
            JustStartedVanishing = justStartedVanishing;
            JustCompleted = justCompleted;
        }
    }

    /// <summary>
    /// Pure C# 4-state GhostEvent state machine (Dormant -> Appearing -> Active -> Vanishing)
    /// supporting FlashAppear and PeekAndVanish scenarios with ISaveable completion persistence.
    /// </summary>
    public sealed class GhostEventStateMachine : ISaveable
    {
        private const float Epsilon = 0.00001f;

        private readonly Action _onRestored;
        private float _stateElapsed;

        public string UniqueId { get; }
        public GhostScenarioType Scenario { get; }
        public float AppearDuration { get; }
        public float ActiveDuration { get; }
        public float VanishDuration { get; }
        public float LookDetectTime { get; }
        public bool TriggerOnce { get; }

        public GhostEventState CurrentState { get; private set; } = GhostEventState.Dormant;
        public float VisibilityAlpha { get; private set; }
        public float LookAccumulatedTime { get; private set; }
        public bool HasCompleted { get; private set; }

        public GhostEventStateMachine(
            string uniqueId,
            GhostScenarioType scenario = GhostScenarioType.FlashAppear,
            float appearDuration = 0.2f,
            float activeDuration = 1.2f,
            float vanishDuration = 0.2f,
            float lookDetectTime = 0.35f,
            bool triggerOnce = true,
            Action onRestored = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "ghost_event" : uniqueId;
            Scenario = scenario;
            AppearDuration = Math.Max(0f, appearDuration);
            ActiveDuration = Math.Max(0f, activeDuration);
            VanishDuration = Math.Max(0f, vanishDuration);
            LookDetectTime = Math.Max(0.01f, lookDetectTime);
            TriggerOnce = triggerOnce;
            _onRestored = onRestored;
        }

        public bool TryTrigger()
        {
            if (CurrentState != GhostEventState.Dormant)
            {
                return false;
            }

            if (TriggerOnce && HasCompleted)
            {
                return false;
            }

            CurrentState = GhostEventState.Appearing;
            _stateElapsed = 0f;
            LookAccumulatedTime = 0f;
            VisibilityAlpha = AppearDuration <= Epsilon ? 1f : 0f;
            return true;
        }

        public GhostEventStepResult Tick(float deltaTime, bool isPlayerLookingAtGhost)
        {
            if (deltaTime <= 0f || CurrentState == GhostEventState.Dormant)
            {
                return new GhostEventStepResult(CurrentState, VisibilityAlpha, false, false, false);
            }

            bool justVanished = false;
            bool justCompleted = false;

            switch (CurrentState)
            {
                case GhostEventState.Appearing:
                    _stateElapsed += deltaTime;
                    if (AppearDuration <= Epsilon || _stateElapsed + Epsilon >= AppearDuration)
                    {
                        CurrentState = GhostEventState.Active;
                        _stateElapsed = 0f;
                        LookAccumulatedTime = 0f;
                        VisibilityAlpha = 1f;
                    }
                    else
                    {
                        VisibilityAlpha = CoreMath.Clamp01(_stateElapsed / AppearDuration);
                    }
                    break;

                case GhostEventState.Active:
                    _stateElapsed += deltaTime;
                    VisibilityAlpha = 1f;

                    bool shouldVanish = false;
                    if (Scenario == GhostScenarioType.FlashAppear)
                    {
                        shouldVanish = _stateElapsed + Epsilon >= ActiveDuration;
                    }
                    else
                    {
                        if (isPlayerLookingAtGhost)
                        {
                            LookAccumulatedTime += deltaTime;
                        }
                        else
                        {
                            LookAccumulatedTime = 0f;
                        }

                        bool lookedLongEnough = LookAccumulatedTime + Epsilon >= LookDetectTime;
                        bool timedOut = ActiveDuration > Epsilon && _stateElapsed + Epsilon >= ActiveDuration;
                        shouldVanish = lookedLongEnough || timedOut;
                    }

                    if (shouldVanish)
                    {
                        justVanished = true;
                        if (VanishDuration <= Epsilon)
                        {
                            CompleteToDormant();
                            justCompleted = true;
                        }
                        else
                        {
                            CurrentState = GhostEventState.Vanishing;
                            _stateElapsed = 0f;
                        }
                    }
                    break;

                case GhostEventState.Vanishing:
                    _stateElapsed += deltaTime;
                    if (VanishDuration <= Epsilon || _stateElapsed + Epsilon >= VanishDuration)
                    {
                        CompleteToDormant();
                        justCompleted = true;
                    }
                    else
                    {
                        VisibilityAlpha = CoreMath.Clamp01(1f - (_stateElapsed / VanishDuration));
                    }
                    break;
            }

            return new GhostEventStepResult(CurrentState, VisibilityAlpha, false, justVanished, justCompleted);
        }

        public string CaptureStateJson()
        {
            var data = new Dictionary<string, object>
            {
                { "hasCompleted", HasCompleted }
            };
            return SimpleJson.Serialize(data);
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> data = SimpleJson.DeserializeObject(stateJson);
            HasCompleted = SimpleJson.GetBool(data, "hasCompleted", false);
            CurrentState = GhostEventState.Dormant;
            _stateElapsed = 0f;
            LookAccumulatedTime = 0f;
            VisibilityAlpha = 0f;
            _onRestored?.Invoke();
        }

        private void CompleteToDormant()
        {
            CurrentState = GhostEventState.Dormant;
            _stateElapsed = 0f;
            LookAccumulatedTime = 0f;
            VisibilityAlpha = 0f;
            HasCompleted = true;
        }
    }
}
