
using SQLite;

[Table("CharacterLevelDefinition")]
public class CharacterLevelDefinition
{
    [PrimaryKey, AutoIncrement]
    public int CharacterLevelDefinitionId { get; set; }

    [NotNull, Unique]
    public int Level { get; set; }

    [NotNull, Unique]
    public int RequiredTotalXP { get; set; }

    [NotNull]
    public int BaseMaxHealth { get; set; } = 100;

    [NotNull]
    public int BaseMaxMana { get; set; } = 100;

    [NotNull]
    public int HealthIncrease { get; set; } = 10;

    [NotNull]
    public int ManaIncrease { get; set; } = 5;

    [NotNull]
    public float BaseMovementSpeed { get; set; } = 30f;

    [NotNull]
    public float MovementSpeedIncrease { get; set; } = 1f;

    [NotNull]
    public int BaseAttack { get; set; } = 50;

    [NotNull]
    public int AttackIncrease { get; set; } = 5;

    [NotNull]
    public int BaseDefense { get; set; } = 0;

    [NotNull]
    public int DefenseIncrease { get; set; } = 2;

    [NotNull]
    public float BaseAttackSpeed { get; set; } = 1f;

    [NotNull]
    public float AttackSpeedIncrease { get; set; } = 0.05f;

    [NotNull]
    public float BaseCriticalChance { get; set; } = 5f;

    [NotNull]
    public float CriticalChanceIncrease { get; set; } = 0.5f;

    [NotNull]
    public float BaseCriticalDamage { get; set; } = 1.5f;

    [NotNull]
    public float CriticalDamageIncrease { get; set; } = 0.05f;

    [NotNull]
    public int BaseRangedAttack { get; set; } = 50;

    [NotNull]
    public int RangedAttackIncrease { get; set; } = 5;

    [NotNull]
    public int BaseSpellAttack { get; set; } = 0;

    [NotNull]
    public int SpellAttackIncrease { get; set; } = 5;

    [NotNull]
    public int BaseHealingPower { get; set; } = 0;

    [NotNull]
    public int HealingPowerIncrease { get; set; } = 2;
}
