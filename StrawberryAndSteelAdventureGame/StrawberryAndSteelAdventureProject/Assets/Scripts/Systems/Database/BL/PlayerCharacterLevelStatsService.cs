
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

        long totalXP = characterStats.TotalXP;
        GameBootstrapper bootstrapper = GameBootstrapper.Instance;

        if (bootstrapper != null &&
            bootstrapper.GameSession != null &&
            bootstrapper.GameSession.HasActivePlayer &&
            bootstrapper.GameSession.CurrentPlayerId == playerId &&
            bootstrapper.PlayerCharacterSession != null &&
            bootstrapper.PlayerCharacterSession.IsXPInitialized)
        {
            totalXP = bootstrapper.PlayerCharacterSession.CurrentXP;
        }

        return BuildLevelStats(playerId, totalXP);
    }

    public PlayerCharacterLevelStats GetLevelStats(
        int playerId,
        long totalXP)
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

        return BuildLevelStats(playerId, totalXP);
    }

    private PlayerCharacterLevelStats BuildLevelStats(
        int playerId,
        long totalXP)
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

        return new PlayerCharacterLevelStats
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

        return Mathf.Max(0f, totalDefense);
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

        return Mathf.Max(1f, shieldDefense);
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
