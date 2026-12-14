using System.Collections.Generic;

namespace HorrorGame.UI
{
    public readonly struct SubtitleEntry
    {
        public readonly string Speaker;
        public readonly string Text;
        public readonly float DurationSeconds;

        public SubtitleEntry(string speaker, string text, float durationSeconds)
        {
            Speaker = speaker ?? string.Empty;
            Text = text ?? string.Empty;
            DurationSeconds = durationSeconds > 0.2f ? durationSeconds : 0.2f;
        }
    }

    /// <summary>
    /// Pure C# subtitle queue supporting sequential playback, interrupt priority, and auto-clear.
    /// </summary>
    public sealed class SubtitleLogic
    {
        private readonly Queue<SubtitleEntry> _queue = new Queue<SubtitleEntry>();
        private SubtitleEntry _current;
        private float _remainingSeconds;

        public bool HasActiveSubtitle => !string.IsNullOrEmpty(_current.Text);
        public string CurrentSpeaker => _current.Speaker ?? string.Empty;
        public string CurrentText => _current.Text ?? string.Empty;
        public int QueuedCount => _queue.Count;

        public void Enqueue(string speaker, string text, float durationSeconds = 3.5f, bool interrupt = false)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            SubtitleEntry entry = new SubtitleEntry(speaker, text.Trim(), durationSeconds);
            if (interrupt)
            {
                _queue.Clear();
                _current = entry;
                _remainingSeconds = entry.DurationSeconds;
                return;
            }

            if (!HasActiveSubtitle)
            {
                _current = entry;
                _remainingSeconds = entry.DurationSeconds;
                return;
            }

            _queue.Enqueue(entry);
        }

        public void Tick(float deltaTime)
        {
            if (!HasActiveSubtitle || deltaTime <= 0f)
            {
                return;
            }

            _remainingSeconds -= deltaTime;
            if (_remainingSeconds > 0f)
            {
                return;
            }

            if (_queue.Count > 0)
            {
                _current = _queue.Dequeue();
                _remainingSeconds = _current.DurationSeconds;
            }
            else
            {
                _current = default;
                _remainingSeconds = 0f;
            }
        }

        public void Clear()
        {
            _queue.Clear();
            _current = default;
            _remainingSeconds = 0f;
        }
    }
}
