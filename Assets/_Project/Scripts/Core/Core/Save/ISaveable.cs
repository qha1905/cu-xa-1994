namespace HorrorGame.Core
{
    /// <summary>
    /// Contract for any system or scene entity participating in SaveSystem persistence.
    /// </summary>
    public interface ISaveable
    {
        string UniqueId { get; }
        string CaptureStateJson();
        void RestoreStateJson(string stateJson);
    }
}
