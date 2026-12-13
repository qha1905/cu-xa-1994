namespace HorrorGame.Inventory
{
    public readonly struct InventoryChangedEvent
    {
        public readonly string ItemId;
        public readonly int NewCount;
        public readonly int Delta;

        public InventoryChangedEvent(string itemId, int newCount, int delta)
        {
            ItemId = itemId;
            NewCount = newCount;
            Delta = delta;
        }
    }

    public readonly struct NoteCollectedEvent
    {
        public readonly string NoteId;

        public NoteCollectedEvent(string noteId)
        {
            NoteId = noteId;
        }
    }

    public readonly struct NoteOpenRequestedEvent
    {
        public readonly string NoteId;
        public readonly string Title;
        public readonly string Content;

        public NoteOpenRequestedEvent(string noteId, string title, string content)
        {
            NoteId = noteId;
            Title = title;
            Content = content;
        }
    }
}
