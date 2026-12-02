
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

        CharacterLevelDefinition definition =
            levelDefinitionService.GetDefinitionByTotalXP(
                characterStats.TotalXP
            );

        if (definition == null)
        {
            Debug.LogError(
                "GetLevelStats: CharacterLevelDefinition not found. TotalXP: " +
                characterStats.TotalXP
            );
            return null;
        }

        return new PlayerCharacterLevelStats
        {
            Level = definition.Level,

            MaxHealth =
                definition.BaseMaxHealth +
                definition.HealthIncrease +
                Mathf.RoundToInt(
                    GetTotalEquipmentModifier(playerId, StatType.MaxHealth)
                ),

            MaxMana =
                definition.BaseMaxMana +
                definition.ManaIncrease +
                Mathf.RoundToInt(
                    GetTotalEquipmentModifier(playerId, StatType.MaxMana)
                ),

            Attack =
                definition.BaseAttack +
                GetTotalEquipmentModifier(playerId, StatType.Attack),

            Defense =
                definition.BaseDefense +
                GetTotalEquipmentModifier(playerId, StatType.Defense),

            MovementSpeed =
                definition.BaseMovementSpeed +
                definition.MovementSpeedIncrease,

            AttackSpeed =
                definition.BaseAttackSpeed +
                GetTotalEquipmentModifier(playerId, StatType.AttackSpeed),

            CriticalChance =
                definition.BaseCriticalChance +
                GetTotalEquipmentModifier(playerId, StatType.CriticalChance),

            CriticalDamage =
                definition.BaseCriticalDamage +
                GetTotalEquipmentModifier(playerId, StatType.CriticalDamage),

            RangedAttack =
                definition.BaseRangedAttack +
                GetTotalEquipmentModifier(playerId, StatType.RangedAttack),

            SpellAttack =
                definition.BaseSpellAttack +
                GetTotalEquipmentModifier(playerId, StatType.MagicAttack),

            HealingPower =
                definition.BaseHealingPower +
                GetTotalEquipmentModifier(playerId, StatType.HealingPower)
        };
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
