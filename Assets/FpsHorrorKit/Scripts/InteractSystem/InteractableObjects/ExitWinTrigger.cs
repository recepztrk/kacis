using UnityEngine;

namespace FpsHorrorKit
{
    /// <summary>
    /// Finishes the key objective when the player reaches the configured exit door.
    /// The key count and final win/video flow stay centralized in ObjectiveManager.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ExitWinTrigger : MonoBehaviour, IInteractable
    {
        [SerializeField] private ObjectiveManager objectiveManager;
        [SerializeField] private bool completeOnTriggerEnter = true;
        [SerializeField] private bool completeOnInteract = true;
        [SerializeField] private string readyInteractText = "\u00c7\u0131k\u0131\u015f kap\u0131s\u0131ndan \u00e7\u0131k [E]";
        [SerializeField] private string lockedInteractText = "\u00c7\u0131kmak i\u00e7in 2 pasl\u0131 anahtar gerekiyor";

        public void Configure(ObjectiveManager manager)
        {
            objectiveManager = manager;
            EnsureTriggerCollider();
        }

        private void Awake()
        {
            ResolveManager();
            EnsureTriggerCollider();
        }

        private void Reset()
        {
            EnsureTriggerCollider();
        }

        public void Interact()
        {
            if (!completeOnInteract)
                return;

            TryExit();
        }

        public void Highlight()
        {
            ObjectiveManager manager = ResolveManager();
            string message = manager != null && manager.HasRequiredKeys ? readyInteractText : lockedInteractText;

            if (PlayerInteract.Instance != null)
                PlayerInteract.Instance.ChangeInteractText(message);
        }

        public void HoldInteract()
        {
        }

        public void UnHighlight()
        {
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!completeOnTriggerEnter || !IsPlayer(other))
                return;

            TryExit();
        }

        private bool TryExit()
        {
            ObjectiveManager manager = ResolveManager();
            if (manager == null)
            {
                Debug.LogWarning("[ExitWinTrigger] ObjectiveManager not found for exit trigger: " + name);
                return false;
            }

            return manager.TryCompleteAtExit(transform);
        }

        private ObjectiveManager ResolveManager()
        {
            if (objectiveManager != null)
                return objectiveManager;

            objectiveManager = ObjectiveManager.Instance;
            if (objectiveManager == null)
                objectiveManager = FindAnyObjectByType<ObjectiveManager>();

            return objectiveManager;
        }

        private bool IsPlayer(Collider other)
        {
            if (other == null)
                return false;

            return other.CompareTag("Player") ||
                   other.GetComponentInParent<FpsController>() != null ||
                   other.GetComponentInParent<FpsAssetsInputs>() != null;
        }

        private void EnsureTriggerCollider()
        {
            Collider triggerCollider = GetComponent<Collider>();
            if (triggerCollider == null)
                triggerCollider = gameObject.AddComponent<BoxCollider>();

            triggerCollider.isTrigger = true;
        }
    }
}
