#if UNITY_EDITOR
namespace FpsHorrorKit.EditorTools
{
    using System.Text;
    using FpsHorrorKit;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.SceneManagement;

    public static class HousePowerSceneSetup
    {
        private const string ManagerName = "HOUSE_POWER_MANAGER";

        [MenuItem("Tools/Horror Kit/Rebuild House Power System")]
        public static void RebuildHousePowerSystem()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("House Power setup is an edit-mode tool. Exit Play Mode before rebuilding.");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError("House Power setup failed: no valid active scene is loaded.");
                return;
            }

            HousePowerManager manager = GetOrCreateManager(scene);
            StringBuilder report = new StringBuilder();
            report.AppendLine($"House Power setup rebuilt for scene: {scene.path}");
            report.AppendLine();

            int groundCount = 0;
            int firstCount = 0;
            int basementCount = 0;

            foreach (FloorLightSwitch lightSwitch in Object.FindObjectsByType<FloorLightSwitch>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (lightSwitch == null || lightSwitch.gameObject.scene != scene)
                    continue;

                HouseFloor floor = ResolveFloorFromControlledLights(lightSwitch);
                Undo.RecordObject(lightSwitch, "Configure Floor Light Switch");
                lightSwitch.ConfigureForFloor(manager, floor, true);
                lightSwitch.ApplyInitialStateFromManager();
                EditorUtility.SetDirty(lightSwitch);

                switch (floor)
                {
                    case HouseFloor.FirstFloor:
                        firstCount++;
                        break;
                    case HouseFloor.Basement:
                        basementCount++;
                        break;
                    default:
                        groundCount++;
                        break;
                }

                report.AppendLine($"Switch: {GetHierarchyPath(lightSwitch.transform)} -> {floor}");
            }

            int breakerCount = 0;
            foreach (BasementBreakerSwitch breaker in Object.FindObjectsByType<BasementBreakerSwitch>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (breaker == null || breaker.gameObject.scene != scene)
                    continue;

                Undo.RecordObject(breaker, "Configure Basement Breaker");
                breaker.Configure(manager, HouseFloor.FirstFloor, false);
                EditorUtility.SetDirty(breaker);
                breakerCount++;
                report.AppendLine($"Breaker: {GetHierarchyPath(breaker.transform)} -> controls FirstFloor, starts OFF");
            }

            Undo.RecordObject(manager, "Apply House Power Initial State");
            manager.ApplyInitialSceneState();
            EditorUtility.SetDirty(manager);

            // Setup the Objective/Quest System automatically as part of the rebuild
            SetupQuestSystem(scene, report);


            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();

            report.AppendLine();
            report.AppendLine($"Configured switches: Ground={groundCount}, First={firstCount}, Basement={basementCount}, Breakers={breakerCount}");
            report.AppendLine("Initial state: Ground power ON, Ground switches ON, First power OFF, First switches OFF, Breaker OFF.");
            Debug.Log(report.ToString());
        }

        private static HousePowerManager GetOrCreateManager(Scene scene)
        {
            foreach (HousePowerManager existing in Object.FindObjectsByType<HousePowerManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existing != null && existing.gameObject.scene == scene)
                    return existing;
            }

            GameObject managerObject = new GameObject(ManagerName);
            Undo.RegisterCreatedObjectUndo(managerObject, "Create House Power Manager");
            SceneManager.MoveGameObjectToScene(managerObject, scene);
            return Undo.AddComponent<HousePowerManager>(managerObject);
        }

        private static HouseFloor ResolveFloorFromControlledLights(FloorLightSwitch lightSwitch)
        {
            if (lightSwitch == null)
                return HouseFloor.GroundFloor;

            string controlledPathText = GetHierarchyPath(lightSwitch.transform).ToLowerInvariant();

            if (lightSwitch.ControlledLights != null)
            {
                foreach (Light light in lightSwitch.ControlledLights)
                {
                    if (light != null)
                        controlledPathText += "\n" + GetHierarchyPath(light.transform).ToLowerInvariant();
                }
            }

            if (lightSwitch._light != null)
            {
                controlledPathText += "\n" + GetHierarchyPath(lightSwitch._light.transform).ToLowerInvariant();
                foreach (Light light in lightSwitch._light.GetComponentsInChildren<Light>(true))
                {
                    if (light != null)
                        controlledPathText += "\n" + GetHierarchyPath(light.transform).ToLowerInvariant();
                }
            }

            // Prefer the controlled light group over the switch name. The power-box toggles are named
            // Toggle_Switch_1/2_* but several of them control different floors.
            if (ContainsAny(controlledPathText, "bodrum", "basement", "lights_2_g", "lights_2_h"))
                return HouseFloor.Basement;

            if (ContainsAny(controlledPathText, "corridor_2", "room_5", "room_6", "room_7", "room_8",
                    "lights_1_e", "lights_1_f", "lights_1_g", "lights_1_h"))
                return HouseFloor.FirstFloor;

            if (ContainsAny(controlledPathText, "corridor_1", "kitchen", "toilet", "killer", "stairs_1",
                    "room_1", "room_2", "room_3", "room_4", "lights_1_a", "lights_1_b", "lights_1_c",
                    "lights_1_d", "lights_2_a", "lights_2_c", "lights_2_d", "lights_2_e", "lights_2_f"))
                return HouseFloor.GroundFloor;

            return FloorLightSwitch.GuessFloorFromHierarchy(lightSwitch.transform);
        }

        private static bool ContainsAny(string value, params string[] needles)
        {
            if (string.IsNullOrEmpty(value))
                return false;

            foreach (string needle in needles)
            {
                if (!string.IsNullOrEmpty(needle) && value.Contains(needle))
                    return true;
            }

            return false;
        }

        private static string GetHierarchyPath(Transform transform)
        {
            if (transform == null)
                return "<missing transform>";

            string path = transform.name;
            Transform current = transform.parent;
            while (current != null)
            {
                path = current.name + "/" + path;
                current = current.parent;
            }

            return path;
        }
        public static void SetupQuestSystem(Scene scene, StringBuilder report)
        {
            report.AppendLine();
            report.AppendLine("=== QUEST & OBJECTIVE SYSTEM SETUP ===");

            // 1. Setup/Update prefab rust_key to have RustKeyItem
            string prefabPath = "Assets/Rust Key/Prefabs/rust_key.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab != null)
            {
                bool prefabDirty = false;
                if (prefab.GetComponent<RustKeyItem>() == null)
                {
                    prefab.AddComponent<RustKeyItem>();
                    prefabDirty = true;
                    report.AppendLine("- Added RustKeyItem to rust_key prefab.");
                }

                MeshCollider col = prefab.GetComponent<MeshCollider>();
                if (col != null && (!col.isTrigger || !col.convex))
                {
                    col.convex = true;
                    col.isTrigger = true;
                    prefabDirty = true;
                    report.AppendLine("- Set rust_key prefab collider to Trigger and Convex.");
                }

                if (prefabDirty)
                {
                    EditorUtility.SetDirty(prefab);
                }
            }
            else
            {
                report.AppendLine("Warning: rust_key prefab not found at Assets/Rust Key/Prefabs/rust_key.prefab");
            }

            // 2. Find or create OBJECTIVE_MANAGER in scene
            ObjectiveManager objManager = null;
            foreach (ObjectiveManager existing in Object.FindObjectsByType<ObjectiveManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existing != null && existing.gameObject.scene == scene)
                {
                    objManager = existing;
                    break;
                }
            }

            if (objManager == null)
            {
                GameObject objGo = new GameObject("OBJECTIVE_MANAGER");
                Undo.RegisterCreatedObjectUndo(objGo, "Create Objective Manager");
                SceneManager.MoveGameObjectToScene(objGo, scene);
                objManager = Undo.AddComponent<ObjectiveManager>(objGo);
                report.AppendLine("- Created OBJECTIVE_MANAGER GameObject in scene.");
            }

            // 3. Find Double_Door_1 and assign to mainDoor
            DoorSystem mainDoor = null;
            foreach (DoorSystem door in Object.FindObjectsByType<DoorSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (door != null && door.gameObject.scene == scene && door.name == "Double_Door_1")
                {
                    mainDoor = door;
                    break;
                }
            }

            if (mainDoor != null)
            {
                Undo.RecordObject(objManager, "Configure Objective Manager Main Door");
                objManager.mainDoor = mainDoor;
                EditorUtility.SetDirty(objManager);
                report.AppendLine($"- Assigned mainDoor '{mainDoor.name}' to ObjectiveManager.");
            }
            else
            {
                report.AppendLine("Warning: 'Double_Door_1' not found in scene hierarchy to assign to ObjectiveManager.");
            }
        }

        public static void RebuildHousePowerSystemBatch()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/FpsHorrorKit/Scenes/MainScene.unity");
            RebuildHousePowerSystem();
        }
    }
}
#endif

