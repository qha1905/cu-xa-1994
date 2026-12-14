using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.Player;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Thin Unity adapter allowing the player to light incense/candles at outdoor shrines with matches.
    /// </summary>
    public sealed class FlameRitualInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private ItemData requiredMatchItem;
        [SerializeField] private string requiredMatchIdOverride = "item_matches";
        [SerializeField] private string shrineDisplayName = "Miếu Thổ Địa";
        [SerializeField] private GameObject flameVisualRoot;
        [SerializeField] private Light shrineLight;
        [SerializeField] private float litIntensity = 2.6f;
        [SerializeField] private float unlitIntensity = 0.25f;
        [SerializeField] private AudioClip lightSfx;
        [SerializeField] private string saveUniqueId = "dt_flame_shrine";
        [SerializeField] private UnityEvent onLit;

        public UnityEvent OnLit => onLit;

        private FlameRitualLogic _logic;

        private void Awake()
        {
            string matchId = !string.IsNullOrWhiteSpace(requiredMatchIdOverride)
                ? requiredMatchIdOverride
                : (requiredMatchItem != null ? requiredMatchItem.ItemId : string.Empty);

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _logic = new FlameRitualLogic(
                string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId,
                matchId,
                shrineDisplayName,
                events,
                ApplyVisualState);

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(_logic);
            }

            ApplyVisualState();
        }

        private void OnDestroy()
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Unregister(_logic);
            }
        }

        public string GetInteractionPrompt()
        {
            return _logic != null ? _logic.GetPrompt() : string.Empty;
        }

        public void Interact(FirstPersonController player)
        {
            if (_logic == null || _logic.IsLit || player == null || player.InventoryManager == null)
            {
                return;
            }

            if (_logic.TryLight(player.InventoryManager.Model) == FlameLightOutcome.Lit)
            {
                if (AudioManager.Instance != null && lightSfx != null)
                {
                    AudioManager.Instance.PlaySfx3D(lightSfx, transform.position);
                }
                onLit?.Invoke();
            }
        }

        private void ApplyVisualState()
        {
            if (_logic == null)
            {
                return;
            }

            bool lit = _logic.IsLit;
            if (flameVisualRoot != null)
            {
                flameVisualRoot.SetActive(lit);
            }

            if (shrineLight != null)
            {
                shrineLight.intensity = lit ? litIntensity : unlitIntensity;
            }
        }
    }
}
