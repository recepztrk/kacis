namespace FpsHorrorKit
{
    using System.Collections;
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.Rendering.HighDefinition;

    /// <summary>
    /// Floor-aware light switch.
    /// Light state formula: Light.enabled = HasPower(floor) AND isOn
    /// Never calls SetActive on light GameObjects — only toggles Light.enabled and HDAdditionalLightData dimmer.
    /// </summary>
    public class FloorLightSwitch : MonoBehaviour, IInteractable
    {
        [Header("Power Routing")]
        [SerializeField] private HousePowerManager powerManager;
        [SerializeField] private HouseFloor assignedFloor = HouseFloor.Auto;
        [Tooltip("Use the floor's default switch state from HousePowerManager on Start.")]
        [SerializeField] private bool useManagerInitialState = true;
        [SerializeField] private bool isOn = false;

        [Header("Controlled Lights")]
        [Tooltip("Optional root GameObject whose child Lights this switch controls. Leave empty to auto-detect.")]
        public GameObject _light;
        [SerializeField] private List<Light> controlledLights = new List<Light>();

        [Header("Rotation Settings")]
        public Transform lightSwitchButton;
        public AudioSource switcherAudioSource;
        public float onRotationAngle;
        public float offRotationAngle;
        public float rotationSpeed = 200f;

        [Header("Interact UI")]
        [SerializeField] private string interactText = "Işığı aç/kapat [E]";

        // ── legacy field kept for prefab compatibility; not used for logic ──
        [HideInInspector] public bool lightActiveOnAwake = false;

        private bool isFinished = true;
        private HouseFloor resolvedFloor = HouseFloor.GroundFloor;

        public HouseFloor ResolvedFloor => resolvedFloor;
        public bool IsOn => isOn;
        public bool UseManagerInitialState => useManagerInitialState;
        public IReadOnlyList<Light> ControlledLights => controlledLights;

        // -------------------------------------------------------------------------
        // Lifecycle
        // -------------------------------------------------------------------------

        protected virtual void Awake()
        {
            ResolveReferences();
            resolvedFloor = ResolveAssignedFloor();
            powerManager  = powerManager != null ? powerManager : HousePowerManager.GetOrCreate();
            powerManager.RegisterSwitch(this);

            // Apply initial state immediately so lights are correct before Start
            ApplyInitialStateFromManager();
        }

        protected virtual void Start()
        {
            isFinished = true;
            // Re-apply in Start in case HousePowerManager.ApplyInitialSceneState runs after Awake
            ApplyOutput();
            SetSwitchRotation(isOn ? onRotationAngle : offRotationAngle);
        }

        protected virtual void OnDestroy()
        {
            if (powerManager != null)
                powerManager.UnregisterSwitch(this);
        }

        // -------------------------------------------------------------------------
        // Public API
        // -------------------------------------------------------------------------

        public void ConfigureForFloor(HousePowerManager manager, HouseFloor floor, bool useManagerStartState)
        {
            if (powerManager != null && powerManager != manager)
                powerManager.UnregisterSwitch(this);

            powerManager = manager;
            assignedFloor = floor;
            useManagerInitialState = useManagerStartState;
            resolvedFloor = ResolveAssignedFloor();
            ResolveReferences();

            if (powerManager != null)
                powerManager.RegisterSwitch(this);
        }

        public void ApplyInitialStateFromManager()
        {
            ResolveReferences();
            resolvedFloor = ResolveAssignedFloor();

            if (powerManager == null)
                powerManager = HousePowerManager.GetOrCreate();

            bool defaultOn = useManagerInitialState
                ? powerManager.GetDefaultSwitchState(resolvedFloor)
                : lightActiveOnAwake;

            // SAFETY: First floor switches must NEVER start ON
            if (resolvedFloor == HouseFloor.FirstFloor)
            {
                defaultOn = false;
            }

            isOn = defaultOn;
            SetSwitchRotation(isOn ? onRotationAngle : offRotationAngle);
            ApplyOutput();
        }

        public void SetSwitchState(bool on, bool animate)
        {
            Debug.Log($"[FloorLightSwitch] {name} (floor={resolvedFloor}) SetSwitchState: on={on}, animate={animate}");
            isOn = on;
            ApplyOutput();

            float target = isOn ? onRotationAngle : offRotationAngle;
            if (animate && isActiveAndEnabled)
                StartCoroutine(RotateSwitcher(target));
            else
                SetSwitchRotation(target);
        }

        /// <summary>Evaluates Light.enabled = HasPower(floor) AND isOn.</summary>
        public void ApplyOutput()
        {
            ResolveReferences();

            if (powerManager == null)
                powerManager = HousePowerManager.GetOrCreate();

            bool floorHasPower = powerManager != null && powerManager.HasPower(resolvedFloor);
            bool shouldEnable  = floorHasPower && isOn;

            Debug.Log($"[FloorLightSwitch] {name} (floor={resolvedFloor}) ApplyOutput: floorHasPower={floorHasPower}, isOn={isOn} -> shouldEnable={shouldEnable}");

            foreach (Light light in controlledLights)
            {
                if (light == null) continue;

                // Keep the GameObject active; only toggle the Light component
                if (!light.gameObject.activeSelf)
                    light.gameObject.SetActive(true);

                light.enabled = shouldEnable;

                HDAdditionalLightData hd = light.GetComponent<HDAdditionalLightData>();
                if (hd != null)
                    hd.SetLightDimmer(shouldEnable ? 1f : 0f, shouldEnable ? 1f : 0f);
            }
        }

        // -------------------------------------------------------------------------
        // IInteractable
        // -------------------------------------------------------------------------

        public virtual void Interact()
        {
            if (!isFinished) return;
            SetSwitchState(!isOn, true);
            Debug.Log($"[FloorLightSwitch] '{name}' toggled {(isOn ? "ON" : "OFF")}, floor={resolvedFloor}, power={powerManager != null && powerManager.HasPower(resolvedFloor)}, lights={(isOn && powerManager != null && powerManager.HasPower(resolvedFloor) ? "ON" : "OFF")}");
        }

        public virtual void Highlight()
        {
            if (PlayerInteract.Instance != null)
                PlayerInteract.Instance.ChangeInteractText(interactText);
        }

        public virtual void HoldInteract() { }
        public virtual void UnHighlight() { }

        // -------------------------------------------------------------------------
        // Floor auto-detection
        // -------------------------------------------------------------------------

        public static HouseFloor GuessFloorFromHierarchy(Transform target)
        {
            string path = GetHierarchyPath(target).ToLowerInvariant();

            if (path.Contains("floor_2") || path.Contains("firstfloor") || path.Contains("first_floor"))
                return HouseFloor.FirstFloor;

            if (path.Contains("bodrum") || path.Contains("basement"))
                return HouseFloor.Basement;

            return HouseFloor.GroundFloor;
        }

        // -------------------------------------------------------------------------
        // Private helpers
        // -------------------------------------------------------------------------

        private HouseFloor ResolveAssignedFloor()
        {
            if (assignedFloor != HouseFloor.Auto)
                return assignedFloor;

            return GuessFloorFromHierarchy(transform);
        }

        private void ResolveReferences()
        {
            // Auto-find switch button
            if (lightSwitchButton == null)
            {
                Transform btn = FindChildByName(transform, "Light_Switch_Button");
                if (btn != null) lightSwitchButton = btn;
            }

            // Auto-find light root
            if (_light == null)
            {
                Light childLight = GetComponentInChildren<Light>(true);
                if (childLight != null) _light = childLight.gameObject;
            }

            if (controlledLights == null)
                controlledLights = new List<Light>();

            controlledLights.RemoveAll(l => l == null);

            // Populate from _light if list is empty
            if (controlledLights.Count == 0)
            {
                Light[] lights = _light != null
                    ? _light.GetComponentsInChildren<Light>(true)
                    : GetComponentsInChildren<Light>(true);

                foreach (Light l in lights)
                {
                    if (l != null && !controlledLights.Contains(l))
                        controlledLights.Add(l);
                }
            }
        }

        private IEnumerator RotateSwitcher(float targetRotation)
        {
            if (lightSwitchButton == null) { isFinished = true; yield break; }

            isFinished = false;
            if (switcherAudioSource != null) switcherAudioSource.Play();

            float current  = lightSwitchButton.localEulerAngles.x;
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
            if (lightSwitchButton != null)
                lightSwitchButton.localEulerAngles = new Vector3(angle, 0f, 0f);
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

        private static string GetHierarchyPath(Transform t)
        {
            if (t == null) return string.Empty;
            var names = new List<string>();
            Transform cur = t;
            while (cur != null) { names.Add(cur.name); cur = cur.parent; }
            names.Reverse();
            return string.Join("/", names);
        }
    }
}
