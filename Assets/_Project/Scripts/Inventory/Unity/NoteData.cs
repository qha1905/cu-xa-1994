using UnityEngine;

namespace HorrorGame.Inventory
{
    /// <summary>
    /// ScriptableObject defining a narrative Note stored in CollectedNotes once read.
    /// </summary>
    [CreateAssetMenu(fileName = "NewNoteData", menuName = "Cu Xa 1994/Inventory/Note Data")]
    public sealed class NoteData : ScriptableObject
    {
        [SerializeField] private string noteId;
        [SerializeField] private string title;
        [SerializeField, TextArea(5, 16)] private string content;
        [SerializeField] private Sprite illustration;
        [SerializeField] private AudioClip openSfx;

        public string NoteId => noteId;
        public string Title => string.IsNullOrWhiteSpace(title) ? noteId : title;
        public string Content => content;
        public Sprite Illustration => illustration;
        public AudioClip OpenSfx => openSfx;
    }
}
