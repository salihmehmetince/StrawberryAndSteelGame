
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
    public int HealthIncrease { get; set; }

    [NotNull]
    public int ManaIncrease { get; set; }

    [NotNull]
    public float BaseMovementSpeed { get; set; } = 30f;

    [NotNull]
    public float MovementSpeedIncrease { get; set; }

    [NotNull]
    public int BaseAttack { get; set; } = 50;

    [NotNull]
    public int BaseDefense { get; set; } = 0;

    [NotNull]
    public float BaseAttackSpeed { get; set; } = 1f;

    [NotNull]
    public float BaseCriticalChance { get; set; } = 5f;

    [NotNull]
    public float BaseCriticalDamage { get; set; } = 1.5f;

    [NotNull]
    public int BaseRangedAttack { get; set; } = 50;

    [NotNull]
    public int BaseSpellAttack { get; set; } = 0;

    [NotNull]
    public int BaseHealingPower { get; set; } = 0;
}
