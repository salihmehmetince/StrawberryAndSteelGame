using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthBar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Damage Numbers")]
    [SerializeField] private EnemyDamageNumber damageNumberPrefab;
    [SerializeField] private RectTransform damageNumberSpawnPoint;

    [Header("Visibility Settings")]
    [SerializeField] private float visibleDuration = 1f;
    [SerializeField] private float fadeInDuration = 0.2f;
    [SerializeField] private float fadeOutDuration = 0.4f;

    private Vector3 initialLocalScale;
    private float hideTimer;
    private float targetAlpha;
    private float previousHealth;

    private void Awake()
    {
        initialLocalScale = transform.localScale;

        if (enemyHealth == null)
            enemyHealth = GetComponentInParent<EnemyHealth>();

        if (healthSlider == null)
            healthSlider = GetComponentInChildren<Slider>();

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (enemyHealth == null || healthSlider == null || canvasGroup == null)
        {
            Debug.LogError("EnemyHealthBar: Missing reference!", this);
            enabled = false;
            return;
        }

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        targetAlpha = 0f;
    }

    private void OnEnable()
    {
        if (enemyHealth == null || healthSlider == null)
            return;

        previousHealth = enemyHealth.CurrentHealth;

        enemyHealth.OnHealthChanged += UpdateHealthBar;
        enemyHealth.OnDamageReceived += ShowDamageNumber;
        enemyHealth.OnDied += HandleEnemyDied;

        UpdateHealthBar(
            enemyHealth.CurrentHealth,
            enemyHealth.MaxHealth
        );
    }

    private void OnDisable()
    {
        if (enemyHealth != null)
        {
            enemyHealth.OnHealthChanged -= UpdateHealthBar;
            enemyHealth.OnDamageReceived -= ShowDamageNumber;
            enemyHealth.OnDied -= HandleEnemyDied;
        }
    }

    private void LateUpdate()
    {
        if (transform.parent == null)
            return;

        float direction = transform.parent.lossyScale.x < 0f ? -1f : 1f;

        transform.localScale = new Vector3(
            Mathf.Abs(initialLocalScale.x) * direction,
            initialLocalScale.y,
            initialLocalScale.z
        );
    }

    private void Update()
    {
        if (targetAlpha > 0f && hideTimer > 0f)
        {
            hideTimer -= Time.deltaTime;

            if (hideTimer <= 0f)
            {
                hideTimer = 0f;
                targetAlpha = 0f;
            }
        }

        if (Mathf.Approximately(canvasGroup.alpha, targetAlpha))
            return;

        float fadeDuration = targetAlpha > canvasGroup.alpha
            ? fadeInDuration
            : fadeOutDuration;

        if (fadeDuration <= 0f)
        {
            canvasGroup.alpha = targetAlpha;
            return;
        }

        canvasGroup.alpha = Mathf.MoveTowards(
            canvasGroup.alpha,
            targetAlpha,
            Time.deltaTime / fadeDuration
        );
    }

    private void UpdateHealthBar(float currentHealth, float maxHealth)
    {
        healthSlider.minValue = 0f;
        healthSlider.maxValue = maxHealth;
        healthSlider.value = currentHealth;

        if (currentHealth <= 0f || (enemyHealth != null && enemyHealth.IsDead))
        {
            hideTimer = 0f;
            targetAlpha = 0f;
        }
        else if (currentHealth < previousHealth)
        {
            targetAlpha = 1f;
            hideTimer = visibleDuration;
        }

        previousHealth = currentHealth;
    }

    private void HandleEnemyDied()
    {
        hideTimer = 0f;
        targetAlpha = 0f;
    }

    private void ShowDamageNumber(int damage, bool isCritical)
    {
        if (damageNumberPrefab == null)
            return;

        if (damageNumberSpawnPoint == null)
        {
            Debug.LogWarning(
                "EnemyHealthBar: Damage Number Spawn Point atanmadı!",
                this
            );
            return;
        }

        EnemyDamageNumber damageNumber = Instantiate(
            damageNumberPrefab,
            damageNumberSpawnPoint,
            false
        );

        damageNumber.Initialize(damage, isCritical);
    }
}