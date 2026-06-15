namespace FpsHorrorKit
{
    using UnityEngine;
    using UnityEngine.Rendering.HighDefinition;

    public class ItemUsageSystem : MonoBehaviour
    {
        public static ItemUsageSystem Instance { get; private set; }

        private const float LanternIntensity = 600f;
        private const float LanternRange = 4.5f;
        private const float LanternVolumetricDimmer = 0.08f;
        private static readonly Color LanternColor = new Color(1f, 0.78f, 0.48f, 1f);

        [Header("Items")]
        [SerializeField] private Item itemLantern;
        [SerializeField] private Item itemCamera;

        [Header("Flashlight Start State")]
        [SerializeField] private bool startWithFlashlight = true;
        [SerializeField] private bool startFlashlightWithFullBattery = true;

        [Header("Item Objects Flaslight")]
        public GameObject lantern;
        public GameObject _light;
        public GameObject _lanternCanvas;

        [Header("Item Objects Camera")]
        public GameObject photoCaptureSystem;
        public GameObject cameraFrameUI;
        public GameObject cameraCanvas;
        public bool isAlbumActive = false;

        private FpsAssetsInputs _input;
        private bool isFirstCameraOpen;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _input = FindAnyObjectByType<FpsAssetsInputs>();
            ForceLanternVisualsOff();
        }

        private void Start()
        {
            ResolveReferences();

            if (itemLantern != null)
            {
                if (startWithFlashlight)
                    itemLantern.hasItem = true;

                if (startFlashlightWithFullBattery)
                    itemLantern.energyLevel = 100f;

                itemLantern.canUseItem = false;
                itemLantern.isUsingItem = false;
                itemLantern.isEnergyEnough = itemLantern.energyLevel > 0;
            }

            ForceLanternVisualsOff();

            if (itemCamera != null)
            {
                itemCamera.canUseItem = false;
                itemCamera.isUsingItem = false;
                itemCamera.isEnergyEnough = itemCamera.energyLevel > 0;
            }
        }

        private void Update()
        {
            if (_input == null)
                _input = FindAnyObjectByType<FpsAssetsInputs>();

            if (_input == null)
                return;

            CheckInputSelect();
            CheckInputUse();
        }

        private void CheckInputSelect()
        {
            if (isAlbumActive)
                return;

            if (_input.itemIndex == 1 && _input.isPressed)
            {
                if (_input.isSelectedItem)
                {
                    SelectFlashlight();
                }
                else
                {
                    DiSelectFlashlight();
                }

                DiSelectCamera();
                _input.isPressed = false;
                return;
            }

            if (_input.itemIndex == 2 && _input.isPressed)
            {
                SelectCamera();
                DiSelectFlashlight();
                _input.isPressed = false;
                return;
            }

            if (_input.itemIndex == 3 && _input.isPressed)
            {
                DiSelectFlashlight();
                DiSelectCamera();
                _input.isPressed = false;
                return;
            }

            if (_input.itemIndex == 4 && _input.isPressed)
            {
                DiSelectFlashlight();
                DiSelectCamera();
                _input.isPressed = false;
            }
        }

        public void CheckInputUse()
        {
            if (_input == null)
                return;

            if (_input.useFlashlight)
            {
                UseFlashlight();
                _input.useFlashlight = false;
            }

            if (_input.useCamera)
            {
                UseCamera();
                _input.useCamera = false;
            }
        }

        public void SelectFlashlight()
        {
            ResolveReferences();

            if (itemLantern == null)
            {
                Debug.LogError("Lantern item data not found!");
                return;
            }

            if (!itemLantern.hasItem)
            {
                Debug.LogWarning("[ItemUsageSystem] Lantern is not in inventory yet.");
                return;
            }

            itemLantern.canUseItem = true;
            itemLantern.isUsingItem = false;
            itemLantern.isEnergyEnough = itemLantern.energyLevel > 0;

            if (lantern != null)
                lantern.SetActive(true);

            if (_lanternCanvas != null)
                _lanternCanvas.SetActive(true);

            SetLanternRuntimeLight(false);
        }

        public void DiSelectFlashlight()
        {
            ResolveReferences();

            if (itemLantern != null && itemLantern.hasItem)
            {
                itemLantern.canUseItem = false;
                itemLantern.isUsingItem = false;
            }

            if (lantern != null)
                lantern.SetActive(false);

            if (_lanternCanvas != null)
                _lanternCanvas.SetActive(false);

            SetLanternRuntimeLight(false);
        }

        public void UseFlashlight()
        {
            ResolveReferences();

            if (itemLantern == null)
            {
                Debug.LogError("Lantern item data not found!");
                return;
            }

            if (!itemLantern.hasItem)
                return;

            if (!itemLantern.canUseItem)
            {
                itemLantern.canUseItem = true;
                if (lantern != null)
                    lantern.SetActive(true);
                if (_lanternCanvas != null)
                    _lanternCanvas.SetActive(true);
            }

            itemLantern.isEnergyEnough = itemLantern.energyLevel > 0;
            itemLantern.isUsingItem = !itemLantern.isUsingItem;
            SetLanternRuntimeLight(itemLantern.isUsingItem);
        }

        public void UseLanternFromInventory()
        {
            ResolveReferences();

            if (itemLantern == null || !itemLantern.hasItem)
                return;

            itemLantern.canUseItem = true;
            itemLantern.isEnergyEnough = itemLantern.energyLevel > 0;
            itemLantern.isUsingItem = itemLantern.isEnergyEnough;

            if (lantern != null)
                lantern.SetActive(true);

            if (_lanternCanvas != null)
                _lanternCanvas.SetActive(true);

            SetLanternRuntimeLight(itemLantern.isUsingItem);
        }

        public void SetLanternRuntimeLight(bool active)
        {
            ResolveReferences();

            bool canEmit = active &&
                           itemLantern != null &&
                           itemLantern.hasItem &&
                           itemLantern.canUseItem &&
                           itemLantern.isUsingItem &&
                           itemLantern.isEnergyEnough;

            Light lanternLight = ResolveLanternLight();
            if (lanternLight == null)
                return;

            ConfigureLanternLight(lanternLight, canEmit);
        }

        public void SelectCamera()
        {
            ResolveReferences();

            if (photoCaptureSystem == null) { Debug.LogError("Camera Object not found!"); return; }
            if (cameraFrameUI == null) { Debug.LogError("Camera Frame UI not found!"); return; }
            if (cameraCanvas == null) { Debug.LogError("Camera Canvas not found!"); return; }
            if (itemCamera == null) { Debug.LogError("Camera item data not found!"); return; }

            if (itemCamera.hasItem)
            {
                itemCamera.canUseItem = _input != null && _input.isSelectedItem;
                itemCamera.isUsingItem = itemCamera.canUseItem;

                photoCaptureSystem.SetActive(itemCamera.canUseItem);
                cameraFrameUI.SetActive(itemCamera.canUseItem);
                cameraCanvas.SetActive(itemCamera.canUseItem);

                if (!isFirstCameraOpen)
                {
                    InteractMessageScript.Instance?.ShowMessage("Albümü açmak için TAB tuşuna bas.", 4f);
                    isFirstCameraOpen = true;
                }
            }
        }

        public void DiSelectCamera()
        {
            ResolveReferences();

            if (photoCaptureSystem == null || cameraFrameUI == null || cameraCanvas == null || itemCamera == null)
                return;

            if (itemCamera.hasItem)
            {
                itemCamera.canUseItem = false;
                itemCamera.isUsingItem = false;

                photoCaptureSystem.SetActive(false);
                cameraFrameUI.SetActive(false);
                cameraCanvas.SetActive(false);
            }
        }

        public void UseCamera()
        {
            ResolveReferences();

            if (photoCaptureSystem == null || PhotoCaptureSystem.Instance == null || itemCamera == null)
                return;

            if (itemCamera.hasItem && itemCamera.canUseItem && itemCamera.isEnergyEnough)
                PhotoCaptureSystem.Instance.CapturePhoto();
        }

        private void ResolveReferences()
        {
            if (_input == null)
                _input = FindAnyObjectByType<FpsAssetsInputs>();

            ResolveLanternRoot();
            ResolveLanternCanvas();
            ResolveLanternLight();
            ResolveCameraReferences();
        }

        private void ResolveLanternRoot()
        {
            if (lantern != null)
                return;

            Camera mainCamera = Camera.main;
            if (mainCamera == null)
                mainCamera = FindAnyObjectByType<Camera>();

            if (mainCamera != null)
            {
                Transform foundLantern = FindChildRecursive(mainCamera.transform, "Lantern");
                if (foundLantern != null)
                {
                    lantern = foundLantern.gameObject;
                    Debug.Log("[ItemUsageSystem] Resolved lantern under Main Camera: " + lantern.name);
                    return;
                }
            }

            foreach (Transform transform in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (transform != null && transform.name == "Lantern" && transform.GetComponentInChildren<Light>(true) != null)
                {
                    lantern = transform.gameObject;
                    Debug.Log("[ItemUsageSystem] Resolved lantern by scene search: " + lantern.name);
                    return;
                }
            }
        }

        private void ResolveLanternCanvas()
        {
            if (_lanternCanvas != null)
                return;

            Transform localCanvas = FindChildRecursive(transform, "LanternCanvas");
            if (localCanvas != null)
            {
                _lanternCanvas = localCanvas.gameObject;
                return;
            }

            foreach (Transform transform in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (transform != null && transform.name == "LanternCanvas")
                {
                    _lanternCanvas = transform.gameObject;
                    return;
                }
            }
        }

        private void ResolveCameraReferences()
        {
            if (photoCaptureSystem == null)
            {
                Transform foundPhotoSystem = FindChildRecursive(transform, "PhotoCaptureSystem");
                if (foundPhotoSystem != null)
                    photoCaptureSystem = foundPhotoSystem.gameObject;
            }

            if (cameraFrameUI == null)
            {
                Transform foundCameraFrame = FindChildRecursive(transform, "Camera Frame");
                if (foundCameraFrame != null)
                    cameraFrameUI = foundCameraFrame.gameObject;
            }

            if (cameraCanvas == null)
            {
                Transform foundCameraCanvas = FindChildRecursive(transform, "PhotoCameraCanvas");
                if (foundCameraCanvas != null)
                    cameraCanvas = foundCameraCanvas.gameObject;
            }
        }

        private Light ResolveLanternLight()
        {
            Light lanternLight = null;

            if (_light != null)
                lanternLight = _light.GetComponent<Light>() ?? _light.GetComponentInChildren<Light>(true);

            if (lanternLight == null && lantern != null)
                lanternLight = lantern.GetComponentInChildren<Light>(true);

            if (lanternLight == null)
                lanternLight = CreateRuntimeLanternLight();

            if (lanternLight != null)
                _light = lanternLight.gameObject;

            return lanternLight;
        }

        private Light CreateRuntimeLanternLight()
        {
            Transform parent = lantern != null ? lantern.transform : transform;
            GameObject runtimeLight = new GameObject("Lantern Runtime Light");
            runtimeLight.transform.SetParent(parent, false);
            runtimeLight.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            runtimeLight.transform.localRotation = Quaternion.identity;
            runtimeLight.transform.localScale = Vector3.one;

            Light lightComponent = runtimeLight.AddComponent<Light>();
            lightComponent.type = LightType.Point;

            if (runtimeLight.GetComponent<HDAdditionalLightData>() == null)
                runtimeLight.AddComponent<HDAdditionalLightData>();

            Debug.LogWarning("[ItemUsageSystem] Lantern Light was missing. Created Lantern Runtime Light.");
            return lightComponent;
        }

        private void ConfigureLanternLight(Light lightComponent, bool enabled)
        {
            if (lightComponent == null)
                return;

            lightComponent.gameObject.SetActive(enabled);
            lightComponent.enabled = enabled;
            lightComponent.type = LightType.Point;
            lightComponent.color = LanternColor;
            lightComponent.intensity = LanternIntensity;
            lightComponent.range = LanternRange;
            lightComponent.shadows = LightShadows.None;

            HDAdditionalLightData hdLight = lightComponent.GetComponent<HDAdditionalLightData>();
            if (hdLight == null)
                hdLight = lightComponent.gameObject.AddComponent<HDAdditionalLightData>();

            hdLight.affectsVolumetric = enabled;
            hdLight.SetLightDimmer(enabled ? 1f : 0f, enabled ? LanternVolumetricDimmer : 0f);

            SetLanternFlameActive(enabled);
        }

        private void ForceLanternVisualsOff()
        {
            ResolveLanternRoot();
            ResolveLanternCanvas();

            if (lantern != null)
            {
                foreach (Light lightComponent in lantern.GetComponentsInChildren<Light>(true))
                    ConfigureLanternLight(lightComponent, false);

                SetLanternFlameActive(false);
                lantern.SetActive(false);
            }

            if (_lanternCanvas != null)
                _lanternCanvas.SetActive(false);
        }

        private void SetLanternFlameActive(bool active)
        {
            if (lantern == null)
                return;

            foreach (ParticleSystem particle in lantern.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (particle == null)
                    continue;

                ParticleSystem.MainModule main = particle.main;
                main.playOnAwake = false;

                if (active)
                {
                    particle.gameObject.SetActive(true);
                    particle.Play(true);
                }
                else
                {
                    particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    particle.gameObject.SetActive(false);
                }
            }
        }

        private Transform FindChildRecursive(Transform parent, string name)
        {
            if (parent == null)
                return null;

            foreach (Transform child in parent)
            {
                if (child.name == name)
                    return child;

                Transform found = FindChildRecursive(child, name);
                if (found != null)
                    return found;
            }

            return null;
        }
    }
}
