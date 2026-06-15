using UnityEngine;
using UnityEngine.Video;
using System.Collections;
using UnityEngine.SceneManagement;

public class GameOverVideoController : MonoBehaviour
{
    public static GameOverVideoController Instance;

    [Header("Game Over Video UI")]
    public GameObject gameOverVideoUI;
    public VideoPlayer gameOverVideoPlayer;

    [Header("Settings")]
    public float fallbackDuration = 5f;

    [Header("After Game Over")]
    public bool loadMainMenuWhenFinished = true;
    public string mainMenuSceneName = "MainMenu 1";

    private bool isPlaying = false;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (gameOverVideoUI != null)
            gameOverVideoUI.SetActive(false);

        if (gameOverVideoPlayer != null)
        {
            gameOverVideoPlayer.playOnAwake = false;
            gameOverVideoPlayer.Stop();
        }
    }

    public void PlayGameOver()
    {
        if (isPlaying)
            return;

        StartCoroutine(PlayGameOverRoutine());
    }

    private IEnumerator PlayGameOverRoutine()
    {
        isPlaying = true;

        if (GameFreezeManager.Instance != null)
            GameFreezeManager.Instance.FreezeGame();

        if (gameOverVideoUI != null)
            gameOverVideoUI.SetActive(true);

        if (gameOverVideoPlayer != null)
        {
            gameOverVideoPlayer.Stop();
            gameOverVideoPlayer.time = 0;
            gameOverVideoPlayer.Prepare();

            float prepareTimer = 0f;

            while (!gameOverVideoPlayer.isPrepared && prepareTimer < 3f)
            {
                prepareTimer += Time.unscaledDeltaTime;
                yield return null;
            }

            gameOverVideoPlayer.Play();

            float timer = 0f;
            float duration = gameOverVideoPlayer.length > 0
                ? (float)gameOverVideoPlayer.length
                : fallbackDuration;

            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;
                yield return null;
            }

            gameOverVideoPlayer.Stop();
        }
        else
        {
            yield return new WaitForSecondsRealtime(fallbackDuration);
        }

        Debug.Log("GAME OVER VIDEO FINISHED");

        if (loadMainMenuWhenFinished)
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
            else
            {
                Debug.LogWarning("Main menu scene not found in Build Settings: " + mainMenuSceneName);
            }
        }
    }
}
