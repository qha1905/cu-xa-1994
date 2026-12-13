using System.Collections.Generic;
using HorrorGame.Core;

namespace HorrorGame.Tests.Fakes
{
    public sealed class InMemorySaveStorage : ISaveStorage
    {
        private readonly Dictionary<string, string> _slots = new Dictionary<string, string>();

        public void Write(string slotName, string content)
        {
            _slots[slotName] = content;
        }

        public bool TryRead(string slotName, out string content)
        {
            return _slots.TryGetValue(slotName, out content);
        }

        public bool Exists(string slotName)
        {
            return _slots.ContainsKey(slotName);
        }

        public void Delete(string slotName)
        {
            _slots.Remove(slotName);
        }

        public string GetRawContent(string slotName)
        {
            return _slots.TryGetValue(slotName, out string content) ? content : null;
        }
    }
}
