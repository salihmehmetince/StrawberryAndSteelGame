
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PausePanelController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject pausePanel;

    [Header("Controllers")]
    [SerializeField] private InGameOptionsController inGameOptionsController;

    [Header("Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button levelsSelectionButton;
    [SerializeField] private Button mainMenuButton;

    [Header("Scene Names")]
    [SerializeField] private string levelsSelectionScene = "LevelSelectionScene";
    [SerializeField] private string mainMenuScene = "MainMenuScene";

    private bool isTransitioning;

    private void Awake()
    {
        if (resumeButton != null)
            resumeButton.onClick.AddListener(ResumeGame);

        if (settingsButton != null)
            settingsButton.onClick.AddListener(OpenSettings);

        if (levelsSelectionButton != null)
            levelsSelectionButton.onClick.AddListener(GoToLevelsSelection);

        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(GoToMainMenu);
    }

    private void OnDestroy()
    {
        if (resumeButton != null)
            resumeButton.onClick.RemoveListener(ResumeGame);

        if (settingsButton != null)
            settingsButton.onClick.RemoveListener(OpenSettings);

        if (levelsSelectionButton != null)
            levelsSelectionButton.onClick.RemoveListener(GoToLevelsSelection);

        if (mainMenuButton != null)
            mainMenuButton.onClick.RemoveListener(GoToMainMenu);
    }

    public void ResumeGame()
    {
        Time.timeScale = 1f;

        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    public void OpenSettings()
    {
        if (inGameOptionsController == null)
        {
            Debug.LogError("InGameOptionsController could not be found.");
            return;
        }

        inGameOptionsController.OpenSettingsPanel();
    }

    public void GoToLevelsSelection()
    {
        if (isTransitioning)
            return;

        PrepareForSceneChange();

        isTransitioning = true;

        SceneManager.LoadScene(levelsSelectionScene);
    }

    public void GoToMainMenu()
    {
        if (isTransitioning)
            return;

        PrepareForSceneChange();

        isTransitioning = true;

        SceneManager.LoadScene(mainMenuScene);
    }

    private void PrepareForSceneChange()
    {
        Time.timeScale = 1f;

        if (GameBootstrapper.Instance == null)
        {
            Debug.LogWarning("GameBootstrapper instance could not be found.");
            return;
        }

        GameBootstrapper.Instance.PlayerCharacterSession
            ?.DiscardUnsavedXP();

        GameBootstrapper.Instance.LevelCollectableSession
            ?.Clear();
    }
}
