using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Thin Unity adapter for SafeOilLampLogic: lights a warm safe-zone oil lamp with matches
    /// and registers its world position to repel the patrolling Stalker.
    /// </summary>
    public sealed class SafeOilLampInteractable : MonoBehaviour, IInteractable
    {
        public static readonly List<SafeOilLampInteractable> ActiveLitLamps = new List<SafeOilLampInteractable>();

        [SerializeField] private string saveUniqueId = "dt_oil_lamp";
        [SerializeField] private string requiredMatchId = "item_matches";
        [SerializeField] private float safeRadius = 4.2f;
        [SerializeField] private Light lampLight;
        [SerializeField] private GameObject flameVisual;
        [SerializeField] private AudioClip lightSfx;

        private SafeOilLampLogic _logic;

        public float SafeRadius => safeRadius;
        public bool IsLit => _logic != null && _logic.IsLit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveLitLamps.Clear();
        }

        private void Awake()
        {
            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            string uid = string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId;
            _logic = new SafeOilLampLogic(uid, requiredMatchId, events, ApplyVisualState);

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(_logic);
            }

            ApplyVisualState();
        }

        private void OnDestroy()
        {
            ActiveLitLamps.Remove(this);
            if (SaveManager.Instance != null && _logic != null)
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

            if (_logic.TryLight(player.InventoryManager.Model))
            {
                if (AudioManager.Instance != null && lightSfx != null)
                {
                    AudioManager.Instance.PlaySfx3D(lightSfx, transform.position);
                }
            }
        }

        private void ApplyVisualState()
        {
            if (_logic == null)
            {
                return;
            }

            bool lit = _logic.IsLit;
            if (flameVisual != null)
            {
                flameVisual.SetActive(lit);
            }

            if (lampLight != null)
            {
                lampLight.enabled = lit;
            }

            if (lit && !ActiveLitLamps.Contains(this))
            {
                ActiveLitLamps.Add(this);
            }
            else if (!lit)
            {
                ActiveLitLamps.Remove(this);
            }
        }
    }
}
