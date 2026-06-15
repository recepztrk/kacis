namespace FpsHorrorKit
{
    using UnityEngine;
    using UnityEngine.SceneManagement;

    /// <summary>
    /// Plays one persistent, non-spatial background soundtrack in gameplay scenes.
    /// </summary>
    public class BackgroundMusicPlayer : MonoBehaviour
    {
        private const string ResourcesClipPath = "Audio/soundtrack";
        private const float DefaultVolume = 0.35f;

        private static BackgroundMusicPlayer instance;

        private AudioSource audioSource;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null)
                return;

            GameObject musicObject = new GameObject("BACKGROUND_MUSIC_PLAYER");
            instance = musicObject.AddComponent<BackgroundMusicPlayer>();
            DontDestroyOnLoad(musicObject);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();

            audioSource.playOnAwake = false;
            audioSource.loop = true;
            audioSource.spatialBlend = 0f;
            audioSource.volume = DefaultVolume;

            SceneManager.sceneLoaded += OnSceneLoaded;
            RefreshPlayback(SceneManager.GetActiveScene());
        }

        private void OnDestroy()
        {
            if (instance == this)
                SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RefreshPlayback(scene);
        }

        private void RefreshPlayback(Scene scene)
        {
            if (audioSource == null)
                return;

            if (IsMenuScene(scene))
            {
                audioSource.Stop();
                return;
            }

            if (audioSource.clip == null)
            {
                audioSource.clip = Resources.Load<AudioClip>(ResourcesClipPath);
                if (audioSource.clip == null)
                {
                    Debug.LogWarning("[BackgroundMusicPlayer] Missing soundtrack at Resources/" + ResourcesClipPath + ".");
                    return;
                }
            }

            if (!audioSource.isPlaying)
                audioSource.Play();
        }

        private static bool IsMenuScene(Scene scene)
        {
            return scene.name.ToLowerInvariant().Contains("menu");
        }
    }
}
