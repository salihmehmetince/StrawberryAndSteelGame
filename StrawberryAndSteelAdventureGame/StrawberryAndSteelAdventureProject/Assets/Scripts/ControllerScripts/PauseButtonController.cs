
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class PauseButtonController : MonoBehaviour
{
    [Header("Pause Panel")]
    [SerializeField] private GameObject pausePanel;

    private Button pauseButton;

    private void Awake()
    {
        pauseButton = GetComponent<Button>();
        pauseButton.onClick.AddListener(PauseGame);
    }

    private void OnDestroy()
    {
        if (pauseButton != null)
            pauseButton.onClick.RemoveListener(PauseGame);
    }

    private void PauseGame()
    {
        if (pausePanel == null)
            return;

        pausePanel.SetActive(true);
        Time.timeScale = 0f;
    }
}
