using System;
using System.Collections.Generic;
using System.Globalization;
using HorrorGame.Core;

namespace HorrorGame.Inventory
{
    /// <summary>
    /// Pure C# Inventory and CollectedNotes model keeping gameplay Items strictly separate from narrative Notes.
    /// </summary>
    public sealed class InventoryModel : ISaveable
    {
        private readonly EventBus _eventBus;
        private readonly Dictionary<string, int> _itemCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<string> _itemOrder = new List<string>();
        private readonly List<string> _collectedNotes = new List<string>();
        private readonly HashSet<string> _collectedNoteSet = new HashSet<string>(StringComparer.Ordinal);

        public string UniqueId { get; }
        public IReadOnlyList<string> CollectedNoteIds => _collectedNotes;

        public InventoryModel(EventBus eventBus = null, string uniqueId = "player_inventory")
        {
            _eventBus = eventBus;
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "player_inventory" : uniqueId;
        }

        public bool AddItem(string itemId, int quantity = 1)
        {
            if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0)
            {
                return false;
            }

            if (_itemCounts.TryGetValue(itemId, out int existing))
            {
                _itemCounts[itemId] = existing + quantity;
            }
            else
            {
                _itemCounts[itemId] = quantity;
                _itemOrder.Add(itemId);
            }

            _eventBus?.Publish(new InventoryChangedEvent(itemId, _itemCounts[itemId], quantity));
            return true;
        }

        public bool HasItem(string itemId, int minQuantity = 1)
        {
            if (string.IsNullOrWhiteSpace(itemId) || minQuantity <= 0)
            {
                return false;
            }

            return _itemCounts.TryGetValue(itemId, out int count) && count >= minQuantity;
        }

        public int GetItemCount(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return 0;
            }

            return _itemCounts.TryGetValue(itemId, out int count) ? count : 0;
        }

        public bool TryConsumeItem(string itemId, int quantity = 1)
        {
            if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0)
            {
                return false;
            }

            if (!_itemCounts.TryGetValue(itemId, out int existing) || existing < quantity)
            {
                return false;
            }

            int remaining = existing - quantity;
            if (remaining <= 0)
            {
                _itemCounts.Remove(itemId);
                _itemOrder.Remove(itemId);
                remaining = 0;
            }
            else
            {
                _itemCounts[itemId] = remaining;
            }

            _eventBus?.Publish(new InventoryChangedEvent(itemId, remaining, -quantity));
            return true;
        }

        public IReadOnlyList<string> GetOwnedItemIds()
        {
            return _itemOrder;
        }

        public bool TryCollectNote(string noteId)
        {
            if (string.IsNullOrWhiteSpace(noteId))
            {
                return false;
            }

            if (!_collectedNoteSet.Add(noteId))
            {
                return false;
            }

            _collectedNotes.Add(noteId);
            _eventBus?.Publish(new NoteCollectedEvent(noteId));
            return true;
        }

        public bool HasCollectedNote(string noteId)
        {
            return !string.IsNullOrWhiteSpace(noteId) && _collectedNoteSet.Contains(noteId);
        }

        public string CaptureStateJson()
        {
            var itemsMap = new Dictionary<string, object>();
            for (int i = 0; i < _itemOrder.Count; i++)
            {
                string id = _itemOrder[i];
                if (_itemCounts.TryGetValue(id, out int count) && count > 0)
                {
                    itemsMap[id] = count;
                }
            }

            var root = new Dictionary<string, object>
            {
                { "itemOrder", new List<string>(_itemOrder) },
                { "items", itemsMap },
                { "collectedNotes", new List<string>(_collectedNotes) }
            };
            return SimpleJson.Serialize(root);
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> root = SimpleJson.DeserializeObject(stateJson);

            _itemCounts.Clear();
            _itemOrder.Clear();
            _collectedNotes.Clear();
            _collectedNoteSet.Clear();

            if (root.TryGetValue("items", out object itemsObj) && itemsObj is Dictionary<string, object> itemsMap)
            {
                List<string> savedOrder = SimpleJson.GetStringList(root, "itemOrder");
                var seen = new HashSet<string>(StringComparer.Ordinal);

                for (int i = 0; i < savedOrder.Count; i++)
                {
                    string id = savedOrder[i];
                    if (itemsMap.TryGetValue(id, out object rawCount) && rawCount != null)
                    {
                        int count = Convert.ToInt32(rawCount, CultureInfo.InvariantCulture);
                        if (count > 0 && seen.Add(id))
                        {
                            _itemCounts[id] = count;
                            _itemOrder.Add(id);
                        }
                    }
                }

                foreach (KeyValuePair<string, object> pair in itemsMap)
                {
                    if (pair.Value != null && !seen.Contains(pair.Key))
                    {
                        int count = Convert.ToInt32(pair.Value, CultureInfo.InvariantCulture);
                        if (count > 0)
                        {
                            _itemCounts[pair.Key] = count;
                            _itemOrder.Add(pair.Key);
                        }
                    }
                }
            }

            List<string> notes = SimpleJson.GetStringList(root, "collectedNotes");
            for (int i = 0; i < notes.Count; i++)
            {
                string noteId = notes[i];
                if (!string.IsNullOrWhiteSpace(noteId) && _collectedNoteSet.Add(noteId))
                {
                    _collectedNotes.Add(noteId);
                }
            }

            _eventBus?.Publish(new InventoryChangedEvent(string.Empty, _itemOrder.Count, 0));
        }
    }
}
