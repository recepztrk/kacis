namespace FpsHorrorKit
{
    using System.Collections;
    using UnityEngine;

    /// <summary>
    /// Basement breaker switch — controls First Floor power via HousePowerManager.
    /// Starts OFF. When toggled ON: FirstFloor gets power but lights don't auto-enable.
    /// When toggled OFF: FirstFloor loses power, all First Floor switches reset to OFF.
    /// </summary>
    public class BasementBreakerSwitch : MonoBehaviour, IInteractable
    {
        [Header("Power Routing")]
        [SerializeField] private HousePowerManager powerManager;
        [SerializeField] private HouseFloor controlledFloor = HouseFloor.FirstFloor;
        [SerializeField] private bool breakerStartsOn = false;

        [Header("Switch Visuals")]
        public Transform switchButton;
        public AudioSource switchAudioSource;
        [SerializeField] private AudioSource switcherAudioSource; // legacy alias
        public float onRotationAngle  = 105f;
        public float offRotationAngle = 250f;
        public float rotationSpeed    = 1000f;

        [Header("Interact UI")]
        [SerializeField] private string interactTextOff = "Üst kat elektriğini aç [E]";
        [SerializeField] private string interactTextOn  = "Üst kat elektriğini kapat [E]";

        private bool isOn;
        private bool isFinished = true;

        public bool IsOn => isOn;

        // -------------------------------------------------------------------------
        // Lifecycle
        // -------------------------------------------------------------------------

        protected virtual void Awake()
        {
            ResolveReferences();
            powerManager = powerManager != null ? powerManager : HousePowerManager.GetOrCreate();

            // SAFETY: Breaker must always start OFF
            breakerStartsOn = false;
            isOn = breakerStartsOn;
            Debug.Log($"[BasementBreakerSwitch] '{name}' initialized — starts {(isOn ? "ON" : "OFF")}.");

            ApplyPowerState();
            SetSwitchRotation(isOn ? onRotationAngle : offRotationAngle);
        }

        // -------------------------------------------------------------------------
        // IInteractable
        // -------------------------------------------------------------------------

        public void Configure(HousePowerManager manager, HouseFloor floor, bool startsOn)
        {
            powerManager = manager;
            controlledFloor = floor;
            breakerStartsOn = startsOn;
            ResolveReferences();
        }

        public virtual void Interact()
        {
            if (!isFinished) return;

            isOn = !isOn;
            Debug.Log($"[BasementBreakerSwitch] '{name}' toggled to {(isOn ? "ON" : "OFF")}.");

            ApplyPowerState();

            float target = isOn ? onRotationAngle : offRotationAngle;
            if (isActiveAndEnabled)
                StartCoroutine(RotateSwitcher(target));
            else
                SetSwitchRotation(target);
        }

        public virtual void Highlight()
        {
            if (PlayerInteract.Instance != null)
                PlayerInteract.Instance.ChangeInteractText(isOn ? interactTextOn : interactTextOff);
        }

        public virtual void HoldInteract() { }
        public virtual void UnHighlight()  { }

        // -------------------------------------------------------------------------
        // Private helpers
        // -------------------------------------------------------------------------

        private void ApplyPowerState()
        {
            if (powerManager == null)
                powerManager = HousePowerManager.GetOrCreate();

            if (controlledFloor == HouseFloor.FirstFloor)
                powerManager.SetFirstFloorPowerFromBreaker(isOn);
            else
                powerManager.SetFloorPower(controlledFloor, isOn);
        }

        private void ResolveReferences()
        {
            // Alias resolution
            if (switchAudioSource == null && switcherAudioSource != null)
                switchAudioSource = switcherAudioSource;

            // Auto-find button
            if (switchButton == null)
            {
                Transform root = transform.parent != null ? transform.parent : transform;
                switchButton = FindChildByName(root, "Light_Switch_Button");
            }
        }

        private IEnumerator RotateSwitcher(float targetRotation)
        {
            if (switchButton == null) yield break;

            isFinished = false;
            if (switchAudioSource != null) switchAudioSource.Play();

            float current  = switchButton.localEulerAngles.x;
            float distance = Mathf.Abs(Mathf.DeltaAngle(current, targetRotation));
            float dir      = Mathf.Sign(Mathf.DeltaAngle(current, targetRotation));

            while (distance > 0.1f)
            {
                float step = rotationSpeed * Time.deltaTime;
                distance  -= step;
                current   += step * dir;
                SetSwitchRotation(current);
                yield return null;
            }

            SetSwitchRotation(targetRotation);
            isFinished = true;
        }

        private void SetSwitchRotation(float angle)
        {
            if (switchButton != null)
                switchButton.localEulerAngles = new Vector3(angle, 0f, 0f);
        }

        private static Transform FindChildByName(Transform parent, string childName)
        {
            if (parent == null) return null;

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == childName) return child;

                Transform nested = FindChildByName(child, childName);
                if (nested != null) return nested;
            }

            return null;
        }
    }
}
