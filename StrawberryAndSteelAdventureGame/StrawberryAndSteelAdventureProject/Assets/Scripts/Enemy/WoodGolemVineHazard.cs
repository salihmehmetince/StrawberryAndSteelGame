using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Ground-erupting thorny vine hazard summoned by WoodGolem's special attack.
/// Uses procedural placeholder sprites when custom sprites are not assigned.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public sealed class WoodGolemVineHazard : MonoBehaviour
{
    [Header("Visuals (Optional — procedural placeholder used if empty)")]
    [SerializeField] private SpriteRenderer vineRenderer;
    [SerializeField] private SpriteRenderer telegraphRenderer;
    [SerializeField] private Sprite customVineSprite;
    [SerializeField] private Sprite customTelegraphSprite;
    [SerializeField] private GameObject optionalImpactEffectPrefab;

    [Header("Optional Audio")]
    [SerializeField] private AudioClip eruptAudioClip;
    [SerializeField, Range(0f, 1f)] private float eruptAudioVolume = 0.8f;

    [Header("Timing")]
    [SerializeField, Min(0.05f)] private float telegraphDuration = 0.65f;
    [SerializeField, Min(0.05f)] private float eruptDuration = 0.18f;
    [SerializeField, Min(0.05f)] private float activeDuration = 0.45f;
    [SerializeField, Min(0.05f)] private float retractDuration = 0.35f;

    [Header("Dimensions & Colors")]
    [SerializeField] private float vineWidth = 0.9f;
    [SerializeField] private float vineHeight = 2.4f;
    [SerializeField] private Color telegraphColor = new Color(0.28f, 0.9f, 0.25f, 0.85f);
    [SerializeField] private Color vineTint = Color.white;

    private BoxCollider2D hazardCollider;
    private int damage;
    private float startDelay;
    private bool initialized;
    private bool isHazardActive;
    private bool hasHitPlayer;
    private Vector2 sourcePosition;
    private Action<int, Vector2> onPlayerHit;

    private Texture2D proceduralVineTexture;
    private Sprite proceduralVineSprite;
    private Texture2D proceduralTelegraphTexture;
    private Sprite proceduralTelegraphSprite;

    private void Awake()
    {
        hazardCollider = GetComponent<BoxCollider2D>();
        hazardCollider.isTrigger = true;
        hazardCollider.enabled = false;
        hazardCollider.size = new Vector2(vineWidth * 0.78f, vineHeight * 0.9f);
        hazardCollider.offset = new Vector2(0f, vineHeight * 0.45f);

        SetupVisuals();
    }

    public void Initialize(
        int hazardDamage,
        Vector2 originPosition,
        float delayBeforeStart,
        Action<int, Vector2> hitCallback)
    {
        if (initialized)
            return;

        initialized = true;
        damage = Mathf.Max(1, hazardDamage);
        sourcePosition = originPosition;
        startDelay = Mathf.Max(0f, delayBeforeStart);
        onPlayerHit = hitCallback;

        StartCoroutine(RunSequence());
    }

    private void Start()
    {
        // Support standalone preview testing in a scene even without Initialize().
        if (!initialized)
            StartCoroutine(RunSequence());
    }

    private void SetupVisuals()
    {
        if (vineRenderer == null)
        {
            Transform vineChild = transform.Find("VineVisual");
            if (vineChild != null)
                vineRenderer = vineChild.GetComponent<SpriteRenderer>();
        }

        if (telegraphRenderer == null)
        {
            Transform telegraphChild = transform.Find("TelegraphVisual");
            if (telegraphChild != null)
                telegraphRenderer = telegraphChild.GetComponent<SpriteRenderer>();
        }

        if (vineRenderer != null)
        {
            if (customVineSprite != null)
            {
                vineRenderer.sprite = customVineSprite;
            }
            else
            {
                proceduralVineSprite = CreatePlaceholderVineSprite(out proceduralVineTexture);
                vineRenderer.sprite = proceduralVineSprite;
            }

            vineRenderer.color = vineTint;
            vineRenderer.enabled = false;
            vineRenderer.transform.localPosition = Vector3.zero;
            vineRenderer.transform.localScale = new Vector3(vineWidth, 0f, 1f);
        }

        if (telegraphRenderer != null)
        {
            if (customTelegraphSprite != null)
            {
                telegraphRenderer.sprite = customTelegraphSprite;
            }
            else
            {
                proceduralTelegraphSprite = CreatePlaceholderTelegraphSprite(out proceduralTelegraphTexture);
                telegraphRenderer.sprite = proceduralTelegraphSprite;
            }

            telegraphRenderer.color = new Color(telegraphColor.r, telegraphColor.g, telegraphColor.b, 0f);
            telegraphRenderer.enabled = false;
            telegraphRenderer.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            telegraphRenderer.transform.localScale = new Vector3(vineWidth * 1.45f, 0.25f, 1f);
        }
    }

    private IEnumerator RunSequence()
    {
        if (startDelay > 0f)
            yield return new WaitForSeconds(startDelay);

        // Phase 1: Telegraph pulse on ground so player can react and dodge.
        if (telegraphRenderer != null)
            telegraphRenderer.enabled = true;

        float elapsed = 0f;
        while (elapsed < telegraphDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / telegraphDuration);

            if (telegraphRenderer != null)
            {
                float pulse = Mathf.PingPong(t * 6f, 1f);
                float alpha = Mathf.Lerp(0.35f, telegraphColor.a, pulse) * Mathf.Clamp01(t * 2.5f);
                telegraphRenderer.color = new Color(telegraphColor.r, telegraphColor.g, telegraphColor.b, alpha);
                float widthScale = vineWidth * Mathf.Lerp(0.75f, 1.55f, t);
                telegraphRenderer.transform.localScale = new Vector3(widthScale, Mathf.Lerp(0.16f, 0.28f, t), 1f);
            }

            yield return null;
        }

        if (eruptAudioClip != null)
            AudioSource.PlayClipAtPoint(eruptAudioClip, transform.position, eruptAudioVolume);

        if (optionalImpactEffectPrefab != null)
            Instantiate(optionalImpactEffectPrefab, transform.position, Quaternion.identity);

        // Phase 2: Fast eruption upward out of the ground.
        isHazardActive = true;
        if (hazardCollider != null)
            hazardCollider.enabled = true;

        if (vineRenderer != null)
        {
            vineRenderer.enabled = true;
            vineRenderer.color = vineTint;
        }

        elapsed = 0f;
        while (elapsed < eruptDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / eruptDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            float overshoot = eased + Mathf.Sin(t * Mathf.PI) * 0.14f;

            if (vineRenderer != null)
                vineRenderer.transform.localScale = new Vector3(vineWidth, vineHeight * overshoot, 1f);

            if (telegraphRenderer != null)
            {
                float fade = 1f - t;
                telegraphRenderer.color = new Color(telegraphColor.r, telegraphColor.g, telegraphColor.b, telegraphColor.a * fade);
            }

            yield return null;
        }

        if (telegraphRenderer != null)
            telegraphRenderer.enabled = false;

        if (vineRenderer != null)
            vineRenderer.transform.localScale = new Vector3(vineWidth, vineHeight, 1f);

        // Phase 3: Active hazard window.
        yield return new WaitForSeconds(activeDuration);

        // Phase 4: Retract back into the ground.
        isHazardActive = false;
        if (hazardCollider != null)
            hazardCollider.enabled = false;

        elapsed = 0f;
        while (elapsed < retractDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / retractDuration);
            float scaleY = Mathf.Lerp(vineHeight, 0f, t * t);

            if (vineRenderer != null)
            {
                vineRenderer.transform.localScale = new Vector3(vineWidth, scaleY, 1f);
                Color c = vineTint;
                c.a = 1f - t;
                vineRenderer.color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDamagePlayer(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDamagePlayer(other);
    }

    private void TryDamagePlayer(Collider2D other)
    {
        if (!isHazardActive || hasHitPlayer || other == null)
            return;

        bool hitPlayer = other.CompareTag("Player") ||
            (other.attachedRigidbody != null &&
             other.attachedRigidbody.CompareTag("Player")) ||
            other.transform.root.CompareTag("Player");

        if (!hitPlayer)
            return;

        hasHitPlayer = true;

        if (onPlayerHit != null)
        {
            onPlayerHit.Invoke(damage, transform.position);
            return;
        }

        PlayerHealth playerHealth = other.GetComponent<PlayerHealth>() ??
            other.GetComponentInChildren<PlayerHealth>() ??
            other.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null && !playerHealth.IsDead)
            playerHealth.TakeDamage(damage, sourcePosition);
    }

    private static Sprite CreatePlaceholderVineSprite(out Texture2D texture)
    {
        const int width = 32;
        const int height = 64;

        texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color darkBark = new Color(0.16f, 0.28f, 0.10f, 1f);
        Color midMoss = new Color(0.24f, 0.48f, 0.15f, 1f);
        Color brightLeaf = new Color(0.42f, 0.72f, 0.22f, 1f);
        Color thornColor = new Color(0.46f, 0.28f, 0.14f, 1f);

        for (int y = 0; y < height; y++)
        {
            float ny = y / (float)(height - 1);
            float center = (width - 1) * 0.5f + Mathf.Sin(ny * Mathf.PI * 3.5f) * 3.2f;
            float halfWidth = Mathf.Lerp(7.5f, 1.4f, Mathf.Pow(ny, 0.85f));

            for (int x = 0; x < width; x++)
            {
                float dist = Mathf.Abs(x - center);
                Color color = clear;

                if (dist <= halfWidth)
                {
                    if (dist > halfWidth - 1.4f)
                        color = darkBark;
                    else if (x < center)
                        color = brightLeaf;
                    else
                        color = midMoss;
                }
                else
                {
                    // Thorns alternating along both sides of the vine.
                    int band = (y + 3) % 12;
                    bool leftSide = ((y + 3) / 12) % 2 == 0;
                    if (band < 4 && ny > 0.1f && ny < 0.88f)
                    {
                        float thornReach = (4 - band) * 1.4f;
                        if (leftSide && x < center - halfWidth && x >= center - halfWidth - thornReach)
                            color = thornColor;
                        else if (!leftSide && x > center + halfWidth && x <= center + halfWidth + thornReach)
                            color = thornColor;
                    }
                }

                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();

        // Bottom-center pivot so scaling Y shoots upward directly from the ground.
        return Sprite.Create(
            texture,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0f),
            height
        );
    }

    private static Sprite CreatePlaceholderTelegraphSprite(out Texture2D texture)
    {
        const int width = 32;
        const int height = 16;

        texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float nx = (x / (float)(width - 1)) * 2f - 1f;
                float ny = (y / (float)(height - 1)) * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = Mathf.Clamp01(1f - d);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
            }
        }

        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            height
        );
    }

    private void OnDestroy()
    {
        if (proceduralVineSprite != null)
            Destroy(proceduralVineSprite);
        if (proceduralVineTexture != null)
            Destroy(proceduralVineTexture);
        if (proceduralTelegraphSprite != null)
            Destroy(proceduralTelegraphSprite);
        if (proceduralTelegraphTexture != null)
            Destroy(proceduralTelegraphTexture);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.25f, 0.9f, 0.25f, 0.85f);
        Vector3 center = transform.position + new Vector3(0f, vineHeight * 0.45f, 0f);
        Vector3 size = new Vector3(vineWidth * 0.78f, vineHeight * 0.9f, 0.05f);
        Gizmos.DrawWireCube(center, size);
    }
}
