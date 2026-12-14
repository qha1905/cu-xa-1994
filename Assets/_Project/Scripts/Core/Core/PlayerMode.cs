namespace HorrorGame.Core
{
    /// <summary>
    /// Mutually exclusive active interaction context for the player.
    /// </summary>
    public enum PlayerMode
    {
        Exploring = 0,
        ReadingNote = 1,
        InspectingItem = 2,
        SolvingPuzzle = 3,
        Paused = 4,
        ViewingInventory = 5,
        Hiding = 6
    }
}
