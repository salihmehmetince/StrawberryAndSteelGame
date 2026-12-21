
using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerCharacterLevelStatsService
{
    private readonly PlayerCharacterStatsService characterStatsService;
    private readonly CharacterLevelDefinitionService levelDefinitionService;
    private readonly PlayerEquipmentService equipmentService;
    private readonly PlayerHasItemService playerHasItemService;
    private readonly ItemService itemService;
    private readonly ItemStatModifierService modifierService;

    // OnStatsChanged has many subscribers (all stat labels, health/mana bars,
    // movement, health). They all ask for the same stats in the same frame.
    // Without this cache each event triggers hundreds of synchronous SQLite
    // queries and causes a visible hitch in combat.
    private bool hasCachedStats;
    private int cachedPlayerId;
    private long cachedTotalXP;
    private float cachedMultiplier;
    private PlayerCharacterLevelStats cachedStats;

    public PlayerCharacterLevelStatsService(
        PlayerCharacterStatsService characterStatsService,
        CharacterLevelDefinitionService levelDefinitionService,
        PlayerEquipmentService equipmentService,
        PlayerHasItemService playerHasItemService,
        ItemService itemService,
        ItemStatModifierService modifierService)
    {
        this.characterStatsService = characterStatsService;
        this.levelDefinitionService = levelDefinitionService;
        this.equipmentService = equipmentService;
        this.playerHasItemService = playerHasItemService;
        this.itemService = itemService;
        this.modifierService = modifierService;

        PlayerEquipmentService.EquipmentChanged += InvalidateLevelStatsCache;
    }

    public void InvalidateLevelStatsCache()
    {
        cachedStats = null;
        hasCachedStats = false;
    }

    public PlayerCharacterLevelStats GetLevelStats(int playerId)
    {
        if (playerId <= 0)
        {
            Debug.LogError(
                "GetLevelStats: Invalid PlayerId: " + playerId
            );
            return null;
        }

        long totalXP = -1;
        GameBootstrapper bootstrapper = GameBootstrapper.Instance;
        bool hasActiveSession =
            bootstrapper != null &&
            bootstrapper.GameSession != null &&
            bootstrapper.GameSession.HasActivePlayer &&
            bootstrapper.GameSession.CurrentPlayerId == playerId &&
            bootstrapper.PlayerCharacterSession != null &&
            bootstrapper.PlayerCharacterSession.IsXPInitialized;

        if (hasActiveSession)
            totalXP = bootstrapper.PlayerCharacterSession.CurrentXP;
        else
        {
            PlayerCharacterStats characterStats =
                characterStatsService.GetStats(playerId);

            if (characterStats == null)
            {
                Debug.LogError(
                    "GetLevelStats: PlayerCharacterStats not found. PlayerId: " +
                    playerId
                );
                return null;
            }

            totalXP = characterStats.TotalXP;
        }

        float multiplier = GetTemporaryStatMultiplier(playerId);

        if (hasCachedStats &&
            cachedStats != null &&
            cachedPlayerId == playerId &&
            cachedTotalXP == totalXP &&
            Mathf.Approximately(cachedMultiplier, multiplier))
        {
            return cachedStats;
        }

        PlayerCharacterLevelStats stats =
            BuildLevelStats(playerId, totalXP, true);

        hasCachedStats = true;
        cachedPlayerId = playerId;
        cachedTotalXP = totalXP;
        cachedMultiplier = multiplier;
        cachedStats = stats;

        return stats;
    }

    public PlayerCharacterLevelStats GetLevelStats(
        int playerId,
        long totalXP)
    {
        return GetLevelStats(playerId, totalXP, true);
    }

    internal PlayerCharacterLevelStats GetBaseLevelStats(
        int playerId,
        long totalXP)
    {
        return GetLevelStats(playerId, totalXP, false);
    }

    private PlayerCharacterLevelStats GetLevelStats(
        int playerId,
        long totalXP,
        bool applyTemporaryMultiplier)
    {
        if (playerId <= 0 || totalXP < 0)
        {
            Debug.LogError(
                "GetLevelStats: Invalid PlayerId or TotalXP. PlayerId: " +
                playerId + ", TotalXP: " + totalXP
            );
            return null;
        }

        PlayerCharacterStats characterStats =
            characterStatsService.GetStats(playerId);

        if (characterStats == null)
        {
            Debug.LogError(
                "GetLevelStats: PlayerCharacterStats not found. PlayerId: " +
                playerId
            );
            return null;
        }

        return BuildLevelStats(
            playerId,
            totalXP,
            applyTemporaryMultiplier
        );
    }

    private PlayerCharacterLevelStats BuildLevelStats(
        int playerId,
        long totalXP,
        bool applyTemporaryMultiplier)
    {
        CharacterLevelDefinition definition =
            levelDefinitionService.GetDefinitionByTotalXP(totalXP);

        if (definition == null)
        {
            Debug.LogError(
                "GetLevelStats: CharacterLevelDefinition not found. TotalXP: " +
                totalXP
            );
            return null;
        }

        int levelIncreaseCount = definition.Level - 1;

        PlayerCharacterLevelStats stats = new PlayerCharacterLevelStats
        {
            Level = definition.Level,

            MaxHealth =
                definition.BaseMaxHealth +
                levelIncreaseCount * definition.HealthIncrease +
                Mathf.RoundToInt(
                    GetTotalEquipmentModifier(playerId, StatType.MaxHealth)
                ),

            MaxMana =
                definition.BaseMaxMana +
                levelIncreaseCount * definition.ManaIncrease +
                Mathf.RoundToInt(
                    GetTotalEquipmentModifier(playerId, StatType.MaxMana)
                ),

            Attack =
                definition.BaseAttack +
                levelIncreaseCount * definition.AttackIncrease +
                GetTotalEquipmentModifier(playerId, StatType.Attack),

            Defense =
                definition.BaseDefense +
                levelIncreaseCount * definition.DefenseIncrease +
                GetTotalEquipmentModifier(playerId, StatType.Defense),

            MovementSpeed =
                definition.BaseMovementSpeed +
                levelIncreaseCount * definition.MovementSpeedIncrease +
                GetTotalEquipmentModifier(playerId, StatType.MovementSpeed),

            AttackSpeed =
                definition.BaseAttackSpeed +
                levelIncreaseCount * definition.AttackSpeedIncrease +
                GetTotalEquipmentModifier(playerId, StatType.AttackSpeed),

            CriticalChance =
                definition.BaseCriticalChance +
                levelIncreaseCount * definition.CriticalChanceIncrease +
                GetTotalEquipmentModifier(playerId, StatType.CriticalChance),

            CriticalDamage =
                definition.BaseCriticalDamage +
                levelIncreaseCount * definition.CriticalDamageIncrease +
                GetTotalEquipmentModifier(playerId, StatType.CriticalDamage),

            RangedAttack =
                definition.BaseRangedAttack +
                levelIncreaseCount * definition.RangedAttackIncrease +
                GetTotalEquipmentModifier(playerId, StatType.RangedAttack),

            SpellAttack =
                definition.BaseSpellAttack +
                levelIncreaseCount * definition.SpellAttackIncrease +
                GetTotalEquipmentModifier(playerId, StatType.MagicAttack),

            HealingPower =
                definition.BaseHealingPower +
                levelIncreaseCount * definition.HealingPowerIncrease +
                GetTotalEquipmentModifier(playerId, StatType.HealingPower)
        };

        if (applyTemporaryMultiplier)
            ApplyTemporaryMultiplier(playerId, stats);

        return stats;
    }

    private void ApplyTemporaryMultiplier(
        int playerId,
        PlayerCharacterLevelStats stats)
    {
        float multiplier = GetTemporaryStatMultiplier(playerId);

        if (Mathf.Approximately(multiplier, 1f))
            return;

        stats.MaxHealth = Mathf.RoundToInt(stats.MaxHealth * multiplier);
        stats.MaxMana = Mathf.RoundToInt(stats.MaxMana * multiplier);
        stats.Attack *= multiplier;
        stats.Defense *= multiplier;
        stats.MovementSpeed *= multiplier;
        stats.AttackSpeed *= multiplier;
        stats.CriticalChance *= multiplier;
        stats.CriticalDamage *= multiplier;
        stats.RangedAttack *= multiplier;
        stats.SpellAttack *= multiplier;
        stats.HealingPower *= multiplier;
    }

    private float GetTemporaryStatMultiplier(int playerId)
    {
        GameBootstrapper bootstrapper = GameBootstrapper.Instance;

        if (bootstrapper == null ||
            bootstrapper.GameSession == null ||
            !bootstrapper.GameSession.HasActivePlayer ||
            bootstrapper.GameSession.CurrentPlayerId != playerId ||
            bootstrapper.PlayerCharacterSession == null)
        {
            return 1f;
        }

        return bootstrapper.PlayerCharacterSession.TemporaryStatMultiplier;
    }

    /// <summary>
    /// Gets Defense modifiers from equipped body armor slots only:
    /// helmet, bracers, chest, legs and boots.
    /// </summary>
    public float GetEquippedBodyArmorDefense(int playerId)
    {
        if (playerId <= 0)
            return 0f;

        float totalDefense = 0f;

        for (int slotId = 1; slotId <= 5; slotId++)
        {
            totalDefense += GetEquipmentModifier(
                playerId,
                slotId,
                StatType.Defense);
        }

        return Mathf.Max(0f, totalDefense) *
               GetTemporaryStatMultiplier(playerId);
    }

    /// <summary>Gets Defense modifiers from the equipped shield slot only.</summary>
    public float GetEquippedShieldDefense(int playerId)
    {
        if (playerId <= 0)
            return 0f;

        float shieldDefense = GetEquipmentModifier(
            playerId,
            6,
            StatType.Defense
        );

        return Mathf.Max(1f, shieldDefense) *
               GetTemporaryStatMultiplier(playerId);
    }

    private float GetTotalEquipmentModifier(
        int playerId,
        StatType statType)
    {
        float totalModifier = 0f;

        for (int slotId = 1; slotId <= 8; slotId++)
        {
            totalModifier += GetEquipmentModifier(
                playerId,
                slotId,
                statType
            );
        }

        return totalModifier;
    }

    private float GetEquipmentModifier(
        int playerId,
        int equipmentSlotId,
        StatType statType)
    {
        PlayerEquipment equipment =
            equipmentService.GetBySlot(playerId, equipmentSlotId);

        if (equipment == null)
            return 0f;

        PlayerHasItem playerItem =
            playerHasItemService.GetById(equipment.PlayerHasItemId);

        if (playerItem == null || playerItem.PlayerId != playerId)
            return 0f;

        Item item =
            itemService.GetItemById(playerItem.ItemId);

        if (item == null)
            return 0f;

        List<ItemStatModifier> modifiers =
            modifierService.GetModifiersByItemId(item.ItemId);

        if (modifiers == null)
            return 0f;

        float totalModifier = 0f;

        foreach (ItemStatModifier modifier in modifiers)
        {
            if (modifier.StatType == statType)
            {
                totalModifier += modifier.ModifierValue;
            }
        }

        return totalModifier;
    }
}
