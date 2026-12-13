using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Player;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Puzzles
{
    /// <summary>
    /// Abstract modular Puzzle base managing IsSolved, ISaveable registration, PlayerMode.SolvingPuzzle
    /// hooks (EnterPuzzle/ExitPuzzle/MarkSolved), UnityEvent OnPuzzleSolved, and optional collider disabling once solved.
    /// </summary>
    public abstract class BasePuzzle : MonoBehaviour, IInteractable, ISaveable
    {
        [Header("Puzzle Persistence & Events")]
        [SerializeField] private string saveUniqueId;
        [SerializeField] private bool disableCollidersWhenSolved = true;
        [SerializeField] private UnityEvent onPuzzleSolved = new UnityEvent();

        private bool _subscribedToModeEvents;

        public string UniqueId => string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId;
        public UnityEvent OnPuzzleSolved => onPuzzleSolved;
        public bool IsSolved { get; protected set; }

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

        protected bool EnterPuzzle()
        {
            if (IsSolved || GameManager.Instance == null)
            {
                return false;
            }

            return GameManager.Instance.TrySetMode(PlayerMode.SolvingPuzzle);
        }

        protected void ExitPuzzle()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentMode == PlayerMode.SolvingPuzzle)
            {
                GameManager.Instance.ReturnToPreviousMode();
            }
        }

        /// <summary>
        /// Updates IsSolved, collider state, and invokes local scene UnityEvents.
        /// Used by subclasses whose Core logic publishes PuzzleSolvedEvent immediately afterward.
        /// </summary>
        protected void ApplyLocalSolvedState()
        {
            if (IsSolved)
            {
                return;
            }

            IsSolved = true;
            ApplySolvedColliderState();
            onPuzzleSolved?.Invoke();
        }

        /// <summary>
        /// Marks the puzzle solved, fires local scene UnityEvents, publishes PuzzleSolvedEvent (auto-save),
        /// and exits SolvingPuzzle mode. Safe to call directly from custom subclasses.
        /// </summary>
        protected void MarkSolved()
        {
            if (IsSolved)
            {
                return;
            }

            ApplyLocalSolvedState();
            if (GameManager.Instance != null && GameManager.Instance.Events != null)
            {
                GameManager.Instance.Events.Publish(new PuzzleSolvedEvent(UniqueId));
            }
            ExitPuzzle();
        }

        protected void SyncSolvedStateFromRestore(bool solved)
        {
            IsSolved = solved;
            ApplySolvedColliderState();
        }

        protected void Play3D(AudioClip clip)
        {
            if (clip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx3D(clip, transform.position);
            }
        }

        protected virtual void OnExternalModeExit()
        {
        }

        private void ApplySolvedColliderState()
        {
            if (!disableCollidersWhenSolved)
            {
                return;
            }

            Collider[] colliders = GetComponentsInChildren<Collider>(includeInactive: true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = !IsSolved;
            }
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
