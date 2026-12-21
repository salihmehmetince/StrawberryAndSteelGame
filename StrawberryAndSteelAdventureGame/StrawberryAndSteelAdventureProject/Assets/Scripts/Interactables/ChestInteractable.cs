using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ChestInteractable : MonoBehaviour
{
    [SerializeField, Min(1)] private int minCoins = 1;
    [SerializeField, Min(1)] private int maxCoins = 5;
    [SerializeField, Min(1)] private int minDiamonds = 1;
    [SerializeField, Min(1)] private int maxDiamonds = 2;
    [SerializeField] private Animator animator;
    [SerializeField] private AnimationClip openAnimation;
    [SerializeField] private Transform lootSpawnPoint;
    [SerializeField] private CoinCollectionController coinPrefab;
    [SerializeField] private DiamondCollectionController diamondPrefab;
    [SerializeField] private AudioClip openSound;
    [SerializeField, Min(0.1f)] private float spawnSpread = 1.25f;
    [SerializeField, Min(0f)] private float spawnHeight = 1.1f;

    private bool playerInRange;
    private bool isOpened;

    private void Reset()
    {
        Collider2D trigger = GetComponent<Collider2D>();
        if (trigger != null) trigger.isTrigger = true;
        animator = GetComponentInChildren<Animator>();
    }

    private void OnValidate()
    {
        maxCoins = Mathf.Max(minCoins, maxCoins);
        maxDiamonds = Mathf.Max(minDiamonds, maxDiamonds);
    }

    private void Update()
    {
        if (!playerInRange || isOpened) return;

        PlayerInputHandler input = FindPlayerInput();
        if (input != null && input.ConsumeInteract()) OpenChest();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other)) playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (IsPlayer(other)) playerInRange = false;
    }

    private void OpenChest()
    {
        if (isOpened) return;
        isOpened = true;

        int coinCount = Random.Range(minCoins, maxCoins + 1);
        int diamondCount = Random.Range(minDiamonds, maxDiamonds + 1);

        GameBootstrapper bootstrapper = GameBootstrapper.Instance;
        if (bootstrapper != null && bootstrapper.LevelCollectableSession != null)
        {
            for (int i = 0; i < coinCount; i++) bootstrapper.LevelCollectableSession.AddCoin();
            for (int i = 0; i < diamondCount; i++) bootstrapper.LevelCollectableSession.AddDiamond();
            CollectablePanelController.Instance?.RefreshCounts();
        }

        if (animator != null)
        {
            if (openAnimation != null) animator.Play(openAnimation.name, 0, 0f);
            else animator.Play("Open", 0, 0f);
        }

        if (openSound != null)
        {
            float volume = 1f;
            if (bootstrapper != null)
            {
                GameSettings settings = bootstrapper.GameSettingsService?.GetSettings();
                if (settings != null) volume = Mathf.Clamp01(settings.AudioLevel);
            }
            AudioSource.PlayClipAtPoint(openSound, transform.position, volume);
        }

        SpawnLootVisuals(coinCount, diamondCount);
    }

    private void SpawnLootVisuals(int coinCount, int diamondCount)
    {
        Transform origin = lootSpawnPoint != null ? lootSpawnPoint : transform;
        SpawnPrefab(coinPrefab, coinCount, origin.position, true);
        SpawnPrefab(diamondPrefab, diamondCount, origin.position, false);
    }

    private void SpawnPrefab<T>(T prefab, int count, Vector3 origin, bool isCoin) where T : MonoBehaviour
    {
        if (prefab == null) return;

        for (int i = 0; i < count; i++)
        {
            float normalized = count == 1 ? 0f : (float)i / (count - 1) - 0.5f;
            Vector3 position = origin + new Vector3(normalized * spawnSpread, spawnHeight + (i % 2) * 0.12f, 0f);
            T instance = Instantiate(prefab, position, Quaternion.identity);

            if (isCoin)
            {
                CoinCollectionController collection = instance as CoinCollectionController;
                if (collection != null) collection.enabled = false;
            }
            else
            {
                DiamondCollectionController collection = instance as DiamondCollectionController;
                if (collection != null) collection.enabled = false;
            }

            Destroy(instance.gameObject, 2.5f);
        }
    }

    private bool IsPlayer(Collider2D other)
    {
        return other.CompareTag("Player") ||
            other.transform.root.CompareTag("Player") ||
            (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player"));
    }

    private PlayerInputHandler FindPlayerInput()
    {
        if (!playerInRange) return null;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return null;
        return player.GetComponent<PlayerInputHandler>() ??
            player.GetComponentInChildren<PlayerInputHandler>() ??
            player.GetComponentInParent<PlayerInputHandler>();
    }
}
