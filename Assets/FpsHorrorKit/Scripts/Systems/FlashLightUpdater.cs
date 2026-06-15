namespace FpsHorrorKit
{
    using UnityEngine;
    using UnityEngine.UI;

    public class FlashLightUpdater : MonoBehaviour
    {
        private const float MaxBatteryLevel = 100f;

        [SerializeField] private Item itemFlashLight;
        [SerializeField] private Image flashLightBatteryImage;
        [SerializeField] private float batteryDecraseSpeed = 2.5f;
        [SerializeField] private bool startWithFullBattery = true;


        private void Start()
        {
            if (itemFlashLight == null)
            {
                return;
            }

            if (startWithFullBattery)
            {
                itemFlashLight.energyLevel = MaxBatteryLevel;
                itemFlashLight.isUsingItem = false;
                itemFlashLight.isEnergyEnough = true;
            }

            if (flashLightBatteryImage != null)
            {
                flashLightBatteryImage.fillAmount = itemFlashLight.energyLevel / MaxBatteryLevel;
            }

            if (itemFlashLight.energyLevel > 0)
            {
                itemFlashLight.isEnergyEnough = true;
            }
        }
        public void UpdateBattery(float energyLevel)
        {
            if (itemFlashLight == null)
            {
                return;
            }

            itemFlashLight.energyLevel += energyLevel;

            if (itemFlashLight.energyLevel > MaxBatteryLevel)
            {
                itemFlashLight.energyLevel = MaxBatteryLevel;
            }

            if (flashLightBatteryImage != null)
            {
                flashLightBatteryImage.fillAmount = itemFlashLight.energyLevel / MaxBatteryLevel;
            }
        }
        private void LateUpdate()
        {
            if (itemFlashLight != null)
            {
                if (itemFlashLight.isUsingItem)
                {
                    if (itemFlashLight.energyLevel > 0)
                    {
                        itemFlashLight.energyLevel -= Time.deltaTime * batteryDecraseSpeed;
                        if (itemFlashLight.energyLevel < 0)
                        {
                            itemFlashLight.energyLevel = 0;
                        }

                        if (flashLightBatteryImage != null) { flashLightBatteryImage.fillAmount = itemFlashLight.energyLevel / MaxBatteryLevel; }

                        itemFlashLight.isEnergyEnough = itemFlashLight.energyLevel > 0;
                        ItemUsageSystem.Instance?.SetLanternRuntimeLight(itemFlashLight.isEnergyEnough);
                    }
                    else
                    {
                        itemFlashLight.isEnergyEnough = false;
                        ItemUsageSystem.Instance?.SetLanternRuntimeLight(false);
                    }
                }
            }
        }
    }
}
