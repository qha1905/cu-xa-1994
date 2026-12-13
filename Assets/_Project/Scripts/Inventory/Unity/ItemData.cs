using UnityEngine;

namespace HorrorGame.Inventory
{
    /// <summary>
    /// ScriptableObject defining a collectable gameplay Item stored in Inventory.
    /// </summary>
    [CreateAssetMenu(fileName = "NewItemData", menuName = "Cu Xa 1994/Inventory/Item Data")]
    public sealed class ItemData : ScriptableObject
    {
        [SerializeField] private string itemId;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [SerializeField] private GameObject prefab3D;
        [SerializeField, TextArea(2, 6)] private string description;
        [SerializeField] private bool isInspectable;

        public string ItemId => itemId;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? itemId : displayName;
        public Sprite Icon => icon;
        public GameObject Prefab3D => prefab3D;
        public string Description => description;
        public bool IsInspectable => isInspectable;
    }
}
