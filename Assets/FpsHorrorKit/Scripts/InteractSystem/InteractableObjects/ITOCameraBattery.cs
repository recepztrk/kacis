namespace FpsHorrorKit
{
    using UnityEngine;

    public class ITOCameraBattery : MonoBehaviour, IInteractable
    {
        [SerializeField] private Item itemCameraBattery;
        [SerializeField] private string interactText = "Kamera pilini al [E]";

        public void Interact()
        {
            bool result = Inventory.Instance.AddItem(itemCameraBattery, 1);
            if (result)
            {
                InteractMessageScript.Instance?.ShowMessage("Kamera pili alındı. Envanteri I ile açıp Kullan'a bas.", 5f);
                UIInventory.Instance.UpdateUI();
                Destroy(gameObject);
            }
            else
            {
                Debug.Log("Envanter dolu!");
            }
        }
        public void UpdateBattery()
        {
            Debug.Log("Kamera pili yenilendi!");
        }
        public void Highlight()
        {
            PlayerInteract.Instance.ChangeInteractText(interactText);
        }

        public void HoldInteract() { }
        public void UnHighlight() { }
    }
}
