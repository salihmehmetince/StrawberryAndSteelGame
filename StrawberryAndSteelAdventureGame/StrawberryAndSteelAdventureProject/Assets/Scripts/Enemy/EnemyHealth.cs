
using System;
using System.Collections;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyDefinition enemyDefinition;
    [SerializeField] private Animator animator;
    [SerializeField] private EnemyDialogue enemyDialogue;

    [Header("Death Effect")]
    [SerializeField] private int blinkCount = 3;
    [SerializeField] private float blinkInterval = 0.15f;

    [Header("Hurt Feedback")]
    [Tooltip("Disable when an enemy brain controls hurt stagger/animation itself (e.g. armored enemies).")]
    [SerializeField] private bool playHurtAnimation = true;

    private EnemyAnimationController animationController;
    private SpriteRenderer[] spriteRenderers;
    private Collider2D[] enemyColliders;
    private Rigidbody2D rb;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => enemyDefinition != null ? enemyDefinition.MaxHealth : 0f;
    public bool IsDead { get; private set; }

    public event Action<float, float> OnHealthChanged;
    public event Action<int, bool> OnDamageReceived;
    public event Action OnDied;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (enemyDialogue == null)
            enemyDialogue = GetComponentInChildren<EnemyDialogue>(true);

        if (enemyDefinition == null)
        {
            Debug.LogError("EnemyDefinition is not assigned!", this);
            enabled = false;
            return;
        }

        if (enemyDialogue == null)
            Debug.LogWarning("EnemyHealth: EnemyDialogue not found!", this);

        spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
        enemyColliders = GetComponentsInChildren<Collider2D>(true);
        rb = GetComponent<Rigidbody2D>();

        CurrentHealth = enemyDefinition.MaxHealth;

        if (animator != null)
            animationController = new EnemyAnimationController(animator);
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

    public void TakeDamage(int damage)
    {
        TakeDamage(damage, false);
    }

    public void TakeDamage(int damage, bool isCritical)
    {
        if (IsDead || damage <= 0)
            return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);

        if (CurrentHealth == 0)
        {
            OnDamageReceived?.Invoke(damage, isCritical);
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
            Die();
            return;
        }

        OnDamageReceived?.Invoke(damage, isCritical);
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);

        if (playHurtAnimation)
            animationController?.PlayHurt();
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0)
            return;

        CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);

        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

    private void Die()
    {
        if (IsDead)
            return;

        IsDead = true;

        DisableCollidersAndPhysics();
        GiveXPReward();

        animationController?.PlayDeath();

        enemyDialogue?.Speak(EnemyState.Death, true);

        OnDied?.Invoke();

        StartCoroutine(DeathEffect());
    }

    private void DisableCollidersAndPhysics()
    {
        if (enemyColliders != null)
        {
            foreach (Collider2D col in enemyColliders)
            {
                if (col != null)
                    col.enabled = false;
            }
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }
    }

    private void GiveXPReward()
    {
        if (enemyDefinition.XpReward <= 0)
            return;

        if (GameBootstrapper.Instance == null)
        {
            Debug.LogError("GameBootstrapper instance could not be found.", this);
            return;
        }

        PlayerCharacterSession playerSession =
            GameBootstrapper.Instance.PlayerCharacterSession;

        if (playerSession == null)
        {
            Debug.LogError("PlayerCharacterSession could not be found.", this);
            return;
        }

        playerSession.GainXP(enemyDefinition.XpReward);
        Debug.Log(
            $"{enemyDefinition.EnemyName} defeated. " +
            $"{enemyDefinition.XpReward} XP awarded."
        );
    }

    private IEnumerator DeathEffect()
    {
        for (int i = 0; i < blinkCount; i++)
        {
            SetSpriteVisibility(false);
            yield return new WaitForSeconds(blinkInterval);

            SetSpriteVisibility(true);
            yield return new WaitForSeconds(blinkInterval);
        }

        SetSpriteVisibility(false);

        while (enemyDialogue != null && enemyDialogue.IsPlaying)
            yield return null;

        Destroy(gameObject);
    }

    private void SetSpriteVisibility(bool visible)
    {
        foreach (SpriteRenderer spriteRenderer in spriteRenderers)
        {
            if (spriteRenderer != null)
                spriteRenderer.enabled = visible;
        }
    }
}
