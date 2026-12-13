using System;
using System.Collections.Generic;

namespace HorrorGame.Core
{
    /// <summary>
    /// Coordinates JSON persistence across all registered ISaveable objects using an injected ISaveStorage seam.
    /// Automatically saves when PuzzleSolvedEvent is published on the EventBus.
    /// </summary>
    public sealed class SaveSystem : IDisposable
    {
        public const string DefaultSlot = "default";
        public const int CurrentFormatVersion = 1;

        private readonly ISaveStorage _storage;
        private readonly EventBus _eventBus;
        private readonly string _autoSaveSlot;
        private readonly Dictionary<string, ISaveable> _saveables = new Dictionary<string, ISaveable>();
        private bool _disposed;

        public SaveSystem(ISaveStorage storage, EventBus eventBus = null, string autoSaveSlot = DefaultSlot)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _eventBus = eventBus;
            _autoSaveSlot = string.IsNullOrWhiteSpace(autoSaveSlot) ? DefaultSlot : autoSaveSlot;
            _eventBus?.Subscribe<PuzzleSolvedEvent>(OnPuzzleSolved);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _eventBus?.Unsubscribe<PuzzleSolvedEvent>(OnPuzzleSolved);
        }

        public void Register(ISaveable saveable)
        {
            if (saveable == null || string.IsNullOrWhiteSpace(saveable.UniqueId))
            {
                return;
            }

            _saveables[saveable.UniqueId] = saveable;
        }

        public void Unregister(ISaveable saveable)
        {
            if (saveable == null || string.IsNullOrWhiteSpace(saveable.UniqueId))
            {
                return;
            }

            if (_saveables.TryGetValue(saveable.UniqueId, out ISaveable existing) && ReferenceEquals(existing, saveable))
            {
                _saveables.Remove(saveable.UniqueId);
            }
        }

        public bool Save(string slotName = DefaultSlot)
        {
            string normalizedSlot = string.IsNullOrWhiteSpace(slotName) ? DefaultSlot : slotName;
            try
            {
                var entries = new Dictionary<string, object>();
                foreach (KeyValuePair<string, ISaveable> pair in _saveables)
                {
                    entries[pair.Key] = pair.Value.CaptureStateJson() ?? "{}";
                }

                var root = new Dictionary<string, object>
                {
                    { "version", CurrentFormatVersion },
                    { "entries", entries }
                };

                string payload = SimpleJson.Serialize(root);
                _storage.Write(normalizedSlot, payload);
                _eventBus?.Publish(new SaveCompletedEvent(normalizedSlot, true));
                return true;
            }
            catch
            {
                _eventBus?.Publish(new SaveCompletedEvent(normalizedSlot, false));
                return false;
            }
        }

        public bool Load(string slotName = DefaultSlot)
        {
            string normalizedSlot = string.IsNullOrWhiteSpace(slotName) ? DefaultSlot : slotName;
            if (!_storage.TryRead(normalizedSlot, out string payload) || string.IsNullOrWhiteSpace(payload))
            {
                _eventBus?.Publish(new LoadCompletedEvent(normalizedSlot, false));
                return false;
            }

            try
            {
                Dictionary<string, object> root = SimpleJson.DeserializeObject(payload);
                if (!root.TryGetValue("entries", out object entriesObj) || !(entriesObj is Dictionary<string, object> entries))
                {
                    _eventBus?.Publish(new LoadCompletedEvent(normalizedSlot, false));
                    return false;
                }

                foreach (KeyValuePair<string, ISaveable> pair in _saveables)
                {
                    if (entries.TryGetValue(pair.Key, out object stateObj) && stateObj is string stateJson)
                    {
                        pair.Value.RestoreStateJson(stateJson);
                    }
                }

                _eventBus?.Publish(new LoadCompletedEvent(normalizedSlot, true));
                return true;
            }
            catch
            {
                _eventBus?.Publish(new LoadCompletedEvent(normalizedSlot, false));
                return false;
            }
        }

        public bool HasSave(string slotName = DefaultSlot)
        {
            string normalizedSlot = string.IsNullOrWhiteSpace(slotName) ? DefaultSlot : slotName;
            return _storage.Exists(normalizedSlot);
        }

        public void DeleteSave(string slotName = DefaultSlot)
        {
            string normalizedSlot = string.IsNullOrWhiteSpace(slotName) ? DefaultSlot : slotName;
            _storage.Delete(normalizedSlot);
        }

        private void OnPuzzleSolved(PuzzleSolvedEvent _)
        {
            Save(_autoSaveSlot);
        }
    }
}
