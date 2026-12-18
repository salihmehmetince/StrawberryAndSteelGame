
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class LevelSelectionMainMenuButtonController : MonoBehaviour
{
    [Header("Scene Name")]
    [SerializeField] private string mainMenuScene = "MainMenuScene";

    private Button mainMenuButton;
    private bool isTransitioning;

    private void Awake()
    {
        mainMenuButton = GetComponent<Button>();
        mainMenuButton.onClick.AddListener(GoToMainMenu);
    }

    private void OnDestroy()
    {
        if (mainMenuButton != null)
            mainMenuButton.onClick.RemoveListener(GoToMainMenu);
    }

    private void GoToMainMenu()
    {
        if (isTransitioning)
            return;

        isTransitioning = true;
        Time.timeScale = 1f;

        SceneManager.LoadScene(mainMenuScene);
    }
}
