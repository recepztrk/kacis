using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace FpsHorrorKit
{
    /// <summary>
    /// Builds a minimal fullscreen video scene at runtime.
    /// The scene only needs this component and a VideoClip reference.
    /// </summary>
    public class WinVideoSceneController : MonoBehaviour
    {
        [Header("Video")]
        [SerializeField] private VideoClip winVideoClip;
        [SerializeField] private float prepareTimeout = 5f;
        [SerializeField] private float fallbackDuration = 6f;

        [Header("After Video")]
        [SerializeField] private bool loadSceneWhenFinished = true;
        [SerializeField] private string sceneToLoadWhenFinished = "MainMenu 1";
        [SerializeField] private bool showFinishedText = false;
        [SerializeField] private string finishedText = "Oyun bitti";

        private VideoPlayer videoPlayer;
        private RenderTexture renderTexture;
        private TextMeshProUGUI finishedLabel;

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            BuildSceneObjects();
            StartCoroutine(PlayVideoRoutine());
        }

        private void OnDestroy()
        {
            if (renderTexture == null)
                return;

            renderTexture.Release();
            Destroy(renderTexture);
        }

        private void BuildSceneObjects()
        {
            Camera camera = CreateCamera();
            Canvas canvas = CreateCanvas(camera);

            GameObject backgroundObject = new GameObject("Black Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            backgroundObject.transform.SetParent(canvas.transform, false);
            Image background = backgroundObject.GetComponent<Image>();
            background.color = Color.black;
            StretchToParent(backgroundObject.GetComponent<RectTransform>());

            GameObject rawImageObject = new GameObject("Win Video RawImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            rawImageObject.transform.SetParent(canvas.transform, false);
            RawImage rawImage = rawImageObject.GetComponent<RawImage>();
            rawImage.color = Color.white;
            StretchToParent(rawImageObject.GetComponent<RectTransform>());

            if (showFinishedText)
            {
                GameObject labelObject = new GameObject("Finished Text", typeof(RectTransform), typeof(CanvasRenderer));
                labelObject.transform.SetParent(canvas.transform, false);
                finishedLabel = labelObject.AddComponent<TextMeshProUGUI>();
                finishedLabel.text = finishedText;
                finishedLabel.fontSize = 36f;
                finishedLabel.alignment = TextAlignmentOptions.Center;
                finishedLabel.color = Color.white;
                finishedLabel.enabled = false;
                StretchToParent(labelObject.GetComponent<RectTransform>());
            }

            renderTexture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
            renderTexture.name = "WinVideoRenderTextureRuntime";
            renderTexture.Create();
            rawImage.texture = renderTexture;

            GameObject videoObject = new GameObject("Win Video Player", typeof(VideoPlayer), typeof(AudioSource));
            videoPlayer = videoObject.GetComponent<VideoPlayer>();
            AudioSource audioSource = videoObject.GetComponent<AudioSource>();

            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.volume = 1f;

            videoPlayer.playOnAwake = false;
            videoPlayer.waitForFirstFrame = true;
            videoPlayer.skipOnDrop = true;
            videoPlayer.isLooping = false;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.targetTexture = renderTexture;
            videoPlayer.aspectRatio = VideoAspectRatio.FitInside;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            videoPlayer.controlledAudioTrackCount = 1;
            videoPlayer.EnableAudioTrack(0, true);
            videoPlayer.SetTargetAudioSource(0, audioSource);

            if (winVideoClip != null)
                videoPlayer.clip = winVideoClip;
            else
                Debug.LogError("[WinVideoSceneController] Win video clip is not assigned.");
        }

        private Camera CreateCamera()
        {
            GameObject cameraObject = new GameObject("Win Video Camera", typeof(Camera), typeof(AudioListener));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.orthographic = true;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.depth = 0f;
            return camera;
        }

        private Canvas CreateCanvas(Camera camera)
        {
            GameObject canvasObject = new GameObject("Win Video Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            canvas.worldCamera = camera;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }

        private IEnumerator PlayVideoRoutine()
        {
            if (videoPlayer == null || winVideoClip == null)
            {
                yield return new WaitForSecondsRealtime(fallbackDuration);
                FinishVideo();
                yield break;
            }

            videoPlayer.Stop();
            videoPlayer.time = 0;
            videoPlayer.Prepare();

            float timer = 0f;
            while (!videoPlayer.isPrepared && timer < prepareTimeout)
            {
                timer += Time.unscaledDeltaTime;
                yield return null;
            }

            videoPlayer.Play();

            float duration = videoPlayer.length > 0 ? (float)videoPlayer.length : fallbackDuration;
            timer = 0f;

            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;
                yield return null;
            }

            videoPlayer.Stop();
            FinishVideo();
        }

        private void FinishVideo()
        {
            if (finishedLabel != null)
                finishedLabel.enabled = true;

            if (!loadSceneWhenFinished)
                return;

            if (Application.CanStreamedLevelBeLoaded(sceneToLoadWhenFinished))
                SceneManager.LoadScene(sceneToLoadWhenFinished);
            else
                Debug.LogWarning("[WinVideoSceneController] Finish scene not found in Build Settings: " + sceneToLoadWhenFinished);
        }

        private void StretchToParent(RectTransform rectTransform)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
        }
    }
}
