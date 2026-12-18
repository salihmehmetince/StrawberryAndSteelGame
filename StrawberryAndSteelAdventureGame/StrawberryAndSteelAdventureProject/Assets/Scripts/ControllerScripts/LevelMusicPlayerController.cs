
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class LevelMusicPlayerController : MonoBehaviour
{
    [Header("Level Music")]
    [SerializeField] private AudioClip[] musicClips = new AudioClip[10];

    private AudioSource audioSource;

    private int lastPlayedIndex = -1;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
    }

    private void Start()
    {
        LoadMusicVolume();
        PlayRandomMusic();
    }

    private void Update()
    {
        if (musicClips == null || musicClips.Length == 0)
            return;

        if (!audioSource.isPlaying && audioSource.clip != null)
        {
            PlayRandomMusic();
        }
    }

    private void LoadMusicVolume()
    {
        if (GameBootstrapper.Instance == null)
        {
            Debug.LogError("GameBootstrapper instance could not be found.");
            return;
        }

        GameSettingsService gameSettingsService =
            GameBootstrapper.Instance.GameSettingsService;

        if (gameSettingsService == null)
        {
            Debug.LogError("GameSettingsService could not be found.");
            return;
        }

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

        SetMusicVolume(settings.MusicLevel);
    }

    public void SetMusicVolume(float volume)
    {
        if (audioSource == null)
            return;

        audioSource.volume = Mathf.Clamp01(volume);
    }

    private void PlayRandomMusic()
    {
        if (musicClips == null || musicClips.Length == 0)
            return;

        int validCount = 0;

        for (int i = 0; i < musicClips.Length; i++)
        {
            if (musicClips[i] != null)
                validCount++;
        }

        if (validCount == 0)
        {
            Debug.LogWarning("Bu seviyeye herhangi bir müzik eklenmemiþ.");
            return;
        }

        int selectedIndex;

        do
        {
            selectedIndex = Random.Range(0, musicClips.Length);
        }
        while (
            musicClips[selectedIndex] == null ||
            (validCount > 1 && selectedIndex == lastPlayedIndex)
        );

        lastPlayedIndex = selectedIndex;

        audioSource.clip = musicClips[selectedIndex];
        audioSource.Play();
    }
}
