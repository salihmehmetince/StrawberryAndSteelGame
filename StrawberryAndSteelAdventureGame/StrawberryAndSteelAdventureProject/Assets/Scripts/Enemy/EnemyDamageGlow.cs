
using System.Collections;
using UnityEngine;

public class EnemyDamageGlow : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Multi-Renderer Support (PSB / Skeletal Rigs)")]
    [SerializeField] private bool affectChildren;

    [Header("Glow Settings")]
    [SerializeField] private Color glowColor = new Color(1f, 0.1f, 0.1f, 1f);
    [SerializeField] private float glowDuration = 0.4f;

    private SpriteRenderer[] targetRenderers;
    private Color[] originalColors;
    private Coroutine glowCoroutine;

    private void Awake()
    {
        if (enemyHealth == null)
            enemyHealth = GetComponentInParent<EnemyHealth>();

        if (enemyHealth == null)
        {
            Debug.LogError("EnemyDamageGlow: EnemyHealth not found!", this);
            enabled = false;
            return;
        }

        if (affectChildren)
        {
            targetRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        }
        else
        {
            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();

            if (spriteRenderer != null)
                targetRenderers = new[] { spriteRenderer };
            else
                targetRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        if (targetRenderers == null || targetRenderers.Length == 0)
        {
            Debug.LogError("EnemyDamageGlow: No SpriteRenderer found!", this);
            enabled = false;
            return;
        }

        originalColors = new Color[targetRenderers.Length];
        for (int i = 0; i < targetRenderers.Length; i++)
        {
            originalColors[i] = targetRenderers[i] != null
                ? targetRenderers[i].color
                : Color.white;
        }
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

        RestoreColors();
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

            for (int i = 0; i < targetRenderers.Length; i++)
            {
                if (targetRenderers[i] == null || originalColors[i].a <= 0.01f)
                    continue;

                Color targetGlow = new Color(glowColor.r, glowColor.g, glowColor.b, originalColors[i].a);
                targetRenderers[i].color = Color.Lerp(targetGlow, originalColors[i], t);
            }

            yield return null;
        }

        RestoreColors();
        glowCoroutine = null;
    }

    private void RestoreColors()
    {
        if (targetRenderers == null || originalColors == null)
            return;

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            if (targetRenderers[i] != null)
                targetRenderers[i].color = originalColors[i];
        }
    }
}
