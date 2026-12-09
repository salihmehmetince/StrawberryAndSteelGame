
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class MainMenuExitController : MonoBehaviour
{
    [Header("Exit Panel")]
    [SerializeField] private GameObject GameExitPanel;

    [Header("Buttons")]
    [SerializeField] private Button ExitButton;
    [SerializeField] private Button ConfirmExitButton;
    [SerializeField] private Button CancelButton;

    [Header("Character Definitions")]
    [SerializeField] private ExitCharacterDefinition[] ExitCharacters;

    [Header("Video")]
    [SerializeField] private VideoPlayer VideoDisplay;
    [SerializeField] private RawImage VideoRawImage;

    [Header("Character UI")]
    [SerializeField] private Image CharacterIcon;
    [SerializeField] private TMP_Text BriefText;
    [SerializeField] private TMP_Text CharacterNameText;
    [SerializeField] private TMP_Text SpeechText;

    [Header("Dialogue Settings")]
    [SerializeField] private float MessageChangeInterval = 2f;
    [SerializeField] private float TransitionDuration = 0.25f;

    [Header("Music")]
    [SerializeField] private MainMenuMusicPlayer MusicPlayer;

    private ExitCharacterDefinition lastSelectedCharacter;
    private RenderTexture videoRenderTexture;

    private Coroutine farewellCoroutine;
    private int currentFarewellMessageIndex = -1;

    private void Awake()
    {
        RegisterButtonEvents();

        GameExitPanel.SetActive(false);

        VideoDisplay.playOnAwake = false;
        VideoDisplay.isLooping = true;
        VideoDisplay.waitForFirstFrame = true;
        VideoDisplay.aspectRatio = VideoAspectRatio.FitInside;

        VideoDisplay.prepareCompleted += OnVideoPrepared;
    }

    private void Start()
    {
        int width = Mathf.Max(
            1,
            Mathf.RoundToInt(VideoRawImage.rectTransform.rect.width)
        );

        int height = Mathf.Max(
            1,
            Mathf.RoundToInt(VideoRawImage.rectTransform.rect.height)
        );

        videoRenderTexture = new RenderTexture(width, height, 0);
        videoRenderTexture.Create();

        VideoDisplay.targetTexture = videoRenderTexture;
        VideoRawImage.texture = videoRenderTexture;
    }

    private void OnDestroy()
    {
        if (VideoDisplay != null)
            VideoDisplay.prepareCompleted -= OnVideoPrepared;

        if (videoRenderTexture != null)
        {
            videoRenderTexture.Release();
            Destroy(videoRenderTexture);
        }
    }

    private void RegisterButtonEvents()
    {
        ExitButton.onClick.AddListener(OpenExitPanel);
        ConfirmExitButton.onClick.AddListener(ExitGame);
        CancelButton.onClick.AddListener(CloseExitPanel);
    }

    private void OpenExitPanel()
    {
        GameExitPanel.SetActive(true);

        if (MusicPlayer != null)
            MusicPlayer.PlayExitPanelMusic();

        SelectRandomCharacter();
    }

    private void CloseExitPanel()
    {
        StopFarewellCoroutine();

        VideoDisplay.Stop();
        VideoDisplay.clip = null;

        GameExitPanel.SetActive(false);

        if (MusicPlayer != null)
            MusicPlayer.ResumeMainMenuMusic();
    }

    private void SelectRandomCharacter()
    {
        if (ExitCharacters == null || ExitCharacters.Length == 0)
        {
            Debug.LogError("No ExitCharacterDefinition assigned.");
            return;
        }

        List<ExitCharacterDefinition> availableCharacters =
            new List<ExitCharacterDefinition>();

        foreach (ExitCharacterDefinition character in ExitCharacters)
        {
            if (character != null && character != lastSelectedCharacter)
                availableCharacters.Add(character);
        }

        if (availableCharacters.Count == 0)
        {
            foreach (ExitCharacterDefinition character in ExitCharacters)
            {
                if (character != null)
                    availableCharacters.Add(character);
            }
        }

        if (availableCharacters.Count == 0)
        {
            Debug.LogError("No valid exit characters found.");
            return;
        }

        int randomIndex = Random.Range(0, availableCharacters.Count);

        ExitCharacterDefinition selectedCharacter =
            availableCharacters[randomIndex];

        lastSelectedCharacter = selectedCharacter;

        UpdateCharacterUI(selectedCharacter);
        PlayCharacterVideo(selectedCharacter);
        SelectRandomFarewellMessage(selectedCharacter);

        StopFarewellCoroutine();

        farewellCoroutine =
            StartCoroutine(AnimateFarewellMessages(selectedCharacter));
    }

    private void UpdateCharacterUI(ExitCharacterDefinition character)
    {
        BriefText.text =
            $"A LITTLE MOMENT WITH {character.CharacterName.ToUpper()}";

        CharacterNameText.text = character.CharacterName;

        CharacterIcon.sprite = character.CharacterIcon;
        CharacterIcon.enabled = character.CharacterIcon != null;
    }

    private void PlayCharacterVideo(ExitCharacterDefinition character)
    {
        VideoDisplay.Stop();
        VideoDisplay.clip = null;

        if (character.ExitVideo == null)
        {
            Debug.LogWarning(
                $"{character.CharacterName} için VideoClip atanmamýþ."
            );
            return;
        }

        VideoDisplay.clip = character.ExitVideo;
        VideoDisplay.Prepare();
    }

    private void OnVideoPrepared(VideoPlayer videoPlayer)
    {
        if (!GameExitPanel.activeInHierarchy || videoPlayer.clip == null)
            return;

        videoPlayer.Play();
    }

    private void SelectRandomFarewellMessage(
        ExitCharacterDefinition character)
    {
        string[] messages = character.FarewellMessages;

        currentFarewellMessageIndex = -1;

        if (messages == null || messages.Length == 0)
        {
            SpeechText.text = string.Empty;
            return;
        }

        currentFarewellMessageIndex = Random.Range(0, messages.Length);

        SpeechText.text = messages[currentFarewellMessageIndex];
        SpeechText.CrossFadeAlpha(1f, 0f, true);
    }

    private IEnumerator AnimateFarewellMessages(
        ExitCharacterDefinition character)
    {
        string[] messages = character.FarewellMessages;

        if (messages == null || messages.Length <= 1)
            yield break;

        while (GameExitPanel.activeInHierarchy)
        {
            yield return new WaitForSeconds(MessageChangeInterval);

            SpeechText.CrossFadeAlpha(
                0f,
                TransitionDuration,
                true
            );

            yield return new WaitForSeconds(TransitionDuration);

            int nextIndex;

            do
            {
                nextIndex = Random.Range(0, messages.Length);
            }
            while (nextIndex == currentFarewellMessageIndex);

            currentFarewellMessageIndex = nextIndex;

            SpeechText.text = messages[nextIndex];

            SpeechText.CrossFadeAlpha(
                1f,
                TransitionDuration,
                true
            );
        }
    }

    private void StopFarewellCoroutine()
    {
        if (farewellCoroutine != null)
        {
            StopCoroutine(farewellCoroutine);
            farewellCoroutine = null;
        }

        if (SpeechText != null)
            SpeechText.CrossFadeAlpha(1f, 0f, true);
    }

    private void ExitGame()
    {
        StopFarewellCoroutine();

        VideoDisplay.Stop();

        Application.Quit();
    }
}
