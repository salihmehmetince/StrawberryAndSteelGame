using System;
using UnityEngine;

/// <summary>
/// Hero-facing health controller. PlayerCharacterSession remains the single
/// source of health state; this component centralizes damage and notifications.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    public event Action OnHealthChanged;

    private PlayerCharacterSession characterSession;
    private PlayerDefence playerDefence;

    public int CurrentHealth => characterSession != null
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
    }

    private void Start()
    {
        // Retry after scene startup in case the bootstrapper initialized later.
        BindSession();
    }

    private void OnDisable()
    {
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

    public void RestoreHealth(int amount)
    {
        BindSession();

        if (characterSession == null)
            return;

        characterSession.RestoreHealth(amount);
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
