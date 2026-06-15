namespace FpsHorrorKit.MainMenu.EditorTools
{
    using System.Collections.Generic;
    using FpsHorrorKit.MainMenu;
    using TMPro;
    using UnityEditor;
    using UnityEditor.Events;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.SceneManagement;
    using UnityEngine.UI;

    public static class MainMenuSceneSetup
    {
        private const string MainMenuScenePath = "Assets/FpsHorrorKit/Scenes/MainMenu.unity";
        private const string GameScenePath = "Assets/FpsHorrorKit/Scenes/MainScene.unity";
        private const string GameSceneName = "MainScene";

        [MenuItem("FpsHorrorKit/Main Menu/Create Or Refresh MainMenu Scene")]
        public static void CreateOrRefreshMainMenuScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            if (System.IO.File.Exists(MainMenuScenePath))
            {
                bool overwrite = EditorUtility.DisplayDialog(
                    "Refresh MainMenu Scene",
                    "MainMenu.unity already exists. Recreate it with the generated menu layout?",
                    "Recreate",
                    "Cancel");

                if (!overwrite)
                {
                    return;
                }
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "MainMenu";

            CreateCamera();

            Canvas canvas = CreateCanvas();
            CreateEventSystem();

            CreateBackground(canvas.transform);
            MainMenuController controller = CreateController();
            CreateMenu(canvas.transform, controller);
            GameObject settingsPanel = CreateSettingsPanel(canvas.transform, controller);
            AssignSettingsPanel(controller, settingsPanel);

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
            UpdateBuildSettings();

            EditorUtility.DisplayDialog(
                "MainMenu Ready",
                "MainMenu scene was created and Build Settings were ordered with MainMenu at index 0 and MainScene at index 1.",
                "OK");
        }

        private static void CreateCamera()
        {
            GameObject cameraObject = new GameObject("Main Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.025f, 0.027f, 0.035f);
            cameraObject.tag = "MainCamera";
        }

        private static Canvas CreateCanvas()
        {
            GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }

        private static void CreateEventSystem()
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private static MainMenuController CreateController()
        {
            GameObject controllerObject = new GameObject("MainMenuController");
            MainMenuController controller = controllerObject.AddComponent<MainMenuController>();

            SerializedObject serializedController = new SerializedObject(controller);
            serializedController.FindProperty("gameSceneName").stringValue = GameSceneName;
            serializedController.ApplyModifiedPropertiesWithoutUndo();

            return controller;
        }

        private static void AssignSettingsPanel(MainMenuController controller, GameObject settingsPanel)
        {
            SerializedObject serializedController = new SerializedObject(controller);
            serializedController.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            serializedController.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateBackground(Transform parent)
        {
            GameObject background = CreateUiObject("Background", parent);
            Image image = background.AddComponent<Image>();
            image.color = new Color(0.035f, 0.038f, 0.047f);
            StretchToParent(background.GetComponent<RectTransform>());

            GameObject topShade = CreateUiObject("TopShade", parent);
            Image topImage = topShade.AddComponent<Image>();
            topImage.color = new Color(0.01f, 0.011f, 0.014f, 0.62f);
            RectTransform topRect = topShade.GetComponent<RectTransform>();
            topRect.anchorMin = new Vector2(0f, 0.68f);
            topRect.anchorMax = new Vector2(1f, 1f);
            topRect.offsetMin = Vector2.zero;
            topRect.offsetMax = Vector2.zero;

            GameObject accent = CreateUiObject("LeftAccent", parent);
            Image accentImage = accent.AddComponent<Image>();
            accentImage.color = new Color(0.58f, 0.05f, 0.065f, 0.92f);
            RectTransform accentRect = accent.GetComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.sizeDelta = new Vector2(12f, 0f);
            accentRect.anchoredPosition = Vector2.zero;
        }

        private static void CreateMenu(Transform parent, MainMenuController controller)
        {
            GameObject menuRoot = CreateUiObject("MainPanel", parent);
            RectTransform rootRect = menuRoot.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.sizeDelta = new Vector2(620f, 640f);
            rootRect.anchoredPosition = new Vector2(-420f, 0f);

            Image panelImage = menuRoot.AddComponent<Image>();
            panelImage.color = new Color(0.015f, 0.017f, 0.022f, 0.72f);

            TextMeshProUGUI title = CreateText("GameTitle", menuRoot.transform, "FPS HORROR", 76, FontStyles.Bold);
            RectTransform titleRect = title.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.sizeDelta = new Vector2(-80f, 120f);
            titleRect.anchoredPosition = new Vector2(0f, -54f);
            title.alignment = TextAlignmentOptions.Left;
            title.color = new Color(0.92f, 0.93f, 0.91f);

            TextMeshProUGUI subtitle = CreateText("Subtitle", menuRoot.transform, "MAIN MENU", 24, FontStyles.Normal);
            RectTransform subtitleRect = subtitle.GetComponent<RectTransform>();
            subtitleRect.anchorMin = new Vector2(0f, 1f);
            subtitleRect.anchorMax = new Vector2(1f, 1f);
            subtitleRect.pivot = new Vector2(0.5f, 1f);
            subtitleRect.sizeDelta = new Vector2(-80f, 48f);
            subtitleRect.anchoredPosition = new Vector2(0f, -168f);
            subtitle.alignment = TextAlignmentOptions.Left;
            subtitle.color = new Color(0.72f, 0.75f, 0.75f);

            Button startButton = CreateButton("StartButton", menuRoot.transform, "BASLA", new Vector2(0f, -280f));
            Button settingsButton = CreateButton("SettingsButton", menuRoot.transform, "AYARLAR", new Vector2(0f, -380f));
            Button quitButton = CreateButton("QuitButton", menuRoot.transform, "CIKIS", new Vector2(0f, -480f));

            UnityEventTools.AddPersistentListener(startButton.onClick, controller.StartGame);
            UnityEventTools.AddPersistentListener(settingsButton.onClick, controller.ToggleSettings);
            UnityEventTools.AddPersistentListener(quitButton.onClick, controller.QuitGame);
        }

        private static GameObject CreateSettingsPanel(Transform parent, MainMenuController controller)
        {
            GameObject panel = CreateUiObject("SettingsPanel", parent);
            StretchToParent(panel.GetComponent<RectTransform>());

            Image overlay = panel.AddComponent<Image>();
            overlay.color = new Color(0f, 0f, 0f, 0.68f);

            GameObject content = CreateUiObject("SettingsContent", panel.transform);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0.5f, 0.5f);
            contentRect.anchorMax = new Vector2(0.5f, 0.5f);
            contentRect.pivot = new Vector2(0.5f, 0.5f);
            contentRect.sizeDelta = new Vector2(680f, 420f);
            contentRect.anchoredPosition = Vector2.zero;

            Image contentImage = content.AddComponent<Image>();
            contentImage.color = new Color(0.045f, 0.048f, 0.058f, 0.98f);

            TextMeshProUGUI title = CreateText("SettingsTitle", content.transform, "AYARLAR", 42, FontStyles.Bold);
            RectTransform titleRect = title.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.sizeDelta = new Vector2(-80f, 80f);
            titleRect.anchoredPosition = new Vector2(0f, -42f);
            title.alignment = TextAlignmentOptions.Left;

            TextMeshProUGUI placeholder = CreateText("SettingsPlaceholder", content.transform, "Ses, goruntu ve kontrol ayarlari buraya eklenecek.", 24, FontStyles.Normal);
            RectTransform placeholderRect = placeholder.GetComponent<RectTransform>();
            placeholderRect.anchorMin = new Vector2(0f, 0.5f);
            placeholderRect.anchorMax = new Vector2(1f, 0.5f);
            placeholderRect.pivot = new Vector2(0.5f, 0.5f);
            placeholderRect.sizeDelta = new Vector2(-80f, 90f);
            placeholderRect.anchoredPosition = new Vector2(0f, 20f);
            placeholder.alignment = TextAlignmentOptions.Left;
            placeholder.color = new Color(0.76f, 0.78f, 0.78f);

            Button closeButton = CreateButton("CloseSettingsButton", content.transform, "KAPAT", new Vector2(0f, -330f), 420f);
            UnityEventTools.AddPersistentListener(closeButton.onClick, controller.HideSettings);

            panel.SetActive(false);
            return panel;
        }

        private static Button CreateButton(string name, Transform parent, string label, Vector2 anchoredPosition, float width = 460f)
        {
            GameObject buttonObject = CreateUiObject(name, parent);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, 72f);
            rect.anchoredPosition = anchoredPosition;

            Image image = buttonObject.AddComponent<Image>();
            image.color = new Color(0.12f, 0.13f, 0.145f, 0.96f);

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;

            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.12f, 0.13f, 0.145f, 0.96f);
            colors.highlightedColor = new Color(0.58f, 0.05f, 0.065f, 1f);
            colors.pressedColor = new Color(0.36f, 0.03f, 0.045f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.08f, 0.08f, 0.09f, 0.5f);
            button.colors = colors;

            TextMeshProUGUI text = CreateText("Text", buttonObject.transform, label, 28, FontStyles.Bold);
            RectTransform textRect = text.GetComponent<RectTransform>();
            StretchToParent(textRect);
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.92f, 0.93f, 0.91f);

            return button;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize, FontStyles style)
        {
            GameObject textObject = CreateUiObject(name, parent);
            TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 16f;
            tmp.fontSizeMax = fontSize;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            return obj;
        }

        private static void StretchToParent(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void UpdateBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true)
            };

            foreach (EditorBuildSettingsScene existingScene in EditorBuildSettings.scenes)
            {
                if (existingScene.path == MainMenuScenePath || existingScene.path == GameScenePath)
                {
                    continue;
                }

                scenes.Add(existingScene);
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
