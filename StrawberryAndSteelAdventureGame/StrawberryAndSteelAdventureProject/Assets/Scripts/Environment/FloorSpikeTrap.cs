
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class FloorSpikeTrap : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField, Min(1)] private int damage = 12;

    [Header("Cycle Timing")]
    [SerializeField, Min(0f)] private float loweredDuration = 1.5f;
    [SerializeField, Min(0.05f)] private float riseDuration = 0.35f;
    [SerializeField, Min(0f)] private float raisedDuration = 0.8f;
    [SerializeField, Min(0.05f)] private float lowerDuration = 0.25f;

    [Header("Visual")]
    [SerializeField, Range(0.01f, 0.5f)]
    private float loweredHeightRatio = 0.12f;

    private SpriteRenderer spikeRenderer;
    private BoxCollider2D hazardCollider;
    private PlayerHealth playerHealth;

    private Vector3 raisedScale;
    private Vector3 loweredScale;
    private Vector3 raisedLocalPosition;
    private Vector3 loweredLocalPosition;

    private bool isHazardActive;
    private bool hasHitPlayer;

    private Coroutine cycleCoroutine;

    private void Awake()
    {
        spikeRenderer = GetComponentInChildren<SpriteRenderer>();
        hazardCollider = GetComponent<BoxCollider2D>();

        hazardCollider.isTrigger = true;
        hazardCollider.enabled = false;

        if (spikeRenderer == null || spikeRenderer.sprite == null)
        {
            Debug.LogError(
                "FloorSpikeTrap requires a child SpriteRenderer with a sprite.",
                this
            );

            enabled = false;
            return;
        }

        Transform visual = spikeRenderer.transform;

        raisedScale = visual.localScale;
        raisedLocalPosition = visual.localPosition;

        loweredScale = new Vector3(
            raisedScale.x,
            Mathf.Max(raisedScale.y * loweredHeightRatio, 0.01f),
            raisedScale.z
        );

        float spriteHeight = spikeRenderer.sprite.bounds.size.y;

        float verticalDifference =
            (raisedScale.y - loweredScale.y) * spriteHeight;

        loweredLocalPosition =
            raisedLocalPosition + Vector3.down * (verticalDifference * 0.5f);

        ApplyVisualState(loweredScale, loweredLocalPosition);
    }

    private void OnEnable()
    {
        if (hazardCollider != null)
            cycleCoroutine = StartCoroutine(CycleRoutine());
    }

    private void OnDisable()
    {
        if (cycleCoroutine != null)
        {
            StopCoroutine(cycleCoroutine);
            cycleCoroutine = null;
        }

        isHazardActive = false;

        if (hazardCollider != null)
            hazardCollider.enabled = false;

        if (spikeRenderer != null && spikeRenderer.sprite != null)
            ApplyVisualState(loweredScale, loweredLocalPosition);
    }

    private IEnumerator CycleRoutine()
    {
        while (true)
        {
            isHazardActive = false;
            hazardCollider.enabled = false;

            if (loweredDuration > 0f)
                yield return new WaitForSeconds(loweredDuration);

            hasHitPlayer = false;

            isHazardActive = true;
            hazardCollider.enabled = true;

            yield return AnimateVisual(
                loweredScale,
                loweredLocalPosition,
                raisedScale,
                raisedLocalPosition,
                riseDuration
            );

            if (raisedDuration > 0f)
                yield return new WaitForSeconds(raisedDuration);

            isHazardActive = false;
            hazardCollider.enabled = false;

            yield return AnimateVisual(
                raisedScale,
                raisedLocalPosition,
                loweredScale,
                loweredLocalPosition,
                lowerDuration
            );
        }
    }

    private IEnumerator AnimateVisual(
        Vector3 startScale,
        Vector3 startPosition,
        Vector3 endScale,
        Vector3 endPosition,
        float duration)
    {
        float elapsed = 0f;
        float safeDuration = Mathf.Max(0.05f, duration);

        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / safeDuration)
            );

            ApplyVisualState(
                Vector3.LerpUnclamped(startScale, endScale, t),
                Vector3.LerpUnclamped(startPosition, endPosition, t)
            );

            yield return null;
        }

        ApplyVisualState(endScale, endPosition);
    }

    private void ApplyVisualState(
        Vector3 localScale,
        Vector3 localPosition)
    {
        if (spikeRenderer == null)
            return;

        Transform visual = spikeRenderer.transform;

        visual.localScale = localScale;
        visual.localPosition = localPosition;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDamagePlayer();
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDamagePlayer();
    }

    private void TryDamagePlayer()
    {
        if (!isHazardActive || hasHitPlayer)
            return;

        ResolvePlayerHealth();

        if (playerHealth == null || playerHealth.IsDead)
            return;

        playerHealth.TakeDamage(
            damage,
            transform.position
        );

        hasHitPlayer = true;
    }

    private void ResolvePlayerHealth()
    {
        if (playerHealth != null)
            return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            playerHealth = player.GetComponent<PlayerHealth>();

            if (playerHealth == null)
                playerHealth = player.GetComponentInChildren<PlayerHealth>();

            if (playerHealth == null)
                playerHealth = player.GetComponentInParent<PlayerHealth>();
        }
    }
}
