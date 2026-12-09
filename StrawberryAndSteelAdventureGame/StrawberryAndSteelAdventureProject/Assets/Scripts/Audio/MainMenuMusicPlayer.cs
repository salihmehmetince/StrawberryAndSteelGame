
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MainMenuMusicPlayer : MonoBehaviour
{
    [Header("Background Music")]
    [SerializeField] private AudioClip[] musicClips;

    [Header("Exit Panel Music")]
    [SerializeField] private AudioClip[] exitMusicClips;

    private AudioSource audioSource;
    private int[] musicOrder;
    private int currentMusicIndex;
    private int lastMusicIndex = -1;
    private int lastExitMusicIndex = -1;

    private bool isPlayingExitMusic;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
    }

    private void Start()
    {
        LoadMusicVolume();

        if (musicClips == null || musicClips.Length == 0)
        {
            Debug.LogWarning("Herhangi bir ana menü müziði eklenmemiþ.");
            return;
        }

        CreateMusicOrder();
        PlayNextMusic();
    }

    private void Update()
    {
        if (isPlayingExitMusic)
            return;

        if (musicClips == null || musicClips.Length == 0)
            return;

        if (!audioSource.isPlaying && audioSource.clip != null)
        {
            PlayNextMusic();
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
        audioSource.volume = Mathf.Clamp01(volume);
    }

    private void CreateMusicOrder()
    {
        musicOrder = new int[musicClips.Length];

        for (int i = 0; i < musicOrder.Length; i++)
        {
            musicOrder[i] = i;
        }

        // Fisher-Yates karýþtýrma algoritmasý.
        for (int i = musicOrder.Length - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            int temp = musicOrder[i];
            musicOrder[i] = musicOrder[randomIndex];
            musicOrder[randomIndex] = temp;
        }

        currentMusicIndex = 0;

        // Yeni turun ilk müziði, önceki turun son müziði olmasýn.
        if (musicOrder.Length > 1 &&
            musicOrder[0] == lastMusicIndex)
        {
            int temp = musicOrder[0];
            musicOrder[0] = musicOrder[1];
            musicOrder[1] = temp;
        }
    }

    private void PlayNextMusic()
    {
        if (currentMusicIndex >= musicOrder.Length)
        {
            CreateMusicOrder();
        }

        int selectedIndex = musicOrder[currentMusicIndex];
        currentMusicIndex++;

        AudioClip selectedMusic = musicClips[selectedIndex];

        if (selectedMusic == null)
        {
            PlayNextMusic();
            return;
        }

        lastMusicIndex = selectedIndex;

        audioSource.clip = selectedMusic;
        audioSource.Play();
    }

    public void PlayExitPanelMusic()
    {
        if (exitMusicClips == null || exitMusicClips.Length == 0)
        {
            Debug.LogWarning("Exit Panel için herhangi bir müzik eklenmemiþ.");
            return;
        }

        int selectedIndex = GetRandomExitMusicIndex();

        if (selectedIndex == -1)
        {
            Debug.LogWarning("Exit Panel müzik listesindeki tüm klipler boþ.");
            return;
        }

        isPlayingExitMusic = true;

        audioSource.Stop();
        audioSource.clip = exitMusicClips[selectedIndex];
        audioSource.Play();

        lastExitMusicIndex = selectedIndex;
    }

    private int GetRandomExitMusicIndex()
    {
        int validCount = 0;

        for (int i = 0; i < exitMusicClips.Length; i++)
        {
            if (exitMusicClips[i] != null)
                validCount++;
        }

        if (validCount == 0)
            return -1;

        int selectedIndex;

        do
        {
            selectedIndex = Random.Range(0, exitMusicClips.Length);
        }
        while (exitMusicClips[selectedIndex] == null ||
               (validCount > 1 && selectedIndex == lastExitMusicIndex));

        return selectedIndex;
    }

    public void ResumeMainMenuMusic()
    {
        if (!isPlayingExitMusic)
            return;

        isPlayingExitMusic = false;
        audioSource.Stop();
        PlayNextMusic();
    }
}
