using HorrorGame.Inventory;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// World Inspectable adapter allowing the player to examine a 3D Inspectable directly in the scene.
    /// </summary>
    public sealed class InspectableInteractable : MonoBehaviour, IInteractable
    {
        [Header("Inspection Source")]
        [SerializeField] private ItemData itemData;
        [SerializeField] private GameObject inspectPrefabOverride;
        [SerializeField] private string displayNameOverride;
        [SerializeField, TextArea(2, 5)] private string descriptionOverride;
        [SerializeField] private string promptOverride;

        public string GetInteractionPrompt()
        {
            if (!string.IsNullOrWhiteSpace(promptOverride))
            {
                return promptOverride;
            }

            string label = ResolveDisplayName();
            return "[E] Quan sát " + label;
        }

        public void Interact(FirstPersonController player)
        {
            if (player == null || player.InspectionSystem == null)
            {
                return;
            }

            GameObject prefab = inspectPrefabOverride != null
                ? inspectPrefabOverride
                : (itemData != null ? itemData.Prefab3D : null);

            if (prefab == null)
            {
                Debug.LogWarning("[InspectableInteractable] Missing 3D prefab for inspection on " + gameObject.name, this);
                return;
            }

            string description = !string.IsNullOrWhiteSpace(descriptionOverride)
                ? descriptionOverride
                : (itemData != null ? itemData.Description : string.Empty);

            player.InspectionSystem.InspectWorldObject(prefab, ResolveDisplayName(), description);
        }

        private string ResolveDisplayName()
        {
            if (!string.IsNullOrWhiteSpace(displayNameOverride))
            {
                return displayNameOverride;
            }
            if (itemData != null)
            {
                return itemData.DisplayName;
            }
            return gameObject.name;
        }
    }
}
