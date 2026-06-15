#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class LightingDebugReporter
{
    private const string ReportPath = "Assets/lighting_debug_report.txt";

    public static void WriteLightingDebugReport()
    {
        string[] scenePaths =
        {
            "Assets/FpsHorrorKit/Scenes/MainScene.unity",
            "Assets/OutdoorsScene.unity"
        };

        StringBuilder report = new StringBuilder();
        report.AppendLine("LIGHTING DEBUG REPORT");
        report.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        report.AppendLine();
        AppendBuildSettings(report);

        foreach (string scenePath in scenePaths)
        {
            if (!File.Exists(scenePath))
            {
                report.AppendLine($"Scene missing: {scenePath}");
                continue;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            report.AppendLine();
            report.AppendLine($"=== SCENE: {scene.path} ===");
            AppendVolumes(report, scene);
            AppendLights(report, scene);
            AppendCyanMaterials(report, scene);
        }

        File.WriteAllText(ReportPath, report.ToString());
        AssetDatabase.ImportAsset(ReportPath, ImportAssetOptions.ForceUpdate);
        Debug.Log($"Lighting debug report written: {ReportPath}");
    }

    private static void AppendBuildSettings(StringBuilder report)
    {
        report.AppendLine("BUILD SETTINGS SCENES:");
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        for (int i = 0; i < scenes.Length; i++)
            report.AppendLine($"  [{i}] enabled={scenes[i].enabled} path={scenes[i].path}");
    }

    private static void AppendVolumes(StringBuilder report, Scene scene)
    {
        Volume[] volumes = FindSceneObjects<Volume>(scene);
        report.AppendLine($"VOLUMES ({volumes.Length}):");
        foreach (Volume volume in volumes)
        {
            string profilePath = volume.sharedProfile != null ? AssetDatabase.GetAssetPath(volume.sharedProfile) : "<none>";
            report.AppendLine($"  - {PathOf(volume.transform)} | global={volume.isGlobal} priority={volume.priority} weight={volume.weight} profile={profilePath}");

            if (volume.sharedProfile == null)
                continue;

            foreach (VolumeComponent component in volume.sharedProfile.components)
            {
                if (component == null)
                {
                    report.AppendLine("      component=<missing>");
                    continue;
                }

                report.AppendLine($"      component={component.GetType().Name} active={component.active}");
                AppendSerializedVolumeFields(report, component);
            }
        }
    }

    private static void AppendSerializedVolumeFields(StringBuilder report, VolumeComponent component)
    {
        string[] fieldNames =
        {
            "skyType", "cloudType", "skyAmbientMode",
            "mode", "fixedExposure", "compensation", "limitMin", "limitMax",
            "enabled", "color", "tint", "meanFreePath", "globalLightProbeDimmer",
            "postExposure", "contrast", "colorFilter", "saturation",
            "multiplier", "top", "middle", "bottom",
            "indirectDiffuseLightingMultiplier", "reflectionLightingMultiplier", "reflectionProbeIntensityMultiplier"
        };

        SerializedObject serializedObject = new SerializedObject(component);
        foreach (string fieldName in fieldNames)
        {
            SerializedProperty property = serializedObject.FindProperty(fieldName);
            SerializedProperty valueProperty = property?.FindPropertyRelative("m_Value");
            if (valueProperty == null)
                continue;

            report.AppendLine($"        {fieldName}={SerializedValue(valueProperty)}");
        }
    }

    private static void AppendLights(StringBuilder report, Scene scene)
    {
        Light[] lights = FindSceneObjects<Light>(scene);
        report.AppendLine($"LIGHTS ({lights.Length}):");
        int cyanCount = 0;

        foreach (Light light in lights)
        {
            bool cyan = IsCyanLike(light.color);
            if (cyan)
                cyanCount++;

            string switchOwner = FindSwitchOwner(light.transform);
            report.AppendLine($"  - {PathOf(light.transform)} | type={light.type} enabled={light.enabled} intensity={light.intensity} range={light.range} color={ColorString(light.color)} cyanLike={cyan} switch={switchOwner}");
        }

        report.AppendLine($"CYAN-LIKE LIGHTS: {cyanCount}");
    }

    private static void AppendCyanMaterials(StringBuilder report, Scene scene)
    {
        Renderer[] renderers = FindSceneObjects<Renderer>(scene);
        Dictionary<string, string> cyanMaterials = new Dictionary<string, string>();
        int rendererMaterialSlots = 0;

        foreach (Renderer renderer in renderers)
        {
            Material[] materials = renderer.sharedMaterials;
            foreach (Material material in materials)
            {
                if (material == null)
                    continue;

                rendererMaterialSlots++;
                Color baseColor = GetMaterialColor(material, "_BaseColor", "_Color");
                Color emissionColor = GetMaterialColor(material, "_EmissiveColor", "_EmissionColor");
                bool emissionKeyword = material.IsKeywordEnabled("_EMISSION") || material.IsKeywordEnabled("_EMISSIVE_COLOR_MAP");
                bool cyan = IsCyanLike(baseColor) || IsCyanLike(emissionColor);

                if (!cyan)
                    continue;

                string materialPath = AssetDatabase.GetAssetPath(material);
                string key = string.IsNullOrEmpty(materialPath) ? material.name : materialPath;
                if (!cyanMaterials.ContainsKey(key))
                {
                    cyanMaterials.Add(key, $"shader={material.shader?.name ?? "<missing>"} base={ColorString(baseColor)} emission={ColorString(emissionColor)} emissionKeyword={emissionKeyword} firstRenderer={PathOf(renderer.transform)}");
                }
            }
        }

        report.AppendLine($"RENDERER MATERIAL SLOTS: {rendererMaterialSlots}");
        report.AppendLine($"CYAN-LIKE MATERIALS ({cyanMaterials.Count}):");
        foreach (KeyValuePair<string, string> entry in cyanMaterials)
            report.AppendLine($"  - {entry.Key} | {entry.Value}");
    }

    private static T[] FindSceneObjects<T>(Scene scene) where T : UnityEngine.Object
    {
        List<T> result = new List<T>();
        foreach (T item in UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (item == null)
                continue;

            GameObject gameObject = item is Component component ? component.gameObject : item as GameObject;
            if (gameObject != null && gameObject.scene == scene)
                result.Add(item);
        }

        return result.ToArray();
    }

    private static string FindSwitchOwner(Transform lightTransform)
    {
        Transform current = lightTransform;
        while (current != null)
        {
            if (current.GetComponent<FpsHorrorKit.FloorLightSwitch>() != null)
                return PathOf(current);

            current = current.parent;
        }

        return "<none>";
    }

    private static Color GetMaterialColor(Material material, params string[] names)
    {
        foreach (string name in names)
        {
            if (!material.HasProperty(name))
                continue;

            try
            {
                return material.GetColor(name);
            }
            catch (Exception)
            {
                return Color.black;
            }
        }

        return Color.black;
    }

    private static bool IsCyanLike(Color color)
    {
        return color.r < 0.35f && color.g > 0.45f && color.b > 0.45f;
    }

    private static string ColorString(Color color)
    {
        return $"({color.r:0.###},{color.g:0.###},{color.b:0.###},{color.a:0.###})";
    }

    private static string SerializedValue(SerializedProperty property)
    {
        switch (property.propertyType)
        {
            case SerializedPropertyType.Boolean:
                return property.boolValue.ToString();
            case SerializedPropertyType.Integer:
            case SerializedPropertyType.Enum:
                return property.intValue.ToString();
            case SerializedPropertyType.Float:
                return property.floatValue.ToString("0.###");
            case SerializedPropertyType.Color:
                return ColorString(property.colorValue);
            case SerializedPropertyType.Vector2:
                return property.vector2Value.ToString();
            case SerializedPropertyType.Vector3:
                return property.vector3Value.ToString();
            default:
                return property.ToString();
        }
    }

    private static string PathOf(Transform transform)
    {
        if (transform == null)
            return "<missing>";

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
