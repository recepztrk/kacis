namespace FpsHorrorKit
{
    using UnityEngine;

    public class ITOLantern : MonoBehaviour, IInteractable
    {
        [SerializeField] private Item item;
        [SerializeField] private string interactText = "Feneri al [E]";
        [SerializeField] private ITOLightSwitch mainLightSwitch;
        [SerializeField] private bool turnOffLightsOnPickup;

        public void Interact()
        {
            if (item == null)
            {
                Debug.LogError("Lantern item reference is missing!");
                return;
            }

            bool addedToInventory = Inventory.Instance == null || Inventory.Instance.AddItem(item, 1);
            if (!addedToInventory)
            {
                Debug.Log("Envanter dolu!");
                return;
            }

            item.hasItem = true;

            if (UIInventory.Instance != null)
            {
                UIInventory.Instance.UpdateUI();
            }

            if (turnOffLightsOnPickup && mainLightSwitch != null)
                mainLightSwitch.Interact(); // Close the all lights

            InteractMessageScript.Instance?.ShowMessage("Fener alındı. 1 ile eline al, F ile aç/kapat.", 5f);
            Destroy(gameObject);
        }
        public void Highlight()
        {
            PlayerInteract.Instance.ChangeInteractText(interactText);
        }

        public void HoldInteract() { }
        public void UnHighlight() { }
    }
}
