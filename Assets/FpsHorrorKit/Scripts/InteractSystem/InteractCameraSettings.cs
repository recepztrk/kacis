namespace FpsHorrorKit
{
    using UnityEngine;
    using UnityEngine.Rendering;
    using UnityEngine.Rendering.HighDefinition;

    public class InteractCameraSettings : MonoBehaviour
    {
        private Volume volume;
        private DepthOfField depthOfField;
        private float startFocusDistance;

        public static InteractCameraSettings Instance;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            // Depth of Field is optional. Inventory cursor handling must still work when
            // the active HDRP Volume only contains night/fog/exposure overrides.
            if (TryFindDepthOfField(out depthOfField))
            {
                startFocusDistance = depthOfField.focusDistance.value;
            }
        }

        public void Interacting(float focusDistanceWhenInspecting = .5f)
        {
            if (depthOfField != null)
            {
                depthOfField.focusDistance.value = focusDistanceWhenInspecting;
            }
        }

        public void NotInteracting()
        {
            if (depthOfField != null)
            {
                depthOfField.focusDistance.value = startFocusDistance;
            }
        }

        public void ShowCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void HideCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private bool TryFindDepthOfField(out DepthOfField foundDepthOfField)
        {
            foundDepthOfField = null;

            Volume[] volumes = FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Volume candidate in volumes)
            {
                if (candidate == null)
                {
                    continue;
                }

                VolumeProfile profile = candidate.sharedProfile;
                if (profile == null || profile.components == null)
                {
                    continue;
                }

                foreach (VolumeComponent component in profile.components)
                {
                    if (component is DepthOfField dof)
                    {
                        volume = candidate;
                        foundDepthOfField = dof;
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
