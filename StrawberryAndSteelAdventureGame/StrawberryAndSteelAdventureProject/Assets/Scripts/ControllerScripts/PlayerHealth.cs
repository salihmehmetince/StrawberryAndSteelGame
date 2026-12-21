using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Hero-facing health controller. PlayerCharacterSession remains the single
/// source of health state; this component centralizes damage and notifications.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    private const float HealingIntervalSeconds = 5f;

    [Header("Damage Feedback")]
    [SerializeField] private SpriteRenderer heroSpriteRenderer;
    [SerializeField] private Animator heroAnimator;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private Color damageFlashColor =
        new Color(1f, 0.72f, 0.72f, 1f);
    [SerializeField, Min(0.05f)] private float damageFlashDuration = 0.45f;
    [SerializeField, Range(1, 5)] private int damageFlashCycles = 3;

    public event Action OnHealthChanged;
    public event Action OnDamageReceived;

    private PlayerCharacterSession characterSession;
    private PlayerDefence playerDefence;
    private Coroutine healingCoroutine;
    private Coroutine damageFlashCoroutine;
    private Color originalSpriteColor = Color.white;
    private static readonly int IsHurtHash = Animator.StringToHash("IsHurt");
    private static readonly int HurtStateHash =
        Animator.StringToHash("Transformation1Hurt2");

    public float CurrentHealth => characterSession != null
        ? characterSession.CurrentHealth
        : 0;

    public int MaxHealth => characterSession != null
        ? characterSession.MaxHealth
        : 0;

    public bool IsDead => characterSession == null || characterSession.IsDead;

    private void Awake()
    {
        playerDefence = GetComponent<PlayerDefence>();

        if (heroSpriteRenderer == null)
            heroSpriteRenderer = GetComponent<SpriteRenderer>();

        if (heroAnimator == null)
            heroAnimator = GetComponentInChildren<Animator>();

        if (playerMovement == null)
            playerMovement = GetComponent<PlayerMovement>();

        if (heroSpriteRenderer != null)
            originalSpriteColor = heroSpriteRenderer.color;
    }

    private void OnEnable()
    {
        if (heroSpriteRenderer != null)
            originalSpriteColor = heroSpriteRenderer.color;

        BindSession();

        if (healingCoroutine == null)
            healingCoroutine = StartCoroutine(RegenerateHealthOverTime());
    }

    private void Start()
    {
        // Retry after scene startup in case the bootstrapper initialized later.
        BindSession();
    }

    private void OnDisable()
    {
        if (healingCoroutine != null)
        {
            StopCoroutine(healingCoroutine);
            healingCoroutine = null;
        }

        if (damageFlashCoroutine != null)
        {
            StopCoroutine(damageFlashCoroutine);
            damageFlashCoroutine = null;
        }

        RestoreSpriteColor();
        SetHurtAnimation(false);

        if (characterSession != null)
            characterSession.OnStatsChanged -= ForwardHealthChanged;

        characterSession = null;
    }

    public void TakeDamage(int incomingDamage)
    {
        TakeDamage(incomingDamage, transform.position);
    }

    public void TakeDamage(int incomingDamage, Vector2 damageSourcePosition)
    {
        if (incomingDamage <= 0)
            return;

        BindSession();

        if (characterSession == null || characterSession.IsDead)
            return;

        int finalDamage = playerDefence != null
            ? playerDefence.CalculateIncomingDamage(incomingDamage)
            : incomingDamage;

        if (finalDamage <= 0)
            return;

        characterSession.TakeDamage(finalDamage);
        OnDamageReceived?.Invoke();
        TriggerDamageFeedback(damageSourcePosition);
    }

    private void TriggerDamageFeedback(Vector2 damageSourcePosition)
    {
        if (playerMovement != null)
            playerMovement.ApplyDamageKnockback(damageSourcePosition);

        if (damageFlashCoroutine != null)
            StopCoroutine(damageFlashCoroutine);

        damageFlashCoroutine = StartCoroutine(DamageFlashRoutine());
    }

    private IEnumerator DamageFlashRoutine()
    {
        SetHurtAnimation(true);

        float duration = Mathf.Max(0.05f, damageFlashDuration);
        int cycles = Mathf.Max(1, damageFlashCycles);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float normalizedTime = elapsed / duration;
            float flashAmount = Mathf.PingPong(normalizedTime * cycles * 2f, 1f);

            if (heroSpriteRenderer != null)
            {
                heroSpriteRenderer.color = Color.Lerp(
                    originalSpriteColor,
                    damageFlashColor,
                    flashAmount
                );
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        RestoreSpriteColor();
        SetHurtAnimation(false);
        damageFlashCoroutine = null;
    }

    private void RestoreSpriteColor()
    {
        if (heroSpriteRenderer != null)
            heroSpriteRenderer.color = originalSpriteColor;
    }

    private void SetHurtAnimation(bool isHurt)
    {
        if (heroAnimator == null)
            heroAnimator = GetComponentInChildren<Animator>();

        if (heroAnimator == null)
            return;

        heroAnimator.SetBool(IsHurtHash, isHurt);

        if (isHurt)
            heroAnimator.Play(HurtStateHash, 0, 0f);
    }

    public void RestoreHealth(float amount)
    {
        BindSession();

        if (characterSession == null)
            return;

        characterSession.RestoreHealth(amount);
    }

    private IEnumerator RegenerateHealthOverTime()
    {
        WaitForSeconds interval =
            new WaitForSeconds(HealingIntervalSeconds);

        while (true)
        {
            yield return interval;
            HealFromHealingStat();
        }
    }

    private void HealFromHealingStat()
    {
        BindSession();

        if (characterSession == null ||
            characterSession.IsDead ||
            CurrentHealth >= MaxHealth)
            return;

        GameBootstrapper bootstrapper = GameBootstrapper.Instance;

        if (bootstrapper == null ||
            bootstrapper.GameSession == null ||
            bootstrapper.PlayerCharacterLevelStatsService == null)
        {
            return;
        }

        int playerId = bootstrapper.GameSession.CurrentPlayerId;

        if (playerId <= 0)
            return;

        PlayerCharacterLevelStats stats =
            bootstrapper.PlayerCharacterLevelStatsService.GetLevelStats(playerId);

        if (stats == null || stats.HealingPower <= 0f)
            return;

        RestoreHealth(stats.HealingPower);
    }

    private void BindSession()
    {
        GameBootstrapper bootstrapper = GameBootstrapper.Instance;
        PlayerCharacterSession activeSession = bootstrapper != null
            ? bootstrapper.PlayerCharacterSession
            : null;

        if (characterSession == activeSession)
            return;

        if (characterSession != null)
            characterSession.OnStatsChanged -= ForwardHealthChanged;

        characterSession = activeSession;

        if (characterSession != null)
            characterSession.OnStatsChanged += ForwardHealthChanged;

        OnHealthChanged?.Invoke();
    }

    private void ForwardHealthChanged()
    {
        OnHealthChanged?.Invoke();
    }
}
