using UnityEditor;
using UnityEngine;
using FpsHorrorKit;
using System.IO;
using System.Collections;

[InitializeOnLoad]
public static class RuntimeAutoTester
{
    private const string OutputPath = @"C:\Users\Hakit\My project (1)\test_output.txt";
    private static int frameCount = 0;

    static RuntimeAutoTester()
    {
        // Bind to update loop to run logic
        EditorApplication.update += Update;
    }

    private static void Update()
    {
        // Avoid running if we already wrote the output and exited
        if (File.Exists(OutputPath) && !EditorApplication.isPlaying)
        {
            return;
        }

        // 1. If not playing, start play mode
        if (!EditorApplication.isPlaying)
        {
            // Clear old output
            if (File.Exists(OutputPath))
            {
                File.Delete(OutputPath);
            }
            
            Debug.Log("[RuntimeAutoTester] Starting Play Mode for automated diagnostics...");
            EditorApplication.isPlaying = true;
            return;
        }

        // 2. We are in Play Mode: wait a few frames for Start() to execute
        frameCount++;
        if (frameCount == 60) // Around 1 second in playmode
        {
            RunDiagnosticsFlow();
        }
    }

    private static void RunDiagnosticsFlow()
    {
        using (StreamWriter writer = new StreamWriter(OutputPath, false))
        {
            writer.WriteLine("=== RUNTIME DIAGNOSTICS TEST START ===");

            HousePowerManager manager = HousePowerManager.Instance;
            if (manager == null)
            {
                writer.WriteLine("ERROR: HousePowerManager.Instance is null!");
                writer.WriteLine("=== TEST END ===");
                return;
            }

            // Get registered switches via reflection since the field is private
            var field = typeof(HousePowerManager).GetField("registeredSwitches", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var registeredList = (System.Collections.Generic.List<FloorLightSwitch>)field.GetValue(manager);

            writer.WriteLine($"[1] Initial State:");
            writer.WriteLine($"firstFloorPower: {manager.FirstFloorPower}");
            writer.WriteLine($"Registered switches count: {registeredList.Count}");
            
            foreach (var sw in registeredList)
            {
                writer.WriteLine($"- Switch '{sw.name}' | ResolvedFloor: {sw.ResolvedFloor} | IsOn: {sw.IsOn} | Lights count: {sw.ControlledLights.Count}");
            }

            // Find breaker switch in scene
            BasementBreakerSwitch breaker = Object.FindAnyObjectByType<BasementBreakerSwitch>();
            if (breaker == null)
            {
                writer.WriteLine("ERROR: BasementBreakerSwitch not found in scene!");
            }
            else
            {
                writer.WriteLine($"[2] Flipping breaker ON...");
                writer.WriteLine($"Breaker name: {breaker.name} | controlledFloor: {typeof(BasementBreakerSwitch).GetField("controlledFloor", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(breaker)}");
                
                // Toggle breaker ON
                breaker.Interact();

                writer.WriteLine($"[3] State After Breaker ON:");
                writer.WriteLine($"firstFloorPower: {manager.FirstFloorPower}");
                
                foreach (var sw in registeredList)
                {
                    writer.WriteLine($"- Switch '{sw.name}' | ResolvedFloor: {sw.ResolvedFloor} | IsOn: {sw.IsOn} | Lights count: {sw.ControlledLights.Count}");
                    
                    // Also check if any controlled lights are enabled
                    foreach (var light in sw.ControlledLights)
                    {
                        if (light != null)
                        {
                            writer.WriteLine($"   * Light '{light.name}' (parent: {light.transform.parent?.name}) enabled: {light.enabled} (activeSelf: {light.gameObject.activeSelf})");
                        }
                    }
                }
            }

            writer.WriteLine("=== RUNTIME DIAGNOSTICS TEST END ===");
        }

        Debug.Log("[RuntimeAutoTester] Diagnostics finished. Exiting Play Mode...");
        EditorApplication.isPlaying = false;
    }

    public static void RunEditModeTest()
    {
        string outputPath = @"C:\Users\Hakit\My project (1)\test_output.txt";
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/FpsHorrorKit/Scenes/MainScene.unity");
        
        using (StreamWriter writer = new StreamWriter(outputPath, false))
        {
            writer.WriteLine("=== EDIT MODE DIAGNOSTICS TEST START ===");
            
            HousePowerManager manager = Object.FindAnyObjectByType<HousePowerManager>();
            if (manager == null)
            {
                writer.WriteLine("ERROR: HousePowerManager not found in scene!");
                writer.WriteLine("=== TEST END ===");
                return;
            }

            // We need to manually trigger registration in Edit Mode since Awake/Start haven't run
            var registeredListField = typeof(HousePowerManager).GetField("registeredSwitches", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var registeredList = (System.Collections.Generic.List<FloorLightSwitch>)registeredListField.GetValue(manager);
            registeredList.Clear();

            FloorLightSwitch[] switches = Object.FindObjectsByType<FloorLightSwitch>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var sw in switches)
            {
                var resolveRefsMethod = typeof(FloorLightSwitch).GetMethod("ResolveReferences", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                resolveRefsMethod.Invoke(sw, null);
                
                var resolvedFloorField = typeof(FloorLightSwitch).GetField("resolvedFloor", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                
                var resolveFloorMethod = typeof(FloorLightSwitch).GetMethod("ResolveAssignedFloor", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var resolvedFloorVal = resolveFloorMethod.Invoke(sw, null);
                resolvedFloorField.SetValue(sw, resolvedFloorVal);
                
                manager.RegisterSwitch(sw);
            }

            // Also call ApplyInitialStateFromManager on all switches to simulate startup initialization
            foreach (var sw in registeredList)
            {
                sw.ApplyInitialStateFromManager();
                if (sw.ResolvedFloor == HouseFloor.FirstFloor)
                {
                    // Manually force them to ON initially to test the reset logic
                    sw.SetSwitchState(true, false);
                }
            }

            writer.WriteLine($"[1] Initial State (After Scene Load & Init Simulation):");
            writer.WriteLine($"firstFloorPower: {manager.FirstFloorPower}");
            writer.WriteLine($"Registered switches count: {registeredList.Count}");
            
            foreach (var sw in registeredList)
            {
                writer.WriteLine($"- Switch '{sw.name}' | ResolvedFloor: {sw.ResolvedFloor} | IsOn: {sw.IsOn} | Lights count: {sw.ControlledLights.Count}");
                foreach (var light in sw.ControlledLights)
                {
                    if (light != null)
                    {
                        writer.WriteLine($"   * Light '{light.name}' enabled: {light.enabled} (activeSelf: {light.gameObject.activeSelf})");
                    }
                }
            }

            // Find breaker switch in scene
            BasementBreakerSwitch breaker = Object.FindAnyObjectByType<BasementBreakerSwitch>();
            if (breaker == null)
            {
                writer.WriteLine("ERROR: BasementBreakerSwitch not found in scene!");
            }
            else
            {
                writer.WriteLine($"[2] Flipping breaker ON...");
                
                // Simulate breaker interaction
                breaker.Interact();

                writer.WriteLine($"[3] State After Breaker ON:");
                writer.WriteLine($"firstFloorPower: {manager.FirstFloorPower}");
                
                foreach (var sw in registeredList)
                {
                    if (sw.ResolvedFloor == HouseFloor.FirstFloor)
                    {
                        writer.WriteLine($"- Switch '{sw.name}' | ResolvedFloor: {sw.ResolvedFloor} | IsOn: {sw.IsOn} | Lights count: {sw.ControlledLights.Count}");
                        foreach (var light in sw.ControlledLights)
                        {
                            if (light != null)
                            {
                                writer.WriteLine($"   * Light '{light.name}' enabled: {light.enabled} (activeSelf: {light.gameObject.activeSelf})");
                            }
                        }
                    }
                }
            }

            writer.WriteLine("=== EDIT MODE DIAGNOSTICS TEST END ===");
        }
        
        Debug.Log("[RuntimeAutoTester] Edit Mode Diagnostics finished.");
    }
}
