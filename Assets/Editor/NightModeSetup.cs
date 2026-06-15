#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

public static class NightModeSetup
{
    private const string NightVolumeName = "NIGHT_GLOBAL_VOLUME";
    private const string NightProfilePath = "Assets/Settings/NightGlobalVolumeProfile.asset";
    private const float NightVolumePriority = 999f;
    private const float NightExposureEv = -0.15f;

    private static void QueueNightProfileRepairAfterReload()
    {
        EditorApplication.delayCall += RepairNightProfileAssetIfNeeded;
    }

    [MenuItem("Tools/Horror Kit/Apply Night Mode to Current Scene")]
    public static void ApplyNightModeToCurrentScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Night Mode setup is an edit-mode tool. Exit Play Mode before applying scene changes.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Night Mode setup failed: no valid active scene is loaded.");
            return;
        }

        StringBuilder report = new StringBuilder();
        report.AppendLine($"Night Mode setup started for scene: {scene.path}");
        report.AppendLine();
        report.AppendLine(BuildSceneLightingReport(scene, "Before changes"));

        VolumeProfile profile = GetOrCreateNightProfile();
        ConfigureNightProfile(profile);

        // Add an overriding global volume instead of editing the existing sky/fog profile.
        Volume nightVolume = GetOrCreateNightVolume(scene);
        RemoveMissingScriptsFromNightVolume(nightVolume.gameObject);
        Undo.RecordObject(nightVolume, "Configure Night Global Volume");
        nightVolume.isGlobal = true;
        nightVolume.priority = NightVolumePriority;
        nightVolume.weight = 1f;
        nightVolume.sharedProfile = profile;
        EditorUtility.SetDirty(nightVolume);

        // Directional lights are preserved for easy rollback, but they no longer illuminate the scene.
        List<string> dimmedDirectionalLights = DisableDirectionalLights(scene);
        if (dimmedDirectionalLights.Count > 0)
        {
            report.AppendLine("Directional Lights changed:");
            foreach (string entry in dimmedDirectionalLights)
                report.AppendLine($"  - {entry}");
            report.AppendLine();
        }

        // Clear runtime scene lightmap references only; no lightmap, lighting data, or profile asset is deleted.
        int previousLightmapCount = LightmapSettings.lightmaps?.Length ?? 0;
        if (previousLightmapCount > 0)
            LightmapSettings.lightmaps = Array.Empty<LightmapData>();
        report.AppendLine($"LightmapSettings.lightmaps cleared from {previousLightmapCount} to {(LightmapSettings.lightmaps?.Length ?? 0)}.");
        report.AppendLine("LightingDataAsset assets are not deleted by this tool.");
        report.AppendLine();

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);

        report.AppendLine(BuildSceneLightingReport(scene, "After changes"));
        Debug.Log(report.ToString());
    }

    [MenuItem("Tools/Horror Kit/Apply Night Mode to All Scenes")]
    public static void ApplyNightModeToAllScenes()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Night Mode setup is an edit-mode tool. Exit Play Mode before applying changes.");
            return;
        }

        string[] scenePaths =
        {
            "Assets/FpsHorrorKit/Scenes/MainScene.unity",
            "Assets/OutdoorsScene.unity"
        };

        foreach (string scenePath in scenePaths)
        {
            if (!System.IO.File.Exists(scenePath))
                continue;

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            ApplyNightModeToCurrentScene();
        }
    }

    [MenuItem("Tools/Horror Kit/Revert Night Mode from Current Scene")]
    public static void RevertNightModeFromCurrentScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Night Mode revert is an edit-mode tool. Exit Play Mode before reverting scene changes.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Night Mode revert failed: no valid active scene is loaded.");
            return;
        }

        GameObject volumeObject = FindRootOrChildByName(scene, NightVolumeName);
        if (volumeObject != null)
        {
            Undo.DestroyObjectImmediate(volumeObject);
            Debug.Log($"Removed night mode volume object: {NightVolumeName}");
        }
        else
        {
            Debug.Log($"No night mode volume object found with name: {NightVolumeName}");
        }

        int lightCount = 0;
        foreach (Light light in FindSceneObjects<Light>(scene))
        {
            if (light == null || light.type != LightType.Directional)
                continue;

            Undo.RecordObject(light, "Revert Directional Light From Night Mode");
            light.enabled = true;
            light.intensity = 130000f;
            EditorUtility.SetDirty(light);

            HDAdditionalLightData hdLight = light.GetComponent<HDAdditionalLightData>();
            if (hdLight != null)
            {
                Undo.RecordObject(hdLight, "Revert HDRP Directional Light From Night Mode");
                hdLight.SetLightDimmer(1f, 1f);
                SetSerializedHdLightIntensity(hdLight, 130000f, false);
                EditorUtility.SetDirty(hdLight);
            }

            lightCount++;
            Debug.Log($"Restored directional light: {GetHierarchyPath(light.transform)} to enabled=true, intensity=130000");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Revert Night Mode completed. Restored {lightCount} Directional Lights.");
    }

    [MenuItem("Tools/Horror Kit/Revert Night Mode from All Scenes")]
    public static void RevertNightModeFromAllScenes()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Night Mode revert is an edit-mode tool. Exit Play Mode before reverting changes.");
            return;
        }

        string[] scenePaths =
        {
            "Assets/FpsHorrorKit/Scenes/MainScene.unity",
            "Assets/OutdoorsScene.unity"
        };

        foreach (string scenePath in scenePaths)
        {
            if (!System.IO.File.Exists(scenePath))
                continue;

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            RevertNightModeFromCurrentScene();
        }
    }


    public static void RepairNightProfileAsset()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Night profile repair is an edit-mode tool. Exit Play Mode before repairing the asset.");
            return;
        }

        VolumeProfile profile = GetOrCreateNightProfile();
        ConfigureNightProfile(profile, true);

        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(NightProfilePath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh();

        Debug.Log($"Night Mode profile repaired: {NightProfilePath}");
    }

    private static void RepairNightProfileAssetIfNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(NightProfilePath);
        if (profile == null || !NightProfileNeedsRepair(profile))
            return;

        ConfigureNightProfile(profile, false);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(NightProfilePath, ImportAssetOptions.ForceUpdate);

        Debug.Log($"Night Mode profile auto-repaired after script reload: {NightProfilePath}");
    }

    private static VolumeProfile GetOrCreateNightProfile()
    {
        EnsureSettingsFolder();

        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(NightProfilePath);
        if (profile != null)
            return profile;

        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, NightProfilePath);
        AssetDatabase.SaveAssets();
        return profile;
    }

    private static void EnsureSettingsFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Settings"))
            AssetDatabase.CreateFolder("Assets", "Settings");
    }

    private static void ConfigureNightProfile(VolumeProfile profile, bool recordUndo = true)
    {
        if (profile == null)
            return;

        if (recordUndo)
            Undo.RecordObject(profile, "Configure Night Volume Profile");

        RemoveMissingProfileComponents(profile);

        // Visual Environment uses a very dark Gradient Sky instead of a no-sky setup, so HDRP still has faint ambient light.
        VisualEnvironment visualEnvironment = GetOrAddOverride<VisualEnvironment>(profile);
        SetOverride(visualEnvironment.skyType, (int)SkyType.Gradient);
        SetOverride(visualEnvironment.cloudType, 0);
        SetOverride(visualEnvironment.skyAmbientMode, SkyAmbientMode.Dynamic);

        GradientSky gradientSky = GetOrAddOverride<GradientSky>(profile);
        SetOverride(gradientSky.top, new Color(0.008f, 0.009f, 0.014f, 1f));
        SetOverride(gradientSky.middle, new Color(0.018f, 0.017f, 0.022f, 1f));
        SetOverride(gradientSky.bottom, new Color(0.006f, 0.0055f, 0.006f, 1f));
        SetOverride(gradientSky.gradientDiffusion, 0.8f);
        SetOverride(gradientSky.multiplier, 0.18f);
        SetOverride(gradientSky.exposure, 0f);

        // Fixed exposure avoids auto-exposure brightening or crushing the scene during Play Mode.
        Exposure exposure = GetOrAddOverride<Exposure>(profile);
        SetOverride(exposure.mode, ExposureMode.Fixed);
        SetOverride(exposure.fixedExposure, NightExposureEv);
        SetOverride(exposure.compensation, NightExposureEv);
        SetOverride(exposure.limitMin, NightExposureEv);
        SetOverride(exposure.limitMax, NightExposureEv);

        Fog fog = GetOrAddOverride<Fog>(profile);
        SetOverride(fog.enabled, false);
        SetOverride(fog.colorMode, FogColorMode.ConstantColor);
        SetOverride(fog.color, new Color(0.024f, 0.023f, 0.025f, 1f));
        SetOverride(fog.tint, new Color(0.88f, 0.84f, 0.78f, 1f));
        SetOverride(fog.maxFogDistance, 260f);
        SetOverride(fog.mipFogNear, 0f);
        SetOverride(fog.mipFogFar, 180f);
        SetOverride(fog.baseHeight, -2f);
        SetOverride(fog.maximumHeight, 45f);
        SetOverride(fog.meanFreePath, 180f);
        SetOverride(fog.enableVolumetricFog, true);
        SetOverride(fog.albedo, new Color(0.16f, 0.155f, 0.15f, 1f));
        SetOverride(fog.globalLightProbeDimmer, 0.35f);
        SetOverride(fog.depthExtent, 120f);
        SetOverride(fog.anisotropy, 0.03f);
        fog.fogControlMode = FogControl.Balance;
        fog.volumetricFogBudget = 0.33f;
        fog.resolutionDepthRatio = 0.66f;

        // Post color grading cools the image without stacking another large exposure drop.
        Tonemapping tonemapping = GetOrAddOverride<Tonemapping>(profile);
        SetOverride(tonemapping.mode, TonemappingMode.ACES);

        ColorAdjustments colorAdjustments = GetOrAddOverride<ColorAdjustments>(profile);
        SetOverride(colorAdjustments.postExposure, 0f);
        SetOverride(colorAdjustments.contrast, 0f);
        SetOverride(colorAdjustments.colorFilter, new Color(1f, 0.98f, 0.94f, 1f));
        SetOverride(colorAdjustments.saturation, -2f);

        // Keep sky/reflection probes low, but not so low that unlit geometry becomes unreadable.
        IndirectLightingController indirectLighting = GetOrAddOverride<IndirectLightingController>(profile);
        SetOverride(indirectLighting.indirectDiffuseLightingMultiplier, 0.25f);
        SetOverride(indirectLighting.reflectionLightingMultiplier, 0.20f);
        SetOverride(indirectLighting.reflectionProbeIntensityMultiplier, 0.20f);

        foreach (VolumeComponent component in profile.components)
        {
            if (component != null)
                EditorUtility.SetDirty(component);
        }

        EditorUtility.SetDirty(profile);
    }

    private static bool NightProfileNeedsRepair(VolumeProfile profile)
    {
        if (profile == null || profile.components == null)
            return true;

        foreach (VolumeComponent component in profile.components)
        {
            if (component == null)
                return true;

            if (!EditorUtility.IsPersistent(component))
                return true;
        }

        return !HasProfileOverride<VisualEnvironment>(profile) ||
               !HasProfileOverride<GradientSky>(profile) ||
               !HasProfileOverride<Exposure>(profile) ||
               !HasProfileOverride<Fog>(profile) ||
               !HasProfileOverride<Tonemapping>(profile) ||
               !HasProfileOverride<ColorAdjustments>(profile) ||
               !HasProfileOverride<IndirectLightingController>(profile);
    }

    private static bool HasProfileOverride<T>(VolumeProfile profile) where T : VolumeComponent
    {
        if (profile == null || profile.components == null)
            return false;

        foreach (VolumeComponent component in profile.components)
        {
            if (component is T)
                return true;
        }

        return false;
    }

    private static void RemoveMissingProfileComponents(VolumeProfile profile)
    {
        if (profile == null)
            return;

        if (profile.components == null)
        {
            profile.components = new List<VolumeComponent>();
            EditorUtility.SetDirty(profile);
            return;
        }

        bool removedMissingComponent = false;
        for (int i = profile.components.Count - 1; i >= 0; i--)
        {
            if (profile.components[i] == null)
            {
                profile.components.RemoveAt(i);
                removedMissingComponent = true;
            }
        }

        // A broken VolumeProfile can keep null entries as fileID: 0. Remove them so new HDRP overrides serialize correctly.
        if (removedMissingComponent)
            EditorUtility.SetDirty(profile);
    }

    private static T GetOrAddOverride<T>(VolumeProfile profile) where T : VolumeComponent
    {
        RemoveMissingProfileComponents(profile);

        foreach (VolumeComponent existingComponent in profile.components)
        {
            if (existingComponent is T existingTypedComponent)
            {
                existingTypedComponent.active = true;
                EnsureComponentIsSavedInProfile(profile, existingTypedComponent);
                EditorUtility.SetDirty(existingTypedComponent);
                return existingTypedComponent;
            }
        }

        // VolumeProfile.Add<T>() creates the component in memory only. The factory also adds it as a sub-asset,
        // which prevents the profile from saving missing fileID: 0 component references after a reload.
        T component = VolumeProfileFactory.CreateVolumeComponent<T>(profile, false, false);
        component.active = true;
        EditorUtility.SetDirty(component);
        EditorUtility.SetDirty(profile);
        return component;
    }

    private static void EnsureComponentIsSavedInProfile(VolumeProfile profile, VolumeComponent component)
    {
        if (profile == null || component == null)
            return;

        string profilePath = AssetDatabase.GetAssetPath(profile);
        if (string.IsNullOrEmpty(profilePath))
            return;

        if (EditorUtility.IsPersistent(component))
            return;

        component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
        AssetDatabase.AddObjectToAsset(component, profile);
        EditorUtility.SetDirty(component);
        EditorUtility.SetDirty(profile);
    }

    private static void SetOverride<T>(VolumeParameter<T> parameter, T value)
    {
        if (parameter == null)
            return;

        parameter.overrideState = true;
        parameter.value = value;
    }

    private static Volume GetOrCreateNightVolume(Scene scene)
    {
        GameObject volumeObject = FindRootOrChildByName(scene, NightVolumeName);
        if (volumeObject == null)
        {
            volumeObject = new GameObject(NightVolumeName);
            Undo.RegisterCreatedObjectUndo(volumeObject, "Create Night Global Volume");
            SceneManager.MoveGameObjectToScene(volumeObject, scene);
        }

        Volume volume = volumeObject.GetComponent<Volume>();
        if (volume == null)
            volume = Undo.AddComponent<Volume>(volumeObject);

        return volume;
    }

    private static void RemoveMissingScriptsFromNightVolume(GameObject volumeObject)
    {
        if (volumeObject == null)
            return;

        // The old night mode attached a runtime bootstrap to this object. After removing that script, clean any stale component.
        int removedCount = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(volumeObject);
        if (removedCount <= 0)
            return;

        EditorUtility.SetDirty(volumeObject);
        Debug.Log($"Removed {removedCount} missing script component(s) from {NightVolumeName}.");
    }

    private static GameObject FindRootOrChildByName(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == objectName)
                return root;

            Transform match = FindChildByName(root.transform, objectName);
            if (match != null)
                return match.gameObject;
        }

        return null;
    }

    private static Transform FindChildByName(Transform parent, string objectName)
    {
        if (parent == null)
            return null;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == objectName)
                return child;

            Transform nested = FindChildByName(child, objectName);
            if (nested != null)
                return nested;
        }

        return null;
    }

    private static List<string> DisableDirectionalLights(Scene scene)
    {
        List<string> changed = new List<string>();
        foreach (Light light in FindSceneObjects<Light>(scene))
        {
            if (light == null || light.type != LightType.Directional)
                continue;

            Undo.RecordObject(light, "Disable Directional Light For Night Mode");
            float oldIntensity = light.intensity;
            bool oldEnabled = light.enabled;
            light.intensity = Mathf.Min(light.intensity, 0.01f);
            light.enabled = false;
            EditorUtility.SetDirty(light);

            string hdrpReport = DisableHDRPDirectionalLightData(light, light.intensity);
            changed.Add($"{GetHierarchyPath(light.transform)} | enabled {oldEnabled} -> {light.enabled}, intensity {oldIntensity} -> {light.intensity}{hdrpReport}");
        }

        return changed;
    }

    private static string DisableHDRPDirectionalLightData(Light light, float serializedIntensityTarget)
    {
        if (light == null)
            return string.Empty;

        HDAdditionalLightData hdLight = light.GetComponent<HDAdditionalLightData>();
        if (hdLight == null)
            return ", HDRP data none";

        Undo.RecordObject(hdLight, "Disable HDRP Directional Light For Night Mode");
        float oldLightDimmer = hdLight.lightDimmer;
        float oldVolumetricDimmer = hdLight.volumetricDimmer;

        // HDRP multiplies the Light component by these dimmers. Keep the component, but make it contribute no light.
        hdLight.SetLightDimmer(0f, 0f);
        string serializedReport = SetSerializedHdLightIntensity(hdLight, serializedIntensityTarget, true);

        EditorUtility.SetDirty(hdLight);
        return $", HDRP dimmer {oldLightDimmer} -> {hdLight.lightDimmer}, volumetric {oldVolumetricDimmer} -> {hdLight.volumetricDimmer}{serializedReport}";
    }

    private static string SetSerializedHdLightIntensity(HDAdditionalLightData hdLight, float targetIntensity, bool onlyDim)
    {
        if (hdLight == null)
            return string.Empty;

        SerializedObject serializedHdLight = new SerializedObject(hdLight);
        SerializedProperty intensityProperty = serializedHdLight.FindProperty("m_Intensity");
        if (intensityProperty == null)
            return string.Empty;

        float oldIntensity = intensityProperty.floatValue;
        float newIntensity = onlyDim ? Mathf.Min(oldIntensity, targetIntensity) : targetIntensity;
        intensityProperty.floatValue = newIntensity;
        serializedHdLight.ApplyModifiedProperties();

        return $", serializedIntensity {oldIntensity} -> {newIntensity}";
    }

    private static string BuildSceneLightingReport(Scene scene, string title)
    {
        StringBuilder builder = new StringBuilder();
        builder.AppendLine($"=== {title}: {scene.path} ===");

        AppendLights(builder, scene);
        AppendReflectionProbes(builder, scene);
        AppendLightProbeGroups(builder, scene);
        AppendVolumes(builder, scene);
        AppendStaticLightingSkies(builder, scene);
        AppendEmissiveRenderers(builder, scene);
        AppendCameras(builder, scene);

        builder.AppendLine($"LightmapSettings.lightmaps count: {LightmapSettings.lightmaps?.Length ?? 0}");
        builder.AppendLine();
        return builder.ToString();
    }

    private static void AppendLights(StringBuilder builder, Scene scene)
    {
        Light[] lights = FindSceneObjects<Light>(scene);
        builder.AppendLine($"Lights ({lights.Length}):");
        if (lights.Length == 0)
        {
            builder.AppendLine("  - none");
            return;
        }

        foreach (Light light in lights)
        {
            if (light == null)
                continue;

            builder.AppendLine($"  - {GetHierarchyPath(light.transform)} | type={light.type}, enabled={light.enabled}, intensity={light.intensity}, bakeType={light.lightmapBakeType}, shadows={light.shadows}");
        }
    }

    private static void AppendReflectionProbes(StringBuilder builder, Scene scene)
    {
        ReflectionProbe[] probes = FindSceneObjects<ReflectionProbe>(scene);
        builder.AppendLine($"Reflection Probes ({probes.Length}):");
        if (probes.Length == 0)
        {
            builder.AppendLine("  - none");
            return;
        }

        foreach (ReflectionProbe probe in probes)
        {
            if (probe == null)
                continue;

            builder.AppendLine($"  - {GetHierarchyPath(probe.transform)} | enabled={probe.enabled}, mode={probe.mode}, intensity={probe.intensity}, refresh={probe.refreshMode}");
        }
    }

    private static void AppendLightProbeGroups(StringBuilder builder, Scene scene)
    {
        LightProbeGroup[] groups = FindSceneObjects<LightProbeGroup>(scene);
        builder.AppendLine($"Light Probe Groups ({groups.Length}):");
        if (groups.Length == 0)
        {
            builder.AppendLine("  - none");
            return;
        }

        foreach (LightProbeGroup group in groups)
        {
            if (group == null)
                continue;

            int probeCount = group.probePositions?.Length ?? 0;
            builder.AppendLine($"  - {GetHierarchyPath(group.transform)} | enabled={group.enabled}, probes={probeCount}");
        }
    }

    private static void AppendVolumes(StringBuilder builder, Scene scene)
    {
        Volume[] volumes = FindSceneObjects<Volume>(scene);
        builder.AppendLine($"Volumes ({volumes.Length}):");
        if (volumes.Length == 0)
        {
            builder.AppendLine("  - none");
            return;
        }

        foreach (Volume volume in volumes)
        {
            if (volume == null)
                continue;

            VolumeProfile profile = volume.sharedProfile;
            string profilePath = profile != null ? AssetDatabase.GetAssetPath(profile) : "none";
            builder.AppendLine($"  - {GetHierarchyPath(volume.transform)} | global={volume.isGlobal}, priority={volume.priority}, weight={volume.weight}, profile={profilePath}");

            if (profile == null)
                continue;

            foreach (VolumeComponent component in profile.components)
            {
                if (component != null)
                    builder.AppendLine($"      override={component.GetType().Name}, active={component.active}");
            }
        }
    }

    private static void AppendStaticLightingSkies(StringBuilder builder, Scene scene)
    {
        StaticLightingSky[] skies = FindSceneObjects<StaticLightingSky>(scene);
        builder.AppendLine($"Static Lighting Sky components ({skies.Length}):");
        if (skies.Length == 0)
        {
            builder.AppendLine("  - none");
            return;
        }

        foreach (StaticLightingSky sky in skies)
        {
            if (sky == null)
                continue;

            string profilePath = sky.profile != null ? AssetDatabase.GetAssetPath(sky.profile) : "none";
            builder.AppendLine($"  - {GetHierarchyPath(sky.transform)} | profile={profilePath}, skyID={sky.staticLightingSkyUniqueID}, cloudsID={sky.staticLightingCloudsUniqueID}");
        }
    }

    private static void AppendEmissiveRenderers(StringBuilder builder, Scene scene)
    {
        List<string> emissiveRenderers = new List<string>();
        foreach (Renderer renderer in FindSceneObjects<Renderer>(scene))
        {
            if (renderer == null)
                continue;

            List<string> emissiveMaterials = new List<string>();
            Material[] materials = renderer.sharedMaterials;
            foreach (Material material in materials)
            {
                if (IsMaterialEmissive(material, out string reason))
                    emissiveMaterials.Add($"{material.name} ({reason})");
            }

            if (emissiveMaterials.Count > 0)
                emissiveRenderers.Add($"{GetHierarchyPath(renderer.transform)} | {string.Join(", ", emissiveMaterials)}");
        }

        builder.AppendLine($"Emissive Renderers ({emissiveRenderers.Count}):");
        if (emissiveRenderers.Count == 0)
        {
            builder.AppendLine("  - none detected");
            return;
        }

        foreach (string entry in emissiveRenderers)
            builder.AppendLine($"  - {entry}");
    }

    private static void AppendCameras(StringBuilder builder, Scene scene)
    {
        Camera[] cameras = FindSceneObjects<Camera>(scene);
        builder.AppendLine($"Cameras ({cameras.Length}):");
        if (cameras.Length == 0)
        {
            builder.AppendLine("  - none");
            return;
        }

        foreach (Camera camera in cameras)
        {
            if (camera == null)
                continue;

            builder.AppendLine($"  - {GetHierarchyPath(camera.transform)} | enabled={camera.enabled}, clearFlags={camera.clearFlags}, background={camera.backgroundColor}, physical={camera.usePhysicalProperties}");

            HDAdditionalCameraData hdCamera = camera.GetComponent<HDAdditionalCameraData>();
            if (hdCamera != null)
            {
                string exposureTarget = hdCamera.exposureTarget != null ? hdCamera.exposureTarget.name : "none";
                builder.AppendLine($"      HDAdditionalCameraData: clearColorMode={hdCamera.clearColorMode}, volumeLayerMask={hdCamera.volumeLayerMask.value}, exposureTarget={exposureTarget}, customFrameSettings={hdCamera.customRenderingSettings}");
            }

            Volume cameraVolume = camera.GetComponent<Volume>();
            if (cameraVolume != null)
                builder.AppendLine($"      Camera has local Volume: global={cameraVolume.isGlobal}, priority={cameraVolume.priority}, weight={cameraVolume.weight}");

            foreach (Component component in camera.GetComponents<Component>())
            {
                if (component == null)
                    continue;

                string typeName = component.GetType().Name;
                if (typeName.IndexOf("PostProcess", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typeName.IndexOf("Exposure", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    builder.AppendLine($"      Related component: {typeName}");
                }
            }
        }
    }

    private static T[] FindSceneObjects<T>(Scene scene) where T : UnityEngine.Object
    {
        List<T> result = new List<T>();
        T[] allObjects = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (T item in allObjects)
        {
            if (item == null)
                continue;

            GameObject gameObject = GetGameObject(item);
            if (gameObject != null && gameObject.scene == scene)
                result.Add(item);
        }

        return result.ToArray();
    }

    private static GameObject GetGameObject(UnityEngine.Object item)
    {
        if (item is Component component)
            return component.gameObject;

        if (item is GameObject gameObject)
            return gameObject;

        return null;
    }

    private static bool IsMaterialEmissive(Material material, out string reason)
    {
        reason = string.Empty;
        if (material == null)
            return false;

        if (material.IsKeywordEnabled("_EMISSION"))
        {
            reason = "_EMISSION keyword";
            return true;
        }

        MaterialGlobalIlluminationFlags emissiveFlags =
            MaterialGlobalIlluminationFlags.RealtimeEmissive |
            MaterialGlobalIlluminationFlags.BakedEmissive;

        if ((material.globalIlluminationFlags & emissiveFlags) != 0 &&
            (material.globalIlluminationFlags & MaterialGlobalIlluminationFlags.EmissiveIsBlack) == 0)
        {
            reason = $"GI flags {material.globalIlluminationFlags}";
            return true;
        }

        if (TryGetBrightColor(material, "_EmissionColor", out Color emissionColor))
        {
            reason = $"_EmissionColor {emissionColor.maxColorComponent:0.###}";
            return true;
        }

        if (TryGetBrightColor(material, "_EmissiveColor", out Color emissiveColor))
        {
            reason = $"_EmissiveColor {emissiveColor.maxColorComponent:0.###}";
            return true;
        }

        if (material.HasProperty("_EmissiveColorMap") && material.GetTexture("_EmissiveColorMap") != null)
        {
            reason = "_EmissiveColorMap";
            return true;
        }

        return false;
    }

    private static bool TryGetBrightColor(Material material, string propertyName, out Color color)
    {
        color = Color.black;
        if (material == null || !material.HasProperty(propertyName))
            return false;

        try
        {
            color = material.GetColor(propertyName);
            return color.maxColorComponent > 0.01f;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static string GetHierarchyPath(Transform transform)
    {
        if (transform == null)
            return "<missing transform>";

        List<string> names = new List<string>();
        Transform current = transform;
        while (current != null)
        {
            names.Add(current.name);
            current = current.parent;
        }

        names.Reverse();
        return string.Join("/", names);
    }
}
#endif
