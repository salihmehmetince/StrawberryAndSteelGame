
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class EnemyDamageGlow : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Glow Settings")]
    [SerializeField] private Color glowColor = new Color(1f, 0.1f, 0.1f, 1f);
    [SerializeField] private float glowDuration = 0.4f;

    private Color originalColor;
    private Coroutine glowCoroutine;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (enemyHealth == null)
            enemyHealth = GetComponentInParent<EnemyHealth>();

        if (enemyHealth == null)
        {
            Debug.LogError("EnemyDamageGlow: EnemyHealth not found!", this);
            enabled = false;
            return;
        }

        originalColor = spriteRenderer.color;
    }

    private void OnEnable()
    {
        if (enemyHealth != null)
            enemyHealth.OnDamageReceived += HandleDamageReceived;
    }

    private void OnDisable()
    {
        if (enemyHealth != null)
            enemyHealth.OnDamageReceived -= HandleDamageReceived;

        if (glowCoroutine != null)
        {
            StopCoroutine(glowCoroutine);
            glowCoroutine = null;
        }

        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;
    }

    private void HandleDamageReceived(int damage, bool isCritical)
    {
        if (enemyHealth.IsDead || enemyHealth.CurrentHealth <= 0f || damage <= 0)
            return;

        if (glowCoroutine != null)
            StopCoroutine(glowCoroutine);

        glowCoroutine = StartCoroutine(PlayGlow());
    }

    private IEnumerator PlayGlow()
    {
        float elapsed = 0f;

        while (elapsed < glowDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / glowDuration);

            spriteRenderer.color = Color.Lerp(
                glowColor,
                originalColor,
                t
            );

            yield return null;
        }

        spriteRenderer.color = originalColor;
        glowCoroutine = null;
    }
}
