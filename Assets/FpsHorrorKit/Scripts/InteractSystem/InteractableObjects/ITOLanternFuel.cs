using UnityEngine;

namespace FpsHorrorKit
{
    public class ITOLanternFuel : MonoBehaviour, IInteractable
    {
        [SerializeField] private Item itemLanternFuel;
        [SerializeField] private string interactText = "Fener pilini al [E]";

        public void Interact()
        {
            bool result = Inventory.Instance.AddItem(itemLanternFuel, 1);
            if (result)
            {
                InteractMessageScript.Instance?.ShowMessage("Fener pili alındı. Envanteri I ile açıp Kullan'a bas.", 5f);
                UIInventory.Instance.UpdateUI();
                Destroy(gameObject);
            }
            else
            {
                Debug.Log("Envanter dolu!");
            }
        }
        public void Highlight()
        {
            PlayerInteract.Instance.ChangeInteractText(interactText);
        }

        public void HoldInteract() { }
        public void UnHighlight() { }
    }
}
