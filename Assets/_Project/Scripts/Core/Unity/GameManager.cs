using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>
    /// Thin Unity MonoBehaviour coordinator owning the central EventBus and PlayerModeStateMachine.
    /// Synchronizes Cursor lock/visibility and Time.timeScale on every PlayerMode transition.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private bool dontDestroyOnLoad = true;

        public EventBus Events { get; private set; }
        public PlayerModeStateMachine ModeStateMachine { get; private set; }
        public PlayerMode CurrentMode => ModeStateMachine != null ? ModeStateMachine.CurrentMode : PlayerMode.Exploring;
        public bool CanExplore => ModeStateMachine == null || ModeStateMachine.CanExplore;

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

            Events = new EventBus();
            ModeStateMachine = new PlayerModeStateMachine(Events);
            Events.Subscribe<PlayerModeChangedEvent>(OnPlayerModeChanged);

            ApplyModeSideEffects();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Events?.Unsubscribe<PlayerModeChangedEvent>(OnPlayerModeChanged);
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        public bool TrySetMode(PlayerMode targetMode)
        {
            return ModeStateMachine != null && ModeStateMachine.TrySetMode(targetMode);
        }

        public bool ReturnToPreviousMode()
        {
            return ModeStateMachine != null && ModeStateMachine.ReturnToPreviousMode();
        }

        public bool TogglePause()
        {
            return ModeStateMachine != null && ModeStateMachine.TogglePause();
        }

        public void ResetToExploring()
        {
            ModeStateMachine?.ResetToExploring();
        }

        private void OnPlayerModeChanged(PlayerModeChangedEvent _)
        {
            ApplyModeSideEffects();
        }

        private void ApplyModeSideEffects()
        {
            if (ModeStateMachine == null)
            {
                return;
            }

            Cursor.lockState = ModeStateMachine.ShouldLockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !ModeStateMachine.ShouldHideCursor;
            Time.timeScale = ModeStateMachine.TargetTimeScale;
        }
    }
}
