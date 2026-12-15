using HorrorGame.Core;
using HorrorGame.Player;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Thin Unity adapter for PeepholeLogic: brings camera close to a keyhole or gate slit,
    /// fires onPeekFirstTime once, and exits back to Exploring on E or ESC.
    /// </summary>
    public sealed class PeepholeInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string saveUniqueId = "dt_peephole";
        [SerializeField] private string promptText = "[E] Nhìn qua lỗ khóa";
        [SerializeField] private Transform peekViewPoint;
        [SerializeField] private UnityEvent onPeekFirstTime;

        private PeepholeLogic _logic;
        private FirstPersonController _activePlayer;
        private Vector3 _savedPlayerPos;
        private Quaternion _savedPlayerRot;
        private Quaternion _savedPivotRot;
        private int _enteredFrame = -1;

        private void Awake()
        {
            _logic = new PeepholeLogic(string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId);
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(_logic);
            }
        }

        private void OnDestroy()
        {
            if (SaveManager.Instance != null && _logic != null)
            {
                SaveManager.Instance.Unregister(_logic);
            }
        }

        private void Update()
        {
            if (_logic == null || !_logic.IsPeeking || _activePlayer == null || Time.frameCount == _enteredFrame)
            {
                return;
            }

            IPlayerInput input = _activePlayer.Input;
            if (input != null && (input.InteractPressedThisFrame || input.PauseOrBackPressedThisFrame))
            {
                ExitPeek();
            }
        }

        public string GetInteractionPrompt()
        {
            return _logic != null && _logic.IsPeeking ? "[E / ESC] Lùi lại" : promptText;
        }

        public void Interact(FirstPersonController player)
        {
            if (_logic == null || player == null || _logic.IsPeeking)
            {
                return;
            }

            if (GameManager.Instance != null && !GameManager.Instance.TrySetMode(PlayerMode.SolvingPuzzle))
            {
                return;
            }

            if (_logic.TryEnterPeek(out bool isFirstTime))
            {
                _enteredFrame = Time.frameCount;
                _activePlayer = player;
                _savedPlayerPos = player.transform.position;
                _savedPlayerRot = player.transform.rotation;
                _savedPivotRot = player.CameraPivot != null ? player.CameraPivot.localRotation : Quaternion.identity;

                player.SetCharacterControllerEnabled(false);
                Transform target = peekViewPoint != null ? peekViewPoint : transform;
                player.transform.position = target.position;
                player.transform.rotation = target.rotation;
                if (player.CameraPivot != null)
                {
                    player.CameraPivot.localRotation = Quaternion.identity;
                }

                if (isFirstTime)
                {
                    onPeekFirstTime?.Invoke();
                }
            }
        }

        private void ExitPeek()
        {
            if (_logic == null || !_logic.TryExitPeek())
            {
                return;
            }

            if (_activePlayer != null)
            {
                _activePlayer.TeleportTo(_savedPlayerPos, _savedPlayerRot.eulerAngles.y);
                if (_activePlayer.CameraPivot != null)
                {
                    _activePlayer.CameraPivot.localRotation = _savedPivotRot;
                }
                _activePlayer.SetCharacterControllerEnabled(true);
                _activePlayer = null;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentMode == PlayerMode.SolvingPuzzle)
            {
                GameManager.Instance.TrySetMode(PlayerMode.Exploring);
            }
        }
    }
}
