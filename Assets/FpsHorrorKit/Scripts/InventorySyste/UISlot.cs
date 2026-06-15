namespace FpsHorrorKit
{
    using UnityEngine;
    using UnityEngine.UI;
    using TMPro;

    public class UISlot : MonoBehaviour
    {
        [SerializeField] private Item item;
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI quantityText;
        [SerializeField] private Button useButton;

        private void Awake()
        {
            useButton.onClick.AddListener(UseItem);
        }

        public void SetSlot(Item item, int quantity)
        {
            icon.sprite = item.icon;
            quantityText.text = quantity > 1 ? quantity.ToString() : "";
            this.item = item;
        }
        public void UseItem()
        {
            if (item == null)
            {
                return;
            }

            if (item.useItemAction == null)
            {
                if (ItemUsageSystem.Instance != null && item.itemName == "Lantern")
                {
                    ItemUsageSystem.Instance.UseLanternFromInventory();
                }
                else
                {
                    Debug.LogWarning($"{item.itemName} has no use action assigned.");
                    return;
                }
            }
            else
            {
                item.useItemAction.Invoke();
            }

            // Stackable inventory items are consumables such as fuel and batteries.
            // Equipment such as the lantern stays in the inventory after pressing Use.
            if (item.isStackable && Inventory.Instance != null)
            {
                Inventory.Instance.RemoveItem(item, 1);
            }

            if (UIInventory.Instance != null)
            {
                UIInventory.Instance.UpdateUI();
            }
        }
    }
}
