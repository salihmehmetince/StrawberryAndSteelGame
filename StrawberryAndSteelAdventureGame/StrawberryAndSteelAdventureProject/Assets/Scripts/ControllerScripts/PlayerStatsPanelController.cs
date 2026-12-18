
using UnityEngine;

public class PlayerStatsPanelController : MonoBehaviour
{
    private GameSettingsService gameSettingsService;

    private void Start()
    {
        if (GameBootstrapper.Instance == null)
        {
            Debug.LogError("GameBootstrapper instance could not be found.");
            gameObject.SetActive(false);
            return;
        }

        gameSettingsService =
            GameBootstrapper.Instance.GameSettingsService;

        if (gameSettingsService == null)
        {
            Debug.LogError("GameSettingsService could not be found.");
            gameObject.SetActive(false);
            return;
        }

        ApplySettings();
    }

    private void ApplySettings()
    {
        GameSettings settings = gameSettingsService.GetSettings();

        if (settings == null)
        {
            gameSettingsService.EnsureDefaultSettings();
            settings = gameSettingsService.GetSettings();
        }

        if (settings == null)
        {
            gameObject.SetActive(false);
            return;
        }

        ApplyVisibility(settings.ShowStats);
    }

    public void ApplyVisibility(bool showStats)
    {
        gameObject.SetActive(showStats);
    }
}
