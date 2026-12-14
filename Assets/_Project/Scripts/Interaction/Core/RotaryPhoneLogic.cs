using System;
using System.Collections.Generic;
using HorrorGame.Core;

namespace HorrorGame.Interaction
{
    public enum RotaryPhoneState
    {
        Idle = 0,
        Ringing = 1,
        PlayingCall = 2
    }

    public readonly struct RotaryCallLine
    {
        public readonly string Speaker;
        public readonly string Text;
        public readonly float DurationSeconds;

        public RotaryCallLine(string speaker, string text, float durationSeconds)
        {
            Speaker = speaker ?? string.Empty;
            Text = text ?? string.Empty;
            DurationSeconds = durationSeconds > 0.2f ? durationSeconds : 0.2f;
        }
    }

    public sealed class RotaryCallDefinition
    {
        public int CallIndex { get; }
        public IReadOnlyList<RotaryCallLine> Lines { get; }

        public RotaryCallDefinition(int callIndex, IReadOnlyList<RotaryCallLine> lines)
        {
            CallIndex = callIndex;
            Lines = lines ?? Array.Empty<RotaryCallLine>();
        }
    }

    /// <summary>
    /// Pure C# FSM for the 1994 rotary desk telephone (Idle -> Ringing -> PlayingCall -> Idle).
    /// Persists heard call indices via ISaveable so calls never repeat after Save/Load.
    /// </summary>
    public sealed class RotaryPhoneLogic : ISaveable
    {
        private readonly Dictionary<int, RotaryCallDefinition> _calls = new Dictionary<int, RotaryCallDefinition>();
        private readonly HashSet<int> _heardCalls = new HashSet<int>();
        private readonly EventBus _eventBus;

        private RotaryCallDefinition _activeCall;
        private int _activeLineIndex;
        private float _lineTimer;

        public string UniqueId { get; }
        public RotaryPhoneState State { get; private set; } = RotaryPhoneState.Idle;
        public int ActiveCallIndex => _activeCall != null ? _activeCall.CallIndex : -1;

        public RotaryPhoneLogic(string uniqueId, IEnumerable<RotaryCallDefinition> calls, EventBus eventBus = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "rotary_phone" : uniqueId;
            _eventBus = eventBus;

            if (calls != null)
            {
                foreach (RotaryCallDefinition c in calls)
                {
                    if (c != null)
                    {
                        _calls[c.CallIndex] = c;
                    }
                }
            }
        }

        public bool HasHeardCall(int callIndex) => _heardCalls.Contains(callIndex);

        public bool TriggerCall(int callIndex)
        {
            if (State != RotaryPhoneState.Idle || _heardCalls.Contains(callIndex))
            {
                return false;
            }

            if (!_calls.TryGetValue(callIndex, out RotaryCallDefinition def))
            {
                return false;
            }

            _activeCall = def;
            State = RotaryPhoneState.Ringing;
            _eventBus?.Publish(new RotaryPhoneRingingEvent(UniqueId, callIndex));
            return true;
        }

        public bool Answer()
        {
            if (State != RotaryPhoneState.Ringing || _activeCall == null)
            {
                return false;
            }

            _heardCalls.Add(_activeCall.CallIndex);

            if (_activeCall.Lines.Count == 0)
            {
                _activeCall = null;
                State = RotaryPhoneState.Idle;
                return true;
            }

            State = RotaryPhoneState.PlayingCall;
            _activeLineIndex = 0;
            PublishLine(_activeCall.Lines[0]);
            _lineTimer = _activeCall.Lines[0].DurationSeconds;
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (State != RotaryPhoneState.PlayingCall || _activeCall == null || deltaTime <= 0f)
            {
                return;
            }

            _lineTimer -= deltaTime;
            if (_lineTimer > 0f)
            {
                return;
            }

            _activeLineIndex++;
            if (_activeLineIndex < _activeCall.Lines.Count)
            {
                RotaryCallLine line = _activeCall.Lines[_activeLineIndex];
                PublishLine(line);
                _lineTimer = line.DurationSeconds;
            }
            else
            {
                _activeCall = null;
                _activeLineIndex = 0;
                _lineTimer = 0f;
                State = RotaryPhoneState.Idle;
            }
        }

        public string GetPrompt()
        {
            return State == RotaryPhoneState.Ringing ? "[E] Nhấc ống nghe điện thoại" : string.Empty;
        }

        private void PublishLine(RotaryCallLine line)
        {
            _eventBus?.Publish(new SubtitleRequestedEvent(line.Speaker, line.Text, line.DurationSeconds, interrupt: true));
        }

        public string CaptureStateJson()
        {
            List<string> ids = new List<string>();
            foreach (int idx in _heardCalls)
            {
                ids.Add(idx.ToString());
            }

            return SimpleJson.Serialize(new Dictionary<string, object>
            {
                ["heardCalls"] = string.Join(",", ids)
            });
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> dict = SimpleJson.DeserializeObject(stateJson);
            if (dict == null)
            {
                return;
            }

            _heardCalls.Clear();
            string raw = SimpleJson.GetString(dict, "heardCalls", string.Empty);
            if (!string.IsNullOrWhiteSpace(raw))
            {
                string[] parts = raw.Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    if (int.TryParse(parts[i], out int idx))
                    {
                        _heardCalls.Add(idx);
                    }
                }
            }

            // Reset transient ringing/playing state cleanly on load.
            _activeCall = null;
            _activeLineIndex = 0;
            _lineTimer = 0f;
            State = RotaryPhoneState.Idle;
        }
    }
}
