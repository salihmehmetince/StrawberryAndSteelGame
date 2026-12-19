
using System;
using UnityEngine;

public class PlayerCharacterSession
{
    public event Action OnStatsChanged;

    public PlayerCharacterLevelStats CharacterStats { get; private set; }
    public float TemporaryStatMultiplier { get; private set; } = 1f;

    // Health
    public int MaxHealth { get; private set; }
    public float CurrentHealth { get; private set; }

    // Mana
    public int MaxMana { get; private set; }
    public int CurrentMana { get; private set; }

    // XP
    public long SavedXP { get; private set; }
    public long CurrentXP { get; private set; }

    public long CurrentLevelStartXP { get; private set; }
    public long NextLevelRequiredXP { get; private set; }
    public bool IsXPInitialized { get; private set; }

    public bool IsDead => CurrentHealth <= 0;

    public void Initialize(PlayerCharacterLevelStats characterStats)
    {
        if (characterStats == null)
            throw new ArgumentNullException(nameof(characterStats));

        CharacterStats = characterStats;
        TemporaryStatMultiplier = 1f;

        MaxHealth = characterStats.MaxHealth;
        CurrentHealth = MaxHealth;

        MaxMana = characterStats.MaxMana;
        CurrentMana = MaxMana;
        IsXPInitialized = false;

        OnStatsChanged?.Invoke();
    }

    public void InitializeXP(
        long savedXP,
        long currentLevelStartXP,
        long nextLevelRequiredXP)
    {
        if (savedXP < 0 ||
            currentLevelStartXP < 0 ||
            nextLevelRequiredXP < 0)
            throw new ArgumentException("Invalid XP values.");

        SavedXP = savedXP;
        CurrentXP = savedXP;

        CurrentLevelStartXP = currentLevelStartXP;
        NextLevelRequiredXP = nextLevelRequiredXP;
        IsXPInitialized = true;

        OnStatsChanged?.Invoke();
    }

    internal void ApplyLevelProgress(
        long currentLevelStartXP,
        long nextLevelRequiredXP,
        PlayerCharacterLevelStats characterStats)
    {
        if (!IsXPInitialized || characterStats == null)
            return;

        CurrentLevelStartXP = currentLevelStartXP;
        NextLevelRequiredXP = nextLevelRequiredXP;
        CharacterStats = characterStats;

        RecalculateMaximumResources();
    }

    public void SetTemporaryStatMultiplier(float multiplier)
    {
        if (multiplier <= 0f ||
            float.IsNaN(multiplier) ||
            float.IsInfinity(multiplier) ||
            Mathf.Approximately(TemporaryStatMultiplier, multiplier))
        {
            return;
        }

        float multiplierRatio = multiplier / TemporaryStatMultiplier;
        TemporaryStatMultiplier = multiplier;

        // Scale current resources before the new maximums are applied.
        // Clamping to the smaller normal maximum first would halve an
        // already clamped value and lose the transformation bonus.
        CurrentHealth = Mathf.Max(0f, CurrentHealth * multiplierRatio);
        CurrentMana = Mathf.Max(
            0,
            Mathf.RoundToInt(CurrentMana * multiplierRatio)
        );

        RecalculateMaximumResources();

        OnStatsChanged?.Invoke();
    }

    private void RecalculateMaximumResources()
    {
        if (CharacterStats == null)
            return;

        MaxHealth = Mathf.Max(
            0,
            Mathf.RoundToInt(CharacterStats.MaxHealth * TemporaryStatMultiplier)
        );
        CurrentHealth = Math.Min(CurrentHealth, MaxHealth);

        MaxMana = Mathf.Max(
            0,
            Mathf.RoundToInt(CharacterStats.MaxMana * TemporaryStatMultiplier)
        );
        CurrentMana = Math.Min(CurrentMana, MaxMana);
    }

    public void GainXP(long amount)
    {
        if (amount <= 0)
            return;

        try
        {
            CurrentXP = checked(CurrentXP + amount);
        }
        catch (OverflowException)
        {
            return;
        }

        OnStatsChanged?.Invoke();
    }

    // XP successfully saved to database.
    public void MarkXPSaved()
    {
        SavedXP = CurrentXP;
        OnStatsChanged?.Invoke();
    }

    // Discard XP earned in an unfinished level.
    public void DiscardUnsavedXP()
    {
        CurrentXP = SavedXP;

        OnStatsChanged?.Invoke();
    }

    public void TakeDamage(int damage)
    {
        if (damage <= 0 || IsDead)
            return;

        CurrentHealth = Math.Max(0f, CurrentHealth - damage);

        OnStatsChanged?.Invoke();
    }

    public void RestoreHealth(float amount)
    {
        if (amount <= 0 || IsDead)
            return;

        CurrentHealth = Math.Min(
            (float)MaxHealth,
            CurrentHealth + amount);

        OnStatsChanged?.Invoke();
    }

    public bool UseMana(int amount)
    {
        if (amount <= 0 || CurrentMana < amount)
            return false;

        CurrentMana -= amount;

        OnStatsChanged?.Invoke();

        return true;
    }

    public void RestoreMana(int amount)
    {
        if (amount <= 0)
            return;

        CurrentMana = Math.Min(MaxMana, CurrentMana + amount);

        OnStatsChanged?.Invoke();
    }

    public void Clear()
    {
        CharacterStats = null;

        MaxHealth = 0;
        CurrentHealth = 0;

        MaxMana = 0;
        CurrentMana = 0;

        SavedXP = 0;
        CurrentXP = 0;

        CurrentLevelStartXP = 0;
        NextLevelRequiredXP = 0;
        IsXPInitialized = false;
        TemporaryStatMultiplier = 1f;

        OnStatsChanged?.Invoke();
    }
}
