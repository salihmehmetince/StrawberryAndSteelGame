
using UnityEngine;
using UnityEngine.Video;
using UnityEngine.UI;
using TMPro;

public class Act1VideoManager : MonoBehaviour
{
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private RawImage videoDisplay;
    [SerializeField] private TextMeshProUGUI storyText;
    [SerializeField] private Button continueButton;
    [SerializeField] private ActStoryData actStoryData;
    [SerializeField] private AudioSource backgroundMusic;

    [SerializeField] private string firstLevelSceneName = "Level1Scene";

    private int currentVideoIndex;

    private void Start()
    {
        ApplyMusicVolume();

        videoPlayer.targetTexture = new RenderTexture(
            (int)videoDisplay.rectTransform.rect.width,
            (int)videoDisplay.rectTransform.rect.height,
            0
        );

        videoDisplay.texture = videoPlayer.targetTexture;

        currentVideoIndex = 0;

        ShowCurrentStoryPart();

        continueButton.onClick.AddListener(NextVideo);
    }

    private void ApplyMusicVolume()
    {
        GameSettingsService gameSettingsService =
            GameBootstrapper.Instance.GameSettingsService;

        GameSettings settings = gameSettingsService.GetSettings();

        if (settings == null)
        {
            gameSettingsService.EnsureDefaultSettings();
            settings = gameSettingsService.GetSettings();
        }

        if (settings != null)
            backgroundMusic.volume = Mathf.Clamp01(settings.MusicLevel);
    }

    private void ShowCurrentStoryPart()
    {
        if (currentVideoIndex >= actStoryData.storyParts.Length)
        {
            backgroundMusic.Stop();

            SceneTransitionManager transitionManager =
                SceneTransitionManager.Instance;

            if (transitionManager == null)
            {
                Debug.LogError(
                    "SceneTransitionManager bulunamadı. " +
                    "LoadingScene üzerinden Level1'e geçiş yapılamadı."
                );
                return;
            }

            transitionManager.LoadScene(firstLevelSceneName);
            return;
        }

        ActStoryData.StoryPart storyPart =
            actStoryData.storyParts[currentVideoIndex];

        storyText.text = storyPart.storyText;

        videoPlayer.Stop();
        videoPlayer.clip = storyPart.video;
        videoPlayer.Play();

        backgroundMusic.Stop();
        backgroundMusic.clip = storyPart.backgroundMusic;
        backgroundMusic.Play();
    }

    private void NextVideo()
    {
        currentVideoIndex++;
        ShowCurrentStoryPart();
    }

    private void OnDestroy()
    {
        continueButton.onClick.RemoveListener(NextVideo);
    }
}
