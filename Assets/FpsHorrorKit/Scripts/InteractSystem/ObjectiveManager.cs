using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace FpsHorrorKit
{
    /// <summary>
    /// Tracks key objectives and keeps a visible objective panel in the gameplay UI.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class ObjectiveManager : MonoBehaviour
    {
        public static ObjectiveManager Instance { get; private set; }

        [Header("Quest Configuration")]
        [Tooltip("Main door that should unlock after the required keys are collected.")]
        public DoorSystem mainDoor;

        [Header("Win State")]
        [SerializeField] private bool pauseOnWin = true;
        [SerializeField] private string winTitle = "KAÇTIN";
        [SerializeField] private string winMessage = "\u0130ki anahtar\u0131 buldun ve \u00e7\u0131k\u0131\u015f kap\u0131s\u0131ndan \u00e7\u0131kt\u0131n.";

        [Header("Player Guidance")]
        [SerializeField] private bool showStartupHint = true;
        [SerializeField] private string startupHint = "G\u00f6rev: 2 pasl\u0131 anahtar\u0131 bul ve \u00e7\u0131k\u0131\u015f kap\u0131s\u0131ndan \u00e7\u0131k. 1: fener, F: a\u00e7/kapat, E: etkile\u015fim.";
        [SerializeField] private string controlsHint = "Kontroller: E etkileşim | 1 fener | F ışık | I envanter";

        [Header("Exit Target")]
        [SerializeField] private string exitObjectName = "OutDoor_1";
        [SerializeField] private string alternateExitObjectName = "OutDoor1";
        [SerializeField] private bool createExitTriggerAtRuntime = true;
        [SerializeField] private Vector3 exitTriggerOffset = new Vector3(0f, 1.1f, 0f);
        [SerializeField] private Vector3 exitTriggerSize = new Vector3(2.6f, 2.4f, 1.6f);
        [SerializeField] private string exitLockedMessage = "\u00c7\u0131kmak i\u00e7in 2 pasl\u0131 anahtar gerekiyor.";
        [SerializeField] private string exitReadyMessage = "Anahtarlar tamam. \u00c7\u0131k\u0131\u015f kap\u0131s\u0131na git.";

        [Header("Win Video Scene")]
        [Tooltip("Video/cutscene sahnesi Build Settings'e eklenince buraya sahne adini yaz.")]
        [SerializeField] private string winVideoSceneName = "";
        [SerializeField] private float winSceneLoadDelay = 1.5f;

        [Header("UI Aesthetics")]
        public Color titleColor = new Color(1f, 0.6f, 0f);
        public Color activeTextColor = Color.white;
        public Color completedTextColor = Color.green;
        public Color lockedTextColor = Color.gray;

        private const int TotalKeysNeeded = 2;
        private static bool sceneLoadedSubscribed;
        private const string ExitTriggerObjectName = "OUTDOOR1_WIN_TRIGGER";

        private int keysCollected;
        private bool gameWon;
        private GameObject objectivePanel;
        private GameObject winPanel;
        private Canvas objectiveCanvas;
        private TextMeshProUGUI keyObjectiveText;
        private TextMeshProUGUI doorObjectiveText;
        private TextMeshProUGUI hintText;

        public bool HasRequiredKeys => keysCollected >= TotalKeysNeeded;
        public string ExitLockedMessage => exitLockedMessage;
        public string ExitReadyMessage => exitReadyMessage;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeLoader()
        {
            if (sceneLoadedSubscribed)
                return;

            sceneLoadedSubscribed = true;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (scene.name.ToLowerInvariant().Contains("menu"))
                return;

            if (Instance != null)
                return;

            string sceneLower = scene.name.ToLowerInvariant();
            bool isGameplayScene = sceneLower == "mainscene" ||
                                   sceneLower.Contains("prototip") ||
                                   sceneLower.Contains("backup") ||
                                   sceneLower.Contains("outdoors") ||
                                   Object.FindAnyObjectByType<PlayerInteract>() != null;

            if (!isGameplayScene)
                return;

            GameObject managerObject = new GameObject("OBJECTIVE_MANAGER");
            Instance = managerObject.AddComponent<ObjectiveManager>();
            Debug.Log("[ObjectiveManager] Created OBJECTIVE_MANAGER for scene: " + scene.name);
        }

        private void Start()
        {
            Time.timeScale = 1f;
            ResolveMainDoor();
            LockMainDoorAtStart();
            CreateUI();
            UpdateUI();
            CreateExitTriggerIfNeeded();

            if (showStartupHint)
                StartCoroutine(ShowStartupHintWhenReady());
        }

        public void OnKeyCollected()
        {
            keysCollected = Mathf.Min(keysCollected + 1, TotalKeysNeeded);
            Debug.Log($"[ObjectiveManager] Key collected: {keysCollected}/{TotalKeysNeeded}");

            if (keysCollected >= TotalKeysNeeded && mainDoor != null)
            {
                mainDoor.hasKey = true;
                Debug.Log("[ObjectiveManager] Required keys collected. Exit door is now unlockable.");
            }

            UpdateUI();
        }

        public bool TryCompleteAtMainDoor(DoorSystem door)
        {
            if (!IsExitDoor(door))
                return false;

            return TryCompleteAtExit(door != null ? door.transform : null);
        }

        public bool TryCompleteAtExit(Transform exitTransform)
        {
            if (gameWon)
                return true;

            if (!HasRequiredKeys)
            {
                if (InteractMessageScript.Instance != null)
                    InteractMessageScript.Instance.ShowMessage(exitLockedMessage, 3f);

                return false;
            }

            CompleteGame();
            return true;
        }

        private void Update()
        {
            if (keyObjectiveText == null ||
                doorObjectiveText == null ||
                hintText == null ||
                objectivePanel == null ||
                objectiveCanvas == null ||
                !objectiveCanvas.gameObject.activeInHierarchy ||
                !objectivePanel.activeInHierarchy)
            {
                CreateUI();
                UpdateUI();
            }

            if (mainDoor == null)
            {
                ResolveMainDoor();
                LockMainDoorAtStart();
            }

            CreateExitTriggerIfNeeded();

            if (keysCollected >= TotalKeysNeeded && mainDoor != null && !mainDoor.isLocked)
            {
                UpdateUI();
            }
        }

        private void ResolveMainDoor()
        {
            if (mainDoor != null)
                return;

            foreach (DoorSystem door in Object.FindObjectsByType<DoorSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (door != null && IsExitObjectName(door.name))
                {
                    mainDoor = door;
                    break;
                }
            }
        }

        private void LockMainDoorAtStart()
        {
            if (mainDoor == null)
                return;

            mainDoor.isLocked = true;
            mainDoor.hasKey = keysCollected >= TotalKeysNeeded;
        }

        private bool IsExitDoor(DoorSystem door)
        {
            if (door == null)
                return false;

            if (mainDoor == null)
                ResolveMainDoor();

            if (mainDoor == null && IsExitObjectName(door.name))
                mainDoor = door;

            return mainDoor == door;
        }

        private void CreateExitTriggerIfNeeded()
        {
            if (!createExitTriggerAtRuntime)
                return;

            Transform exitTransform = FindExitTransform();
            if (exitTransform == null)
                return;

            ExitWinTrigger existingTrigger = FindExistingExitTrigger();
            if (existingTrigger != null)
            {
                existingTrigger.Configure(this);
                return;
            }

            GameObject triggerObject = new GameObject(ExitTriggerObjectName);
            triggerObject.transform.position = exitTransform.TransformPoint(exitTriggerOffset);
            triggerObject.transform.rotation = exitTransform.rotation;
            triggerObject.transform.localScale = Vector3.one;

            BoxCollider triggerCollider = triggerObject.AddComponent<BoxCollider>();
            triggerCollider.isTrigger = true;
            triggerCollider.size = exitTriggerSize;

            ExitWinTrigger trigger = triggerObject.AddComponent<ExitWinTrigger>();
            trigger.Configure(this);
        }

        private ExitWinTrigger FindExistingExitTrigger()
        {
            foreach (ExitWinTrigger trigger in Object.FindObjectsByType<ExitWinTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (trigger != null && trigger.name == ExitTriggerObjectName)
                    return trigger;
            }

            return null;
        }

        private Transform FindExitTransform()
        {
            GameObject directExit = GameObject.Find(exitObjectName);
            if (directExit != null)
                return directExit.transform;

            if (!string.IsNullOrWhiteSpace(alternateExitObjectName))
            {
                GameObject alternateExit = GameObject.Find(alternateExitObjectName);
                if (alternateExit != null)
                    return alternateExit.transform;
            }

            foreach (Transform transformInScene in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (transformInScene != null && IsExitObjectName(transformInScene.name))
                    return transformInScene;
            }

            return null;
        }

        private bool IsExitObjectName(string objectName)
        {
            if (string.IsNullOrWhiteSpace(objectName))
                return false;

            string normalizedName = objectName.Replace("_", string.Empty).ToLowerInvariant();
            string normalizedExitName = exitObjectName.Replace("_", string.Empty).ToLowerInvariant();
            string normalizedAlternateName = string.IsNullOrWhiteSpace(alternateExitObjectName)
                ? string.Empty
                : alternateExitObjectName.Replace("_", string.Empty).ToLowerInvariant();

            return normalizedName == normalizedExitName || normalizedName == normalizedAlternateName;
        }

        private IEnumerator LoadWinVideoSceneAfterDelay()
        {
            float delay = Mathf.Max(0f, winSceneLoadDelay);
            if (delay > 0f)
                yield return new WaitForSecondsRealtime(delay);

            if (Application.CanStreamedLevelBeLoaded(winVideoSceneName))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(winVideoSceneName);
                yield break;
            }

            Debug.LogWarning("[ObjectiveManager] Win video scene not found in Build Settings: " + winVideoSceneName);

            if (pauseOnWin)
                Time.timeScale = 0f;
        }

        private void CompleteGame()
        {
            if (gameWon)
                return;

            gameWon = true;

            if (mainDoor != null)
            {
                mainDoor.hasKey = true;
                mainDoor.isLocked = false;
            }

            Debug.Log("[ObjectiveManager] Game win: player reached OutDoor_1 with both keys.");
            CreateUI();
            UpdateUI();
            ShowWinPanel();

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (!string.IsNullOrWhiteSpace(winVideoSceneName))
                StartCoroutine(LoadWinVideoSceneAfterDelay());
            else if (pauseOnWin)
                Time.timeScale = 0f;
        }

        private void CreateUI()
        {
            Canvas canvas = FindVisibleGameplayCanvas();
            if (canvas == null)
                canvas = CreateObjectiveCanvas();

            if (objectivePanel != null)
                Destroy(objectivePanel);

            objectiveCanvas = canvas;

            objectivePanel = new GameObject("ObjectivePanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            objectivePanel.transform.SetParent(canvas.transform, false);
            objectivePanel.layer = 5;

            RectTransform panelRect = objectivePanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(20f, -20f);
            panelRect.sizeDelta = new Vector2(380f, 155f);

            Image panelImage = objectivePanel.GetComponent<Image>();
            panelImage.color = new Color(0.05f, 0.05f, 0.05f, 0.78f);

            Outline outline = objectivePanel.AddComponent<Outline>();
            outline.effectColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);
            outline.effectDistance = new Vector2(1f, -1f);

            VerticalLayoutGroup layout = objectivePanel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(15, 15, 12, 12);
            layout.spacing = 6;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            ContentSizeFitter fitter = objectivePanel.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            TextMeshProUGUI titleText = CreateText("TitleText", objectivePanel.transform, 16, titleColor);
            titleText.text = "GÖREVLER";
            titleText.fontStyle = FontStyles.Bold;

            keyObjectiveText = CreateText("KeyObjectiveText", objectivePanel.transform, 13, activeTextColor);
            doorObjectiveText = CreateText("DoorObjectiveText", objectivePanel.transform, 13, lockedTextColor);
            hintText = CreateText("HintText", objectivePanel.transform, 11, new Color(0.8f, 0.8f, 0.8f, 1f));
        }

        private TextMeshProUGUI CreateText(string name, Transform parent, float fontSize, Color color)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            textObject.transform.SetParent(parent, false);
            textObject.layer = 5;

            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.color = color;
            text.enableWordWrapping = true;
            return text;
        }

        private void UpdateUI()
        {
            if (keyObjectiveText == null || doorObjectiveText == null || hintText == null)
                return;

            if (gameWon)
            {
                keyObjectiveText.text = $"- [x] Paslı anahtarları bul ({keysCollected}/{TotalKeysNeeded})";
                keyObjectiveText.color = completedTextColor;
                doorObjectiveText.text = "- [x] \u00c7\u0131k\u0131\u015f kap\u0131s\u0131ndan \u00e7\u0131k";
                doorObjectiveText.color = completedTextColor;
                hintText.text = "Tamamlandı.";
                return;
            }

            if (keysCollected < TotalKeysNeeded)
            {
                keyObjectiveText.text = $"- [ ] Paslı anahtarları bul ({keysCollected}/{TotalKeysNeeded})";
                keyObjectiveText.color = activeTextColor;

                doorObjectiveText.text = "- [Kilitli] \u00c7\u0131k\u0131\u015f kap\u0131s\u0131 iki anahtar istiyor";
                doorObjectiveText.color = lockedTextColor;
                hintText.text = controlsHint;
                return;
            }

            keyObjectiveText.text = $"- [x] Paslı anahtarları bul ({keysCollected}/{TotalKeysNeeded})";
            keyObjectiveText.color = completedTextColor;

            if (mainDoor != null && !mainDoor.isLocked)
            {
                doorObjectiveText.text = "- [x] \u00c7\u0131k\u0131\u015f kap\u0131s\u0131na ula\u015f (tamamland\u0131)";
                doorObjectiveText.color = completedTextColor;
            }
            else
            {
                doorObjectiveText.text = "- [ ] OutDoor_1'e git ve \u00e7\u0131k";
                doorObjectiveText.color = activeTextColor;
            }

            hintText.text = "Anahtarlar tamam. \u00c7\u0131k\u0131\u015f kap\u0131s\u0131na git.";
        }

        private IEnumerator ShowStartupHintWhenReady()
        {
            yield return new WaitForSeconds(0.5f);

            if (InteractMessageScript.Instance != null)
                InteractMessageScript.Instance.ShowMessage(startupHint, 7f);
        }

        private void ShowWinPanel()
        {
            if (winPanel != null)
                Destroy(winPanel);

            Canvas canvas = objectiveCanvas != null ? objectiveCanvas : FindVisibleGameplayCanvas();
            if (canvas == null)
                canvas = CreateObjectiveCanvas();

            winPanel = new GameObject("GameWinPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            winPanel.transform.SetParent(canvas.transform, false);
            winPanel.layer = 5;

            RectTransform panelRect = winPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(520f, 180f);

            Image image = winPanel.GetComponent<Image>();
            image.color = new Color(0.03f, 0.03f, 0.03f, 0.9f);

            VerticalLayoutGroup layout = winPanel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 24, 24);
            layout.spacing = 12;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            TextMeshProUGUI title = CreateText("WinTitleText", winPanel.transform, 28, completedTextColor);
            title.text = winTitle;
            title.alignment = TextAlignmentOptions.Center;
            title.fontStyle = FontStyles.Bold;

            TextMeshProUGUI message = CreateText("WinMessageText", winPanel.transform, 16, activeTextColor);
            message.text = winMessage;
            message.alignment = TextAlignmentOptions.Center;
        }

        private Canvas FindVisibleGameplayCanvas()
        {
            Canvas fallback = null;
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            foreach (Canvas canvas in canvases)
            {
                if (canvas == null ||
                    !canvas.enabled ||
                    !canvas.gameObject.activeInHierarchy ||
                    canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    continue;

                string canvasName = canvas.name.ToLowerInvariant();
                bool isItemCanvas = canvasName.Contains("inventory") ||
                                    canvasName.Contains("lantern") ||
                                    canvasName.Contains("photo") ||
                                    canvasName.Contains("camera") ||
                                    canvasName.Contains("album");

                if (!isItemCanvas && canvas.name == "Canvas")
                    return canvas;

                if (!isItemCanvas && fallback == null)
                    fallback = canvas;
            }

            return fallback;
        }

        private Canvas CreateObjectiveCanvas()
        {
            GameObject canvasObject = new GameObject("Objective Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.layer = 5;

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }
    }
}
