using UnityEngine;

namespace FpsHorrorKit
{
    /// <summary>
    /// Interactable component for the Rust Key items in the house.
    /// Implements IInteractable to trigger key pickup and update ObjectiveManager.
    /// </summary>
    public class RustKeyItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private string interactText = "Paslı anahtarı al [E]";
        [SerializeField] private AudioClip pickupSound;

        public void Interact()
        {
            ObjectiveManager manager = ObjectiveManager.Instance;
            if (manager == null)
            {
                manager = FindAnyObjectByType<ObjectiveManager>();
            }

            if (manager == null)
            {
                GameObject managerObject = new GameObject("OBJECTIVE_MANAGER");
                manager = managerObject.AddComponent<ObjectiveManager>();
                Debug.LogWarning("[RustKeyItem] ObjectiveManager was missing, created a runtime manager.");
            }

            manager.OnKeyCollected();
            InteractMessageScript.Instance?.ShowMessage("Pasl\u0131 anahtar al\u0131nd\u0131. \u0130ki anahtarla \u00e7\u0131k\u0131\u015f kap\u0131s\u0131na git.", 4f);

            Vector3 soundPosition = Camera.main != null ? Camera.main.transform.position : transform.position;

            if (pickupSound != null)
            {
                AudioSource.PlayClipAtPoint(pickupSound, soundPosition);
            }
            else
            {
                AudioSource switchAudio = FindAnyObjectByType<AudioSource>();
                if (switchAudio != null && switchAudio.clip != null && switchAudio.clip.name.Contains("switch"))
                {
                    AudioSource.PlayClipAtPoint(switchAudio.clip, soundPosition);
                }
            }

            Destroy(gameObject);
        }

        public void Highlight()
        {
            if (PlayerInteract.Instance != null)
            {
                PlayerInteract.Instance.ChangeInteractText(interactText);
            }
        }

        public void HoldInteract() { }
        public void UnHighlight() { }
    }
}
