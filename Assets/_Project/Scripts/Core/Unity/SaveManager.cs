using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>
    /// Thin Unity MonoBehaviour wrapper exposing SaveSystem over FileSaveStorage to scene systems and UI.
    /// </summary>
    [DefaultExecutionOrder(-85)]
    public sealed class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        [SerializeField] private bool dontDestroyOnLoad = true;
        [SerializeField] private string defaultSlotName = SaveSystem.DefaultSlot;

        public SaveSystem System { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (dontDestroyOnLoad)
            {
                DontDestroyOnLoad(gameObject);
            }

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            System = new SaveSystem(new FileSaveStorage(), events, defaultSlotName);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                System?.Dispose();
                Instance = null;
            }
        }

        public void Register(ISaveable saveable)
        {
            System?.Register(saveable);
        }

        public void Unregister(ISaveable saveable)
        {
            System?.Unregister(saveable);
        }

        public bool SaveGame(string slotName = null)
        {
            if (System == null)
            {
                return false;
            }

            return System.Save(string.IsNullOrWhiteSpace(slotName) ? defaultSlotName : slotName);
        }

        public bool LoadGame(string slotName = null)
        {
            if (System == null)
            {
                return false;
            }

            bool loaded = System.Load(string.IsNullOrWhiteSpace(slotName) ? defaultSlotName : slotName);
            if (loaded && GameManager.Instance != null)
            {
                GameManager.Instance.ResetToExploring();
            }
            return loaded;
        }

        public bool HasSave(string slotName = null)
        {
            return System != null && System.HasSave(string.IsNullOrWhiteSpace(slotName) ? defaultSlotName : slotName);
        }
    }
}
