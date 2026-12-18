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

    public event Action OnHealthChanged;

    private PlayerCharacterSession characterSession;
    private PlayerDefence playerDefence;
    private Coroutine healingCoroutine;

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
    }

    private void OnEnable()
    {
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

        if (characterSession != null)
            characterSession.OnStatsChanged -= ForwardHealthChanged;

        characterSession = null;
    }

    public void TakeDamage(int incomingDamage)
    {
        if (incomingDamage <= 0)
            return;

        BindSession();

        if (characterSession == null || characterSession.IsDead)
            return;

        int finalDamage = playerDefence != null
            ? playerDefence.CalculateIncomingDamage(incomingDamage)
            : incomingDamage;

        characterSession.TakeDamage(finalDamage);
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
