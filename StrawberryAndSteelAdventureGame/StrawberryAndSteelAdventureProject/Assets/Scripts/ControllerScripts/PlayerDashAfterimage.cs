
using System.Collections;
using UnityEngine;

public class PlayerDashAfterimage : MonoBehaviour
{
    [Header("Afterimage Settings")]
    [SerializeField] private int afterimageCount = 3;
    [SerializeField] private float spawnInterval = 0.07f;
    [SerializeField] private float fadeDuration = 0.18f;
    [SerializeField] private float initialAlpha = 0.55f;

    private SpriteRenderer sourceRenderer;

    private SpriteRenderer[] afterimageRenderers;
    private Coroutine[] fadeCoroutines;

    private int currentIndex;
    private bool isActive;
    private float spawnTimer;

    private void Awake()
    {
        sourceRenderer = GetComponentInChildren<SpriteRenderer>();

        if (sourceRenderer == null)
        {
            Debug.LogError(
                "PlayerDashAfterimage: SpriteRenderer not found."
            );
            enabled = false;
            return;
        }

        afterimageRenderers = new SpriteRenderer[afterimageCount];
        fadeCoroutines = new Coroutine[afterimageCount];

        for (int i = 0; i < afterimageCount; i++)
        {
            GameObject ghost = new GameObject(
                "DashAfterimage_" + i
            );

            SpriteRenderer ghostRenderer =
                ghost.AddComponent<SpriteRenderer>();

            ghostRenderer.enabled = false;

            afterimageRenderers[i] = ghostRenderer;
        }
    }

    private void Update()
    {
        if (!isActive)
            return;

        spawnTimer -= Time.deltaTime;

        if (spawnTimer <= 0f)
        {
            SpawnAfterimage();
            spawnTimer = spawnInterval;
        }
    }

    public void StartAfterimages()
    {
        if (sourceRenderer == null)
            return;

        isActive = true;
        spawnTimer = 0f;
    }

    public void StopAfterimages()
    {
        isActive = false;
    }

    private void SpawnAfterimage()
    {
        if (sourceRenderer == null || sourceRenderer.sprite == null)
            return;

        int index = currentIndex;

        if (fadeCoroutines[index] != null)
        {
            StopCoroutine(fadeCoroutines[index]);
            fadeCoroutines[index] = null;
        }

        SpriteRenderer ghostRenderer =
            afterimageRenderers[index];

        Transform sourceTransform = sourceRenderer.transform;
        Transform ghostTransform = ghostRenderer.transform;

        ghostTransform.SetPositionAndRotation(
            sourceTransform.position,
            sourceTransform.rotation
        );

        ghostTransform.localScale =
            sourceTransform.lossyScale;

        ghostRenderer.sprite = sourceRenderer.sprite;
        ghostRenderer.flipX = sourceRenderer.flipX;
        ghostRenderer.flipY = sourceRenderer.flipY;
        ghostRenderer.sortingLayerID = sourceRenderer.sortingLayerID;
        ghostRenderer.sortingOrder = sourceRenderer.sortingOrder - 1;
        ghostRenderer.sharedMaterial = sourceRenderer.sharedMaterial;
        ghostRenderer.maskInteraction = sourceRenderer.maskInteraction;

        Color color = sourceRenderer.color;
        color.a *= initialAlpha;

        ghostRenderer.color = color;
        ghostRenderer.enabled = true;

        fadeCoroutines[index] = StartCoroutine(
            FadeAfterimage(index, color)
        );

        currentIndex = (currentIndex + 1) % afterimageCount;
    }

    private IEnumerator FadeAfterimage(
        int index,
        Color initialColor)
    {
        SpriteRenderer ghostRenderer =
            afterimageRenderers[index];

        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;

            float alpha = 1f - Mathf.Clamp01(
                elapsed / fadeDuration
            );

            Color color = initialColor;
            color.a = initialColor.a * alpha;

            ghostRenderer.color = color;

            yield return null;
        }

        ghostRenderer.enabled = false;
        fadeCoroutines[index] = null;
    }

    private void OnDestroy()
    {
        if (afterimageRenderers == null)
            return;

        foreach (SpriteRenderer ghost in afterimageRenderers)
        {
            if (ghost != null)
                Destroy(ghost.gameObject);
        }
    }
}
