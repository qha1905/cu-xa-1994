namespace HorrorGame.Core
{
    /// <summary>
    /// Boundary seam for reading and writing serialized save slots.
    /// </summary>
    public interface ISaveStorage
    {
        void Write(string slotName, string content);
        bool TryRead(string slotName, out string content);
        bool Exists(string slotName);
        void Delete(string slotName);
    }
}
