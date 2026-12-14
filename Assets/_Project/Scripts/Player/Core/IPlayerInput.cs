namespace HorrorGame.Player
{
    /// <summary>
    /// Boundary seam abstracting raw player input from Unity's Input System for clean testing.
    /// </summary>
    public interface IPlayerInput
    {
        float MoveX { get; }
        float MoveY { get; }
        float LookX { get; }
        float LookY { get; }
        bool SprintHeld { get; }
        bool CrouchHeld { get; }
        bool CrouchPressedThisFrame { get; }
        bool FlashlightPressedThisFrame { get; }
        bool ReloadBatteryPressedThisFrame { get; }
        bool InteractPressedThisFrame { get; }
        bool PauseOrBackPressedThisFrame { get; }
        bool InventoryTogglePressedThisFrame { get; }
        bool HoldBreathHeld { get; }
        bool InspectRotateHeld { get; }
        float InspectZoomDelta { get; }
        float PointerX { get; }
        float PointerY { get; }
    }
}
