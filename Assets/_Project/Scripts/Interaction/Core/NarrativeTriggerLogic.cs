using System.Collections.Generic;
using HorrorGame.Core;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Pure C# ISaveable one-shot narrative trigger state.
    /// </summary>
    public sealed class NarrativeTriggerLogic : ISaveable
    {
        public string UniqueId { get; }
        public bool HasTriggered { get; private set; }

        public NarrativeTriggerLogic(string uniqueId)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "narrative_trigger" : uniqueId;
        }

        public bool TryTrigger()
        {
            if (HasTriggered)
            {
                return false;
            }

            HasTriggered = true;
            return true;
        }

        public string CaptureStateJson()
        {
            return SimpleJson.Serialize(new Dictionary<string, object>
            {
                ["hasTriggered"] = HasTriggered
            });
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> dict = SimpleJson.DeserializeObject(stateJson);
            if (dict == null)
            {
                return;
            }

            HasTriggered = SimpleJson.GetBool(dict, "hasTriggered", HasTriggered);
        }
    }
}
