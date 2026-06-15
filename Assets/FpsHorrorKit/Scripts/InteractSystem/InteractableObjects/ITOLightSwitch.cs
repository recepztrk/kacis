namespace FpsHorrorKit
{
    using System.Collections;
    using UnityEngine;
    using UnityEngine.Rendering.HighDefinition;

    /// <summary>
    /// Original single-switch from FPS Horror Kit.
    /// Kept for backwards compatibility with any objects NOT managed by HousePowerManager.
    /// Uses Light.enabled (not SetActive) to avoid interfering with the FloorLightSwitch system.
    /// If a FloorLightSwitch is on the same GameObject, this script defers to it.
    /// </summary>
    public class ITOLightSwitch : MonoBehaviour, IInteractable
    {
        [Header("Light Settings")]
        public GameObject _light;
        public Transform lightSwitchButton;
        public AudioSource switcherAudioSource;
        public bool lightActiveOnAwake = false;

        [Header("Rotation Settings")]
        public float onRotationAngle;
        public float offRotationAngle;
        public float rotationSpeed = 200f;

        [Header("Interact UI")]
        [SerializeField] private string interactText = "Işığı aç/kapat [E]";

        private bool isFinished = true;
        private FloorLightSwitch floorSwitch;

        private void Awake()
        {
            // If a FloorLightSwitch is present, let it handle everything
            floorSwitch = GetComponent<FloorLightSwitch>();
            if (floorSwitch != null)
                return;

            if (_light == null)
            {
                Debug.LogWarning($"[ITOLightSwitch] '{name}' has no controlled light assigned.");
                return;
            }

            // SAFETY: First floor switches must NEVER start ON
            string path = GetHierarchyPath(transform).ToLowerInvariant();
            if (path.Contains("floor_2") || path.Contains("firstfloor") || path.Contains("first_floor"))
            {
                lightActiveOnAwake = false;
            }

            SetLightsEnabled(lightActiveOnAwake);
            SetSwitchRotation(lightActiveOnAwake ? onRotationAngle : offRotationAngle);
        }

        private string GetHierarchyPath(Transform t)
        {
            if (t == null) return string.Empty;
            string path = t.name;
            Transform cur = t.parent;
            while (cur != null)
            {
                path = cur.name + "/" + path;
                cur = cur.parent;
            }
            return path;
        }

        private void Start()
        {
            isFinished = true;
            if (lightSwitchButton != null)
                _ = lightSwitchButton.localEulerAngles.x; // cache init (unused but kept for parity)
        }

        // -------------------------------------------------------------------------
        // IInteractable
        // -------------------------------------------------------------------------

        public void Interact()
        {
            if (floorSwitch != null)
            {
                floorSwitch.Interact();
                return;
            }

            if (!isFinished) return;
            if (_light == null) return;

            bool currentlyOn = IsAnyLightEnabled();
            SetLightsEnabled(!currentlyOn);

            float target  = !currentlyOn ? onRotationAngle : offRotationAngle;
            float initial = !currentlyOn ? offRotationAngle : onRotationAngle;
            StartCoroutine(RotateSwitcher(target, initial));
        }

        public void Highlight()
        {
            if (floorSwitch != null) { floorSwitch.Highlight(); return; }
            if (PlayerInteract.Instance != null)
                PlayerInteract.Instance.ChangeInteractText(interactText);
        }

        public void HoldInteract() { if (floorSwitch != null) floorSwitch.HoldInteract(); }
        public void UnHighlight()  { if (floorSwitch != null) floorSwitch.UnHighlight(); }

        // -------------------------------------------------------------------------
        // Private helpers
        // -------------------------------------------------------------------------

        /// <summary>Toggles Light.enabled — never touches SetActive.</summary>
        private void SetLightsEnabled(bool enabled)
        {
            if (_light == null) return;

            // Keep light GameObjects active; only toggle the Light component
            if (!_light.activeSelf)
                _light.SetActive(true);

            foreach (Light light in _light.GetComponentsInChildren<Light>(true))
            {
                if (light == null) continue;

                if (!light.gameObject.activeSelf)
                    light.gameObject.SetActive(true);

                light.enabled = enabled;

                HDAdditionalLightData hd = light.GetComponent<HDAdditionalLightData>();
                if (hd != null)
                    hd.SetLightDimmer(enabled ? 1f : 0f, enabled ? 1f : 0f);
            }
        }

        private bool IsAnyLightEnabled()
        {
            if (_light == null) return false;
            foreach (Light light in _light.GetComponentsInChildren<Light>(true))
            {
                if (light != null && light.enabled) return true;
            }
            return false;
        }

        private IEnumerator RotateSwitcher(float targetRotation, float initialRotation)
        {
            if (lightSwitchButton == null) { isFinished = true; yield break; }

            isFinished = false;
            if (switcherAudioSource != null) switcherAudioSource.Play();

            float distance = Mathf.Abs(targetRotation - initialRotation);
            float current  = initialRotation;
            int   dir      = targetRotation > initialRotation ? 1 : -1;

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
            if (lightSwitchButton != null)
                lightSwitchButton.localEulerAngles = new Vector3(angle, 0f, 0f);
        }
    }
}
