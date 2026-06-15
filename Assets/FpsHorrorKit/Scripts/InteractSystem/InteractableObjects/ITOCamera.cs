namespace FpsHorrorKit
{
    using UnityEngine;

    public class ITOCamera : MonoBehaviour, IInteractable
    {
        public Item photoCamera;
        [SerializeField] private string interactText = "Kamerayı al [E]";

        public void Interact()
        {
            InteractMessageScript.Instance?.ShowMessage("Kamera alındı. Kullanmak için 2 ile seç, T ile fotoğraf çek.", 5f);
            photoCamera.hasItem = true;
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
