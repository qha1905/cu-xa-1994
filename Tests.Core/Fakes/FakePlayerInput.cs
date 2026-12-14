using HorrorGame.Player;

namespace HorrorGame.Tests.Fakes
{
    public sealed class FakePlayerInput : IPlayerInput
    {
        public float MoveX { get; set; }
        public float MoveY { get; set; }
        public float LookX { get; set; }
        public float LookY { get; set; }
        public bool SprintHeld { get; set; }
        public bool CrouchHeld { get; set; }
        public bool CrouchPressedThisFrame { get; set; }
        public bool FlashlightPressedThisFrame { get; set; }
        public bool ReloadBatteryPressedThisFrame { get; set; }
        public bool InteractPressedThisFrame { get; set; }
        public bool PauseOrBackPressedThisFrame { get; set; }
        public bool InventoryTogglePressedThisFrame { get; set; }
        public bool HoldBreathHeld { get; set; }
        public bool InspectRotateHeld { get; set; }
        public float InspectZoomDelta { get; set; }
        public float PointerX { get; set; }
        public float PointerY { get; set; }

        public void ClearFrameButtons()
        {
            LookX = 0f;
            LookY = 0f;
            CrouchPressedThisFrame = false;
            FlashlightPressedThisFrame = false;
            ReloadBatteryPressedThisFrame = false;
            InteractPressedThisFrame = false;
            PauseOrBackPressedThisFrame = false;
            InventoryTogglePressedThisFrame = false;
            InspectZoomDelta = 0f;
        }
    }
}
