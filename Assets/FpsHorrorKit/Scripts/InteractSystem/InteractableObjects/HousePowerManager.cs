namespace FpsHorrorKit
{
    using System.Collections.Generic;
    using UnityEngine;

    public class HousePowerManager : MonoBehaviour
    {
        public static HousePowerManager Instance { get; private set; }

        [Header("Initial Power State")]
        [SerializeField] private bool groundFloorPower = true;
        [SerializeField] private bool firstFloorPower = false;
        [SerializeField] private bool basementPower = true;

        [Header("Initial Switch State")]
        [SerializeField] private bool groundFloorSwitchesStartOn = true;
        [SerializeField] private bool firstFloorSwitchesStartOn = false;
        [SerializeField] private bool basementSwitchesStartOn = true;

        [Header("Breaker Safety")]
        [Tooltip("When the basement breaker turns ON, reset first floor switches to OFF so lights don't auto-enable.")]
        [SerializeField] private bool resetFirstFloorSwitchesWhenBreakerTurnsOn = true;
        [Tooltip("When the basement breaker turns OFF, reset first floor switches to OFF.")]
        [SerializeField] private bool resetFirstFloorSwitchesWhenBreakerTurnsOff = true;

        private readonly List<FloorLightSwitch> registeredSwitches = new List<FloorLightSwitch>();

        public bool GroundFloorPower => groundFloorPower;
        public bool FirstFloorPower  => firstFloorPower;
        public bool BasementPower    => basementPower;

        // -------------------------------------------------------------------------
        // Lifecycle
        // -------------------------------------------------------------------------

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning($"[HousePowerManager] Duplicate found on '{name}'. Destroying this one.");
                Destroy(this);
                return;
            }

            Instance = this;

            // Hard-code the canonical starting state and safety configuration to override any Inspector values
            groundFloorPower = true;
            firstFloorPower  = false;
            basementPower    = true;

            groundFloorSwitchesStartOn = true;
            firstFloorSwitchesStartOn = false;
            basementSwitchesStartOn = true;

            resetFirstFloorSwitchesWhenBreakerTurnsOn = true;
            resetFirstFloorSwitchesWhenBreakerTurnsOff = true;

            Debug.Log("[HousePowerManager] Initialized with hardcoded safety configuration.");
        }

        private void Start()
        {
            ApplyInitialSceneState();
            RunRuntimeDiagnostics();
        }

        private void RunRuntimeDiagnostics()
        {
            Debug.Log($"[HousePowerDiagnostics] Total registered switches: {registeredSwitches.Count}");
            foreach (FloorLightSwitch sw in registeredSwitches)
            {
                if (sw == null) continue;
                Debug.Log($"[HousePowerDiagnostics] Switch '{sw.name}' | ResolvedFloor: {sw.ResolvedFloor} | isOn: {sw.IsOn} | defaultOn: {GetDefaultSwitchState(sw.ResolvedFloor)} | useManagerInitialState: {sw.UseManagerInitialState} | Controlled lights: {sw.ControlledLights.Count}");
            }
        }

        // -------------------------------------------------------------------------
        // Factory / singleton helper
        // -------------------------------------------------------------------------

        public static HousePowerManager GetOrCreate()
        {
            if (Instance != null)
                return Instance;

            foreach (HousePowerManager existing in Object.FindObjectsByType<HousePowerManager>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existing == null) continue;
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("HOUSE_POWER_MANAGER");
            Instance = go.AddComponent<HousePowerManager>();
            Debug.Log("[HousePowerManager] Auto-created singleton.");
            return Instance;
        }

        // -------------------------------------------------------------------------
        // Switch registration
        // -------------------------------------------------------------------------

        public void RegisterSwitch(FloorLightSwitch sw)
        {
            if (sw == null || registeredSwitches.Contains(sw)) return;
            registeredSwitches.Add(sw);
        }

        public void UnregisterSwitch(FloorLightSwitch sw)
        {
            if (sw != null) registeredSwitches.Remove(sw);
        }

        // -------------------------------------------------------------------------
        // Initial state
        // -------------------------------------------------------------------------

        public void ApplyInitialSceneState()
        {
            // Hard-code the canonical starting state and safety configuration to override any Inspector values
            groundFloorPower = true;
            firstFloorPower  = false;
            basementPower    = true;

            groundFloorSwitchesStartOn = true;
            firstFloorSwitchesStartOn = false;
            basementSwitchesStartOn = true;

            resetFirstFloorSwitchesWhenBreakerTurnsOn = true;
            resetFirstFloorSwitchesWhenBreakerTurnsOff = true;

            Debug.Log("[HousePowerManager] GroundFloor power: ON");
            Debug.Log("[HousePowerManager] FirstFloor power: OFF");
            Debug.Log("[HousePowerManager] Basement power: ON");

            foreach (FloorLightSwitch sw in registeredSwitches)
            {
                if (sw != null)
                    sw.ApplyInitialStateFromManager();
            }

            ApplyAllSwitchOutputs();
            Debug.Log("[HousePowerManager] Initial scene state applied.");
        }

        // -------------------------------------------------------------------------
        // Power queries
        // -------------------------------------------------------------------------

        public bool HasPower(HouseFloor floor)
        {
            switch (NormalizeFloor(floor))
            {
                case HouseFloor.FirstFloor: return firstFloorPower;
                case HouseFloor.Basement:   return basementPower;
                default:                    return groundFloorPower;  // GroundFloor
            }
        }

        public bool GetDefaultSwitchState(HouseFloor floor)
        {
            switch (NormalizeFloor(floor))
            {
                case HouseFloor.FirstFloor: return firstFloorSwitchesStartOn;
                case HouseFloor.Basement:   return basementSwitchesStartOn;
                default:                    return groundFloorSwitchesStartOn;
            }
        }

        // -------------------------------------------------------------------------
        // Power setters
        // -------------------------------------------------------------------------

        /// <summary>Called only by BasementBreakerSwitch to control First Floor power.</summary>
        public void SetFirstFloorPowerFromBreaker(bool powered)
        {
            Debug.Log($"[HousePowerManager] SetFirstFloorPowerFromBreaker({powered}) called. Current firstFloorPower={firstFloorPower}. Registered switches count={registeredSwitches.Count}");
            if (powered)
            {
                // Breaker turning ON: give power but reset switches so lights don't auto-enable
                if (resetFirstFloorSwitchesWhenBreakerTurnsOn)
                {
                    Debug.Log("[HousePowerManager] Resetting first floor switches before turning power ON.");
                    SetFloorSwitchStates(HouseFloor.FirstFloor, false, false);
                    Debug.Log("[HousePowerManager] Basement breaker toggled: ON — FirstFloor switches reset to OFF.");
                }
                firstFloorPower = true;
                Debug.Log("[HousePowerManager] FirstFloor power: ON (breaker opened).");
            }
            else
            {
                // Breaker turning OFF: cut power and reset switches
                firstFloorPower = false;
                Debug.Log("[HousePowerManager] FirstFloor power: OFF (breaker closed).");

                if (resetFirstFloorSwitchesWhenBreakerTurnsOff)
                {
                    SetFloorSwitchStates(HouseFloor.FirstFloor, false, false);
                    Debug.Log("[HousePowerManager] FirstFloor switches reset to OFF due to power loss.");
                }
            }

            Debug.Log("[HousePowerManager] Applying all switch outputs after breaker toggle.");
            ApplyAllSwitchOutputs();
        }

        /// <summary>Generic floor power setter (avoids special breaker reset logic).</summary>
        public void SetFloorPower(HouseFloor floor, bool powered)
        {
            switch (NormalizeFloor(floor))
            {
                case HouseFloor.FirstFloor: firstFloorPower  = powered; break;
                case HouseFloor.Basement:   basementPower    = powered; break;
                default:                    groundFloorPower = powered; break;
            }

            Debug.Log($"[HousePowerManager] {NormalizeFloor(floor)} power set to: {(powered ? "ON" : "OFF")}");
            ApplyAllSwitchOutputs();
        }

        // -------------------------------------------------------------------------
        // Switch state helpers
        // -------------------------------------------------------------------------

        public void SetFloorSwitchStates(HouseFloor floor, bool isOn, bool animate)
        {
            HouseFloor normalized = NormalizeFloor(floor);
            foreach (FloorLightSwitch sw in registeredSwitches)
            {
                if (sw == null || sw.ResolvedFloor != normalized) continue;
                sw.SetSwitchState(isOn, animate);
            }
        }

        public void ApplyAllSwitchOutputs()
        {
            foreach (FloorLightSwitch sw in registeredSwitches)
            {
                if (sw != null) sw.ApplyOutput();
            }
        }

        // -------------------------------------------------------------------------
        // Private helpers
        // -------------------------------------------------------------------------

        private static HouseFloor NormalizeFloor(HouseFloor floor)
        {
            return floor == HouseFloor.Auto ? HouseFloor.GroundFloor : floor;
        }
    }
}
