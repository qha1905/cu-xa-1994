using System;
using System.Collections.Generic;
using HorrorGame.Core;

namespace HorrorGame.Player
{
    /// <summary>
    /// Pure C# ISaveable adapter persisting player world position, look yaw/pitch, and crouch state.
    /// </summary>
    public sealed class PlayerPoseSaveable : ISaveable
    {
        private readonly PlayerLocomotionLogic _locomotion;
        private readonly Action _onRestored;

        public string UniqueId { get; }
        public float PosX { get; private set; }
        public float PosY { get; private set; }
        public float PosZ { get; private set; }

        public PlayerPoseSaveable(
            PlayerLocomotionLogic locomotion,
            string uniqueId = "player_pose",
            Action onRestored = null)
        {
            _locomotion = locomotion ?? throw new ArgumentNullException(nameof(locomotion));
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "player_pose" : uniqueId;
            _onRestored = onRestored;
        }

        public void SetPosition(float x, float y, float z)
        {
            PosX = x;
            PosY = y;
            PosZ = z;
        }

        public string CaptureStateJson()
        {
            var data = new Dictionary<string, object>
            {
                { "posX", PosX },
                { "posY", PosY },
                { "posZ", PosZ },
                { "yaw", _locomotion.Yaw },
                { "pitch", _locomotion.Pitch },
                { "isCrouching", _locomotion.IsCrouching }
            };
            return SimpleJson.Serialize(data);
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> data = SimpleJson.DeserializeObject(stateJson);
            PosX = SimpleJson.GetFloat(data, "posX", PosX);
            PosY = SimpleJson.GetFloat(data, "posY", PosY);
            PosZ = SimpleJson.GetFloat(data, "posZ", PosZ);

            float yaw = SimpleJson.GetFloat(data, "yaw", _locomotion.Yaw);
            float pitch = SimpleJson.GetFloat(data, "pitch", _locomotion.Pitch);
            bool isCrouching = SimpleJson.GetBool(data, "isCrouching", false);

            _locomotion.SetOrientation(yaw, pitch);
            _locomotion.SetCrouchImmediate(isCrouching);
            _onRestored?.Invoke();
        }
    }
}
