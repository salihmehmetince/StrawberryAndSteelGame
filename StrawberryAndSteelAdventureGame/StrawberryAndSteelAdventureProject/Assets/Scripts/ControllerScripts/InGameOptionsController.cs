
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InGameOptionsController : MonoBehaviour
{
    [Header("Settings Panel")]
    [SerializeField] private GameObject settingsPanel;

    [Header("Buttons")]
    [SerializeField] private Button saveButton;
    [SerializeField] private Button backButton;

    [Header("Audio Settings")]
    [SerializeField] private Slider audioSlider;
    [SerializeField] private TMP_Text audioValueText;

    [Header("Music Settings")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private TMP_Text musicValueText;

    [Header("Sensitivity Settings")]
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private TMP_Text sensitivityValueText;

    [Header("Show Stats")]
    [SerializeField] private Toggle showStatsToggle;

    [Header("Player Stats Panel")]
    [SerializeField] private PlayerStatsPanelController playerStatsPanel;

    private GameSettingsService gameSettingsService;
    private LevelMusicPlayerController levelMusicPlayer;

    private bool isInitialized;

    private void Awake()
    {
        if (saveButton != null)
            saveButton.onClick.AddListener(SaveSettings);

        if (backButton != null)
            backButton.onClick.AddListener(CloseSettingsPanel);

        if (audioSlider != null)
            audioSlider.onValueChanged.AddListener(UpdateAudioValueText);

        if (musicSlider != null)
            musicSlider.onValueChanged.AddListener(UpdateMusicValueText);

        if (sensitivitySlider != null)
            sensitivitySlider.onValueChanged.AddListener(UpdateSensitivityValueText);

        if (showStatsToggle != null)
            showStatsToggle.onValueChanged.AddListener(UpdateShowStats);
    }

    private void Start()
    {
        if (GameBootstrapper.Instance == null)
        {
            Debug.LogError("GameBootstrapper instance could not be found.");
            enabled = false;
            return;
        }

        gameSettingsService =
            GameBootstrapper.Instance.GameSettingsService;

        if (gameSettingsService == null)
        {
            Debug.LogError("GameSettingsService could not be found.");
            enabled = false;
            return;
        }

        levelMusicPlayer =
            FindFirstObjectByType<LevelMusicPlayerController>();

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        isInitialized = true;
    }

    private void OnDestroy()
    {
        if (saveButton != null)
            saveButton.onClick.RemoveListener(SaveSettings);

        if (backButton != null)
            backButton.onClick.RemoveListener(CloseSettingsPanel);

        if (audioSlider != null)
            audioSlider.onValueChanged.RemoveListener(UpdateAudioValueText);

        if (musicSlider != null)
            musicSlider.onValueChanged.RemoveListener(UpdateMusicValueText);

        if (sensitivitySlider != null)
            sensitivitySlider.onValueChanged.RemoveListener(UpdateSensitivityValueText);

        if (showStatsToggle != null)
            showStatsToggle.onValueChanged.RemoveListener(UpdateShowStats);
    }

    public void OpenSettingsPanel()
    {
        if (!isInitialized)
            return;

        LoadSettings();

        if (settingsPanel != null)
            settingsPanel.SetActive(true);
    }

    private void CloseSettingsPanel()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);
    }

    private void LoadSettings()
    {
        GameSettings settings = gameSettingsService.GetSettings();

        if (settings == null)
        {
            Debug.LogWarning("Game settings not found. Creating default settings.");

            if (!gameSettingsService.EnsureDefaultSettings())
            {
                Debug.LogError("Default game settings could not be created.");
                return;
            }

            settings = gameSettingsService.GetSettings();
        }

        if (settings == null)
        {
            Debug.LogError("Game settings could not be loaded.");
            return;
        }

        if (audioSlider != null)
        {
            audioSlider.SetValueWithoutNotify(settings.AudioLevel);
            UpdateAudioValueText(audioSlider.value);
        }

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(settings.MusicLevel);
            UpdateMusicValueText(musicSlider.value);
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.SetValueWithoutNotify(settings.Sensitivity);
            UpdateSensitivityValueText(sensitivitySlider.value);
        }

        if (showStatsToggle != null)
            showStatsToggle.SetIsOnWithoutNotify(settings.ShowStats);

        ApplyAudioVolume(settings.AudioLevel);
        ApplyMusicVolume(settings.MusicLevel);
        ApplyShowStats(settings.ShowStats);
    }

    private void SaveSettings()
    {
        if (gameSettingsService == null)
            return;

        if (audioSlider == null ||
            musicSlider == null ||
            sensitivitySlider == null ||
            showStatsToggle == null)
        {
            Debug.LogError("Settings UI references are incomplete.");
            return;
        }

        bool result = gameSettingsService.UpdateSettings(
            audioSlider.value,
            musicSlider.value,
            sensitivitySlider.value,
            showStatsToggle.isOn
        );

        if (!result)
        {
            Debug.LogError("Game settings could not be saved.");
            return;
        }

        ApplyAudioVolume(audioSlider.value);
        ApplyMusicVolume(musicSlider.value);
        ApplyShowStats(showStatsToggle.isOn);

        Debug.Log("Game settings saved successfully.");
    }

    private void ApplyAudioVolume(float volume)
    {
        if (MainMenuAudioController.Instance != null)
        {
            MainMenuAudioController.Instance.SetAudioVolume(volume);
        }
    }

    private void ApplyMusicVolume(float volume)
    {
        if (levelMusicPlayer != null)
        {
            levelMusicPlayer.SetMusicVolume(volume);
        }
    }

    private void ApplyShowStats(bool showStats)
    {
        if (playerStatsPanel != null)
        {
            playerStatsPanel.ApplyVisibility(showStats);
        }
    }

    private void UpdateShowStats(bool value)
    {
        if (!isInitialized)
            return;

        ApplyShowStats(value);
    }

    private void UpdateAudioValueText(float value)
    {
        if (audioValueText != null)
            audioValueText.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    private void UpdateMusicValueText(float value)
    {
        if (musicValueText != null)
            musicValueText.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    private void UpdateSensitivityValueText(float value)
    {
        if (sensitivityValueText != null)
            sensitivityValueText.text = Mathf.RoundToInt(value * 100f) + "%";
    }
}
