namespace HorrorGame.Player
{
    /// <summary>
    /// Floor surface material determining which 3D footstep sound set plays.
    /// </summary>
    public enum FootstepSurface
    {
        Default = 0,
        Wood = 1,
        Tile = 2,
        Concrete = 3,
        Carpet = 4,
        Metal = 5
    }

    public readonly struct FootstepTriggeredEvent
    {
        public readonly FootstepSurface Surface;
        public readonly bool IsSprinting;
        public readonly bool IsCrouching;

        public FootstepTriggeredEvent(FootstepSurface surface, bool isSprinting, bool isCrouching)
        {
            Surface = surface;
            IsSprinting = isSprinting;
            IsCrouching = isCrouching;
        }
    }
}
