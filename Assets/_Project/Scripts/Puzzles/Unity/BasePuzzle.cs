using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Player;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Puzzles
{
    /// <summary>
    /// Abstract modular Puzzle base providing ISaveable registration, PlayerMode.SolvingPuzzle hooks,
    /// UnityEvent OnPuzzleSolved for scene designers, and EventBus PuzzleSolvedEvent auto-save support.
    /// </summary>
    public abstract class BasePuzzle : MonoBehaviour, IInteractable, ISaveable
    {
        [Header("Puzzle Persistence & Events")]
        [SerializeField] private string saveUniqueId;
        [SerializeField] private UnityEvent onPuzzleSolved = new UnityEvent();

        private bool _subscribedToModeEvents;

        public string UniqueId => string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId;
        public UnityEvent OnPuzzleSolved => onPuzzleSolved;
        public abstract bool IsSolved { get; }

        protected virtual void Awake()
        {
            InitializePuzzle();

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(this);
            }
        }

        protected virtual void OnEnable()
        {
            SubscribeModeEvents();
        }

        protected virtual void Start()
        {
            SubscribeModeEvents();
        }

        protected virtual void OnDisable()
        {
            UnsubscribeModeEvents();
        }

        protected virtual void OnDestroy()
        {
            UnsubscribeModeEvents();
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Unregister(this);
            }
        }

        protected abstract void InitializePuzzle();
        public abstract string GetInteractionPrompt();
        public abstract void Interact(FirstPersonController player);
        public abstract string CaptureStateJson();
        public abstract void RestoreStateJson(string stateJson);

        protected bool TryEnterPuzzleMode()
        {
            if (IsSolved || GameManager.Instance == null)
            {
                return false;
            }

            return GameManager.Instance.TrySetMode(PlayerMode.SolvingPuzzle);
        }

        protected void ExitPuzzleMode()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentMode == PlayerMode.SolvingPuzzle)
            {
                GameManager.Instance.ReturnToPreviousMode();
            }
        }

        /// <summary>
        /// Fires local scene UnityEvents (doors, lights, scare triggers).
        /// Pure C# puzzle logics invoke this right before publishing PuzzleSolvedEvent for auto-save.
        /// </summary>
        protected void InvokeLocalSolvedEvent()
        {
            onPuzzleSolved?.Invoke();
        }

        /// <summary>
        /// Helper for custom subclasses without a dedicated Core logic class to mark solved,
        /// run scene UnityEvents, publish PuzzleSolvedEvent (auto-save), and exit SolvingPuzzle mode.
        /// </summary>
        protected void MarkSolved()
        {
            InvokeLocalSolvedEvent();
            if (GameManager.Instance != null && GameManager.Instance.Events != null)
            {
                GameManager.Instance.Events.Publish(new PuzzleSolvedEvent(UniqueId));
            }
            ExitPuzzleMode();
        }

        protected virtual void OnExternalModeExit()
        {
        }

        private void OnPlayerModeChanged(PlayerModeChangedEvent evt)
        {
            if (evt.PreviousMode == PlayerMode.SolvingPuzzle && evt.CurrentMode != PlayerMode.SolvingPuzzle)
            {
                OnExternalModeExit();
            }
        }

        private void SubscribeModeEvents()
        {
            if (_subscribedToModeEvents || GameManager.Instance == null || GameManager.Instance.Events == null)
            {
                return;
            }

            GameManager.Instance.Events.Subscribe<PlayerModeChangedEvent>(OnPlayerModeChanged);
            _subscribedToModeEvents = true;
        }

        private void UnsubscribeModeEvents()
        {
            if (!_subscribedToModeEvents)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.Events != null)
            {
                GameManager.Instance.Events.Unsubscribe<PlayerModeChangedEvent>(OnPlayerModeChanged);
            }
            _subscribedToModeEvents = false;
        }
    }
}
