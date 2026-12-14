using System.Collections.Generic;
using HorrorGame.Core;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Pure C# ISaveable logic for peeking through keyholes or iron gate slits,
    /// tracking first-time observation for scripted horror reveals.
    /// </summary>
    public sealed class PeepholeLogic : ISaveable
    {
        public string UniqueId { get; }
        public bool IsPeeking { get; private set; }
        public bool HasPeekedBefore { get; private set; }

        public PeepholeLogic(string uniqueId)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "peephole" : uniqueId;
        }

        public bool TryEnterPeek(out bool isFirstTime)
        {
            isFirstTime = false;
            if (IsPeeking)
            {
                return false;
            }

            IsPeeking = true;
            if (!HasPeekedBefore)
            {
                HasPeekedBefore = true;
                isFirstTime = true;
            }

            return true;
        }

        public bool TryExitPeek()
        {
            if (!IsPeeking)
            {
                return false;
            }

            IsPeeking = false;
            return true;
        }

        public string CaptureStateJson()
        {
            return SimpleJson.Serialize(new Dictionary<string, object>
            {
                ["hasPeeked"] = HasPeekedBefore
            });
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> dict = SimpleJson.DeserializeObject(stateJson);
            if (dict == null)
            {
                return;
            }

            HasPeekedBefore = SimpleJson.GetBool(dict, "hasPeeked", HasPeekedBefore);
            IsPeeking = false;
        }
    }
}
