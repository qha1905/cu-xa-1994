using HorrorGame.Inventory;
using HorrorGame.Player;
using HorrorGame.UI;
using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>
    /// Trigger placed beyond the Zone 6 Exit Gate to evaluate collected Wooden Puppet Witnesses
    /// and present Normal Ending vs True Ending.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class EndingTrigger : MonoBehaviour
    {
        [SerializeField] private EndingScreenUI endingScreen;
        private bool _triggered;

        private void Awake()
        {
            BoxCollider bc = GetComponent<BoxCollider>();
            if (bc != null)
            {
                bc.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_triggered || other == null)
            {
                return;
            }

            FirstPersonController player = other.GetComponentInParent<FirstPersonController>();
            if (player == null)
            {
                return;
            }

            _triggered = true;
            InventoryModel inv = player.InventoryManager != null ? player.InventoryManager.Model : null;
            Interaction.LanternReleaseInteractable lantern = FindFirstObjectByType<Interaction.LanternReleaseInteractable>();
            bool lanternReleased = lantern != null && lantern.IsReleased;
            EndingResult result = EndingEvaluationLogic.Evaluate(inv, lanternReleased);

            if (endingScreen == null)
            {
                endingScreen = FindFirstObjectByType<EndingScreenUI>();
            }

            if (endingScreen != null)
            {
                endingScreen.Show(result);
            }
        }
    }
}
