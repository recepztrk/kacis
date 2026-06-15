namespace FpsHorrorKit.MainMenu
{
    using UnityEngine;
    using UnityEngine.SceneManagement;

    public class MainMenuController : MonoBehaviour
    {
        [Header("Scene Settings")]
        [SerializeField] private string gameSceneName = "MainScene";

        [Header("Panels")]
        [SerializeField] private GameObject settingsPanel;

        private void Awake()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (settingsPanel != null)
            {
                settingsPanel.SetActive(false);
            }
        }

        public void StartGame()
        {
            if (string.IsNullOrWhiteSpace(gameSceneName))
            {
                Debug.LogError("Game scene name is empty.");
                return;
            }

            SceneManager.LoadScene(gameSceneName);
        }

        public void ToggleSettings()
        {
            if (settingsPanel == null)
            {
                Debug.LogWarning("Settings panel is not assigned.");
                return;
            }

            settingsPanel.SetActive(!settingsPanel.activeSelf);
        }

        public void ShowSettings()
        {
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(true);
            }
        }

        public void HideSettings()
        {
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(false);
            }
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
