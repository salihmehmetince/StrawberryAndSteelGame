using System;
using System.Collections.Generic;
using SQLite;

public static class DatabaseInitializer
{
    private const int CurrentSchemaVersion = 17;

    private const int RangedWeaponItemTypeId = 5;
    private const int WeaponItemTypeId = 3;
    private const int SwordEquipmentSlotId = 7;
    private const int RangedWeaponEquipmentSlotId = 8;
    private const int SpellEquipmentSlotId = 9;

    public static void Initialize(DatabaseContext context)
    {
        SQLiteConnection database = context.Connection;

        CreateSchemaVersionTable(database);

        int currentVersion = database.ExecuteScalar<int>(
            "SELECT COALESCE(MAX(Version), 0) FROM DatabaseSchemaVersion"
        );

        if (currentVersion > CurrentSchemaVersion)
        {
            throw new InvalidOperationException(
                "Database version is newer than the supported version."
            );
        }

        if (currentVersion < CurrentSchemaVersion)
        {
            database.RunInTransaction(() =>
            {
                DropTables(database);
                CreateTables(database);
                SeedData(database);

                database.Execute(
                    "DELETE FROM DatabaseSchemaVersion"
                );

                database.Insert(new DatabaseSchemaVersion
                {
                    DatabaseSchemaVersionId = 1,
                    Version = CurrentSchemaVersion,
                    UpdatedAt = DateTime.UtcNow.ToShortDateString()
                });
            });
        }
        else
        {
            CreateTables(database);
        }

        database.RunInTransaction(() =>
        {
            EnsureSpellEquipmentSlot(database);
            UpdateAdditionalWeaponImagePaths(database);
            UpdateAdditionalWeaponTypes(database);
            MoveEquippedMeleeWeaponsToSwordSlot(database);
        });

        UnityEngine.Debug.Log(
            "Database initialization completed. Version: " +
            CurrentSchemaVersion
        );
    }

    private static void UpdateAdditionalWeaponImagePaths(
        SQLiteConnection database)
    {
        string[] weaponNames =
        {
            "Dagger",
            "Axe",
            "Spear",
            "Hammer",
            "Scythe",
            "Katana",
            "Rapier",
            "Mace"
        };

        foreach (string weaponName in weaponNames)
        {
            database.Execute(
                "UPDATE Item SET ItemImage = ? WHERE ItemName = ?",
                "Items/AdditionalWeapons/" + weaponName,
                weaponName
            );
        }

        database.Execute(
            "UPDATE Item SET ItemImage = ? WHERE ItemName = ?",
            "Items/RangedWeapon/Crossbow",
            "Crossbow"
        );

        database.Execute(
            "UPDATE Item SET ItemImage = ? WHERE ItemName = ?",
            "Items/RangedWeapon/Staff",
            "Staff"
        );
    }

    private static void UpdateAdditionalWeaponTypes(
        SQLiteConnection database)
    {
        database.Execute(
            "INSERT OR IGNORE INTO ItemTypes (ItemTypeId, ItemTypeName) VALUES (?, ?)",
            RangedWeaponItemTypeId,
            "RangedWeapon"
        );

        string[] meleeWeaponNames =
        {
            "Dagger",
            "Axe",
            "Spear",
            "Hammer",
            "Scythe",
            "Katana",
            "Rapier",
            "Mace"
        };

        foreach (string weaponName in meleeWeaponNames)
        {
            database.Execute(
                "UPDATE Item SET ItemTypeId = ?, EquipmentSlotId = ? WHERE ItemName = ?",
                WeaponItemTypeId,
                SwordEquipmentSlotId,
                weaponName
            );
        }

        string[] bowMaterials =
        {
            "Wooden", "Stone", "Iron", "Steel", "Silver",
            "Gold", "Crystal", "Dark", "Dragon", "Legendary"
        };

        foreach (string material in bowMaterials)
        {
            database.Execute(
                "UPDATE Item SET ItemTypeId = ?, EquipmentSlotId = ? WHERE ItemName = ?",
                RangedWeaponItemTypeId,
                RangedWeaponEquipmentSlotId,
                material + "Bow"
            );
        }

        string[] rangedWeaponNames = { "Crossbow", "Staff" };

        foreach (string weaponName in rangedWeaponNames)
        {
            database.Execute(
                "UPDATE Item SET ItemTypeId = ?, EquipmentSlotId = ? WHERE ItemName = ?",
                RangedWeaponItemTypeId,
                RangedWeaponEquipmentSlotId,
                weaponName
            );
        }
    }

    private static void EnsureSpellEquipmentSlot(
        SQLiteConnection database)
    {
        database.Execute(
            "INSERT OR IGNORE INTO EquipmentSlot (EquipmentSlotId, SlotName) VALUES (?, ?)",
            SpellEquipmentSlotId,
            "Spell"
        );
    }

    private static void MoveEquippedMeleeWeaponsToSwordSlot(
        SQLiteConnection database)
    {
        List<PlayerEquipment> genericWeaponAssignments = database.Query<PlayerEquipment>(
            "SELECT * FROM PlayerEquipment WHERE EquipmentSlotId = ?",
            RangedWeaponEquipmentSlotId);

        foreach (PlayerEquipment assignment in genericWeaponAssignments)
        {
            PlayerHasItem playerItem =
                database.Find<PlayerHasItem>(assignment.PlayerHasItemId);

            if (playerItem == null)
                continue;

            Item item = database.Find<Item>(playerItem.ItemId);

            if (item == null || !IsAdditionalMeleeWeapon(item.ItemName))
                continue;

            List<PlayerEquipment> swordAssignments = database.Query<PlayerEquipment>(
                "SELECT * FROM PlayerEquipment WHERE PlayerId = ? AND EquipmentSlotId = ?",
                assignment.PlayerId,
                SwordEquipmentSlotId);

            // Move existing records only when the sword slot is free. If it is
            // occupied, retain both ownership and equipment records as saved.
            if (swordAssignments.Count > 0)
                continue;

            assignment.EquipmentSlotId = SwordEquipmentSlotId;
            database.Update(assignment);
        }
    }

    private static bool IsAdditionalMeleeWeapon(string itemName)
    {
        switch (itemName)
        {
            case "Dagger":
            case "Axe":
            case "Spear":
            case "Hammer":
            case "Scythe":
            case "Katana":
            case "Rapier":
            case "Mace":
                return true;

            default:
                return false;
        }
    }

    // ==================================================
    // DATABASE SCHEMA VERSION
    // ==================================================

    private static void CreateSchemaVersionTable(
        SQLiteConnection database)
    {
        database.Execute(@"
            CREATE TABLE IF NOT EXISTS DatabaseSchemaVersion
            (
                DatabaseSchemaVersionId INTEGER PRIMARY KEY,
                Version INTEGER NOT NULL,
                UpdatedAt TEXT NOT NULL
            );
        ");
    }

    // ==================================================
    // DROP TABLES
    // ==================================================

    private static void DropTables(SQLiteConnection database)
    {
        database.Execute("DROP TABLE IF EXISTS PlayerActiveSpell;");
        database.Execute("DROP TABLE IF EXISTS PlayerHasSpell;");
        database.Execute("DROP TABLE IF EXISTS PlayerEquipment;");
        database.Execute("DROP TABLE IF EXISTS PlayerLevelCompletion;");
        database.Execute("DROP TABLE IF EXISTS PlayerHasItem;");
        database.Execute("DROP TABLE IF EXISTS PlayerCharacterStats;");
        database.Execute("DROP TABLE IF EXISTS PlayerProgress;");

        database.Execute("DROP TABLE IF EXISTS PlayerMarketOffer;");
        database.Execute("DROP TABLE IF EXISTS ShopOffer;");

        database.Execute("DROP TABLE IF EXISTS ItemStatModifier;");
        database.Execute("DROP TABLE IF EXISTS SpellEffect;");

        database.Execute("DROP TABLE IF EXISTS PlayerMarket;");
        database.Execute("DROP TABLE IF EXISTS MarketSettings;");
        database.Execute("DROP TABLE IF EXISTS StatType;");
        database.Execute("DROP TABLE IF EXISTS Spell;");
        database.Execute("DROP TABLE IF EXISTS Item;");
        database.Execute("DROP TABLE IF EXISTS CharacterLevelDefinition;");
        database.Execute("DROP TABLE IF EXISTS EquipmentSlot;");
        database.Execute("DROP TABLE IF EXISTS ItemTypes;");

        database.Execute("DROP TABLE IF EXISTS GameSettings;");
        database.Execute("DROP TABLE IF EXISTS PlayerSettings;");
        database.Execute("DROP TABLE IF EXISTS Player;");
    }

    // ==================================================
    // CREATE TABLES
    // ==================================================

    private static void CreateTables(SQLiteConnection database)
    {
        database.Execute(@"
            CREATE TABLE IF NOT EXISTS Player
            (
                PlayerId INTEGER PRIMARY KEY AUTOINCREMENT,
                PlayerName TEXT NOT NULL,
                CreatedAt TEXT NOT NULL
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS GameSettings
            (
                GameSettingsId INTEGER PRIMARY KEY
                    CHECK (GameSettingsId = 1),
                AudioLevel REAL NOT NULL
                    CHECK (AudioLevel BETWEEN 0 AND 1),
                MusicLevel REAL NOT NULL
                    CHECK (MusicLevel BETWEEN 0 AND 1),
                Sensitivity REAL NOT NULL
                    CHECK (Sensitivity BETWEEN 0 AND 1),
                ShowStats INTEGER NOT NULL DEFAULT 0
                    CHECK (ShowStats IN (0, 1))
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS MarketSettings
            (
                MarketSettingsId INTEGER PRIMARY KEY
                    CHECK (MarketSettingsId = 1),
                BaseCoinPrice INTEGER NOT NULL
                    CHECK (BaseCoinPrice >= 0),
                BaseDiamondPrice INTEGER NOT NULL
                    CHECK (BaseDiamondPrice >= 0),
                RefreshIntervalMinutes INTEGER NOT NULL
                    CHECK (RefreshIntervalMinutes > 0)
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS PlayerMarket
            (
                PlayerMarketId INTEGER PRIMARY KEY AUTOINCREMENT,
                PlayerId INTEGER NOT NULL UNIQUE,
                CreatedAtUtc TEXT NOT NULL,
                NextRefreshAtUtc TEXT NOT NULL,

                FOREIGN KEY (PlayerId)
                    REFERENCES Player(PlayerId)
                    ON DELETE CASCADE
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS PlayerMarketOffer
            (
                PlayerMarketOfferId INTEGER PRIMARY KEY AUTOINCREMENT,
                PlayerMarketId INTEGER NOT NULL,
                SlotNumber INTEGER NOT NULL
                    CHECK (SlotNumber BETWEEN 1 AND 6),
                ItemId INTEGER NOT NULL,
                CoinPrice INTEGER NOT NULL
                    CHECK (CoinPrice >= 0),
                DiamondPrice INTEGER NOT NULL
                    CHECK (DiamondPrice >= 0),
                IsPurchased INTEGER NOT NULL DEFAULT 0
                    CHECK (IsPurchased IN (0, 1)),
                PurchasedAtUtc TEXT,

                UNIQUE (PlayerMarketId, SlotNumber),

                FOREIGN KEY (PlayerMarketId)
                    REFERENCES PlayerMarket(PlayerMarketId)
                    ON DELETE CASCADE,

                FOREIGN KEY (ItemId)
                    REFERENCES Item(ItemId)
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS ItemTypes
            (
                ItemTypeId INTEGER PRIMARY KEY,
                ItemTypeName TEXT NOT NULL UNIQUE
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS EquipmentSlot
            (
                EquipmentSlotId INTEGER PRIMARY KEY AUTOINCREMENT,
                SlotName TEXT NOT NULL UNIQUE
            );
        ");

        database.Execute(@"
    CREATE TABLE IF NOT EXISTS CharacterLevelDefinition
    (
        CharacterLevelDefinitionId INTEGER PRIMARY KEY AUTOINCREMENT,
        Level INTEGER NOT NULL UNIQUE,
        RequiredTotalXP INTEGER NOT NULL UNIQUE,

        BaseMaxHealth INTEGER NOT NULL,
        BaseMaxMana INTEGER NOT NULL,
        HealthIncrease INTEGER NOT NULL,
        ManaIncrease INTEGER NOT NULL,

        BaseAttack REAL NOT NULL,
        AttackIncrease INTEGER NOT NULL,

        BaseDefense REAL NOT NULL,
        DefenseIncrease INTEGER NOT NULL,

        BaseAttackSpeed REAL NOT NULL,
        AttackSpeedIncrease REAL NOT NULL,

        BaseCriticalChance REAL NOT NULL,
        CriticalChanceIncrease REAL NOT NULL,

        BaseCriticalDamage REAL NOT NULL,
        CriticalDamageIncrease REAL NOT NULL,

        BaseRangedAttack REAL NOT NULL,
        RangedAttackIncrease INTEGER NOT NULL,

        BaseSpellAttack REAL NOT NULL,
        SpellAttackIncrease INTEGER NOT NULL,

        BaseHealingPower REAL NOT NULL,
        HealingPowerIncrease INTEGER NOT NULL,

        BaseMovementSpeed REAL NOT NULL,
        MovementSpeedIncrease REAL NOT NULL
    );
");
        database.Execute(@"
            CREATE TABLE IF NOT EXISTS Item
            (
                ItemId INTEGER PRIMARY KEY AUTOINCREMENT,
                ItemName TEXT NOT NULL UNIQUE,
                ItemTypeId INTEGER NOT NULL,
                EquipmentSlotId INTEGER,
                ItemDescription TEXT,
                ItemImage TEXT NOT NULL,
                IsActive INTEGER NOT NULL
                    CHECK (IsActive IN (0, 1)),
                CoinUniqueness INTEGER NOT NULL
                    CHECK (CoinUniqueness > 0),
                DiamondUniqueness INTEGER NOT NULL
                    CHECK (DiamondUniqueness > 0),
                ItemUniqueness INTEGER NOT NULL
                    CHECK (ItemUniqueness > 0),

                FOREIGN KEY (ItemTypeId)
                    REFERENCES ItemTypes(ItemTypeId),

                FOREIGN KEY (EquipmentSlotId)
                    REFERENCES EquipmentSlot(EquipmentSlotId)
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS Spell
            (
                SpellId INTEGER PRIMARY KEY AUTOINCREMENT,
                SpellName TEXT NOT NULL UNIQUE,
                SpellDescription TEXT,
                ManaCost INTEGER NOT NULL,
                Cooldown REAL NOT NULL,
                BaseDamage REAL NOT NULL,
                IsActive INTEGER NOT NULL
                    CHECK (IsActive IN (0, 1))
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS PlayerProgress
            (
                PlayerProgressId INTEGER PRIMARY KEY AUTOINCREMENT,
                PlayerId INTEGER NOT NULL UNIQUE,
                LastUnlockedLevel INTEGER NOT NULL,
                CurrentLevel INTEGER NOT NULL,

                FOREIGN KEY (PlayerId)
                    REFERENCES Player(PlayerId)
                    ON DELETE CASCADE
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS PlayerCharacterStats
            (
                PlayerCharacterStatsId INTEGER PRIMARY KEY AUTOINCREMENT,
                PlayerId INTEGER NOT NULL UNIQUE,
                TotalXP INTEGER NOT NULL,

                FOREIGN KEY (PlayerId)
                    REFERENCES Player(PlayerId)
                    ON DELETE CASCADE
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS PlayerHasItem
            (
                PlayerHasItemId INTEGER PRIMARY KEY AUTOINCREMENT,
                PlayerId INTEGER NOT NULL,
                ItemId INTEGER NOT NULL,
                Quantity INTEGER NOT NULL
                    CHECK (Quantity >= 0),

                UNIQUE (PlayerId, ItemId),
                UNIQUE (PlayerHasItemId, PlayerId),

                FOREIGN KEY (PlayerId)
                    REFERENCES Player(PlayerId)
                    ON DELETE CASCADE,

                FOREIGN KEY (ItemId)
                    REFERENCES Item(ItemId)
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS StatType
            (
                StatTypeId INTEGER PRIMARY KEY,
                StatTypeName TEXT NOT NULL UNIQUE
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS ItemStatModifier
            (
                ItemStatModifierId INTEGER PRIMARY KEY AUTOINCREMENT,
                ItemId INTEGER NOT NULL,
                StatTypeId INTEGER NOT NULL,
                ModifierValue REAL NOT NULL,

                UNIQUE (ItemId, StatTypeId),

                FOREIGN KEY (ItemId)
                    REFERENCES Item(ItemId)
                    ON DELETE CASCADE,

                FOREIGN KEY (StatTypeId)
                    REFERENCES StatType(StatTypeId)
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS SpellEffect
            (
                SpellEffectId INTEGER PRIMARY KEY AUTOINCREMENT,
                SpellId INTEGER NOT NULL,
                EffectType TEXT NOT NULL,
                EffectValue REAL NOT NULL,
                Duration REAL NOT NULL,

                UNIQUE (SpellId, EffectType),

                FOREIGN KEY (SpellId)
                    REFERENCES Spell(SpellId)
                    ON DELETE CASCADE
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS PlayerEquipment
            (
                PlayerEquipmentId INTEGER PRIMARY KEY AUTOINCREMENT,
                PlayerId INTEGER NOT NULL,
                PlayerHasItemId INTEGER NOT NULL,
                EquipmentSlotId INTEGER NOT NULL,

                UNIQUE (PlayerId, EquipmentSlotId),
                UNIQUE (PlayerId, PlayerHasItemId),

                FOREIGN KEY (PlayerId)
                    REFERENCES Player(PlayerId)
                    ON DELETE CASCADE,

                FOREIGN KEY (PlayerHasItemId, PlayerId)
                    REFERENCES PlayerHasItem(PlayerHasItemId, PlayerId)
                    ON DELETE CASCADE,

                FOREIGN KEY (EquipmentSlotId)
                    REFERENCES EquipmentSlot(EquipmentSlotId)
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS PlayerHasSpell
            (
                PlayerHasSpellId INTEGER PRIMARY KEY AUTOINCREMENT,
                PlayerId INTEGER NOT NULL,
                SpellId INTEGER NOT NULL,

                UNIQUE (PlayerId, SpellId),

                FOREIGN KEY (PlayerId)
                    REFERENCES Player(PlayerId)
                    ON DELETE CASCADE,

                FOREIGN KEY (SpellId)
                    REFERENCES Spell(SpellId)
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS PlayerActiveSpell
            (
                PlayerActiveSpellId INTEGER PRIMARY KEY AUTOINCREMENT,
                PlayerId INTEGER NOT NULL,
                SpellId INTEGER NOT NULL,
                SpellSlot INTEGER NOT NULL
                    CHECK (SpellSlot BETWEEN 1 AND 3),

                UNIQUE (PlayerId, SpellId),
                UNIQUE (PlayerId, SpellSlot),

                FOREIGN KEY (PlayerId, SpellId)
                    REFERENCES PlayerHasSpell(PlayerId, SpellId)
                    ON DELETE CASCADE
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS PlayerLevelCompletion
            (
                PlayerLevelCompletionId INTEGER PRIMARY KEY AUTOINCREMENT,
                PlayerId INTEGER NOT NULL,
                LevelNumber INTEGER NOT NULL,
                CompletedAt TEXT NOT NULL,

                UNIQUE (PlayerId, LevelNumber),

                FOREIGN KEY (PlayerId)
                    REFERENCES Player(PlayerId)
                    ON DELETE CASCADE
            );
        ");

        database.Execute(@"
            CREATE TABLE IF NOT EXISTS ShopOffer
            (
                ShopOfferId INTEGER PRIMARY KEY AUTOINCREMENT,
                ItemId INTEGER,
                SpellId INTEGER,
                CoinPrice INTEGER NOT NULL
                    CHECK (CoinPrice >= 0),
                DiamondPrice INTEGER NOT NULL
                    CHECK (DiamondPrice >= 0),
                IsActive INTEGER NOT NULL
                    CHECK (IsActive IN (0, 1)),

                CHECK (
                    (ItemId IS NOT NULL AND SpellId IS NULL)
                    OR
                    (ItemId IS NULL AND SpellId IS NOT NULL)
                ),

                FOREIGN KEY (ItemId)
                    REFERENCES Item(ItemId),

                FOREIGN KEY (SpellId)
                    REFERENCES Spell(SpellId)
            );
        ");
    }

    // ==================================================
    // SEED DATA
    // ==================================================

    private static void SeedData(SQLiteConnection database)
    {
        InsertGameSettings(database);
        InsertMarketSettings(database);
        InsertItemTypes(database);
        InsertEquipmentSlots(database);
        InsertCharacterLevels(database);
        InsertSpells(database);
        InsertStatTypes(database);
        InsertItems(database);
        InsertShopOffers(database);
    }

    private static void InsertGameSettings(SQLiteConnection database)
    {
        database.Insert(new GameSettings
        {
            GameSettingsId = 1,
            AudioLevel = 1f,
            MusicLevel = 1f,
            Sensitivity = 1f,
            ShowStats=false
        });
    }

    private static void InsertMarketSettings(SQLiteConnection database)
    {
        database.Insert(new MarketSettings
        {
            MarketSettingsId = 1,
            BaseCoinPrice = 10,
            BaseDiamondPrice = 100,
            RefreshIntervalMinutes = 30
        });
    }

    private static void InsertItemTypes(SQLiteConnection database)
    {
        database.Insert(new ItemType
        {
            ItemTypeId = 1,
            ItemTypeName = "Collectable"
        });

        database.Insert(new ItemType
        {
            ItemTypeId = 2,
            ItemTypeName = "Armor"
        });

        database.Insert(new ItemType
        {
            ItemTypeId = 3,
            ItemTypeName = "Weapon"
        });

        database.Insert(new ItemType
        {
            ItemTypeId = 4,
            ItemTypeName = "Magic"
        });

        database.Insert(new ItemType
        {
            ItemTypeId = RangedWeaponItemTypeId,
            ItemTypeName = "RangedWeapon"
        });
    }

    private static void InsertEquipmentSlots(SQLiteConnection database)
    {
        string[] slots =
        {
            "Helmet",
            "Bracers",
            "Chest",
            "Legs",
            "Boots",
            "Shield",
            "Sword",
            "Weapon",
            "Spell"
        };

        for (int i = 0; i < slots.Length; i++)
        {
            database.Insert(new EquipmentSlot
            {
                EquipmentSlotId = i + 1,
                SlotName = slots[i]
            });
        }
    }

    private static void InsertCharacterLevels(SQLiteConnection database)
    {
        int[] requiredXP =
        {
        0, 100, 300, 600, 1000,
        1500, 2100, 2800, 3600, 4500,
        5500, 6600, 7800, 9100, 10500,
        12000, 13600, 15300, 17100, 19000
    };

        for (int level = 1; level <= 20; level++)
        {
            database.Insert(new CharacterLevelDefinition
            {
                CharacterLevelDefinitionId = level,
                Level = level,
                RequiredTotalXP = requiredXP[level - 1],

                // Health ve Mana
                BaseMaxHealth = 100,
                HealthIncrease = 10,

                BaseMaxMana = 100,
                ManaIncrease = 5,

                // Attack
                BaseAttack = 50,
                AttackIncrease = 5,

                // Defense
                BaseDefense = 0,
                DefenseIncrease = 2,

                // Attack Speed
                BaseAttackSpeed = 5f,
                AttackSpeedIncrease = 0.1f,

                // Critical Chance
                BaseCriticalChance = 5f,
                CriticalChanceIncrease = 0.5f,

                // Critical Damage
                BaseCriticalDamage = 1.5f,
                CriticalDamageIncrease = 0.05f,

                // Ranged Attack
                BaseRangedAttack = 50,
                RangedAttackIncrease = 5,

                // Spell Attack
                BaseSpellAttack = 0,
                SpellAttackIncrease = 5,

                // Healing Power
                BaseHealingPower = 0,
                HealingPowerIncrease = 2,

                // Movement Speed
                BaseMovementSpeed = 30f,
                MovementSpeedIncrease = 1f
            });
        }
    }
    // ==================================================
    // SPELLS
    // ==================================================

    private static void InsertSpells(SQLiteConnection database)
    {
        Spell[] spells =
        {
            new Spell
            {
                SpellName = "Fireball",
                SpellDescription = "Launches a fireball that burns enemies.",
                ManaCost = 15,
                Cooldown = 2f,
                BaseDamage = 35f,
                IsActive = 1
            },
            new Spell
            {
                SpellName = "IceBlast",
                SpellDescription = "Slows enemies with an ice blast.",
                ManaCost = 18,
                Cooldown = 3f,
                BaseDamage = 25f,
                IsActive = 1
            },
            new Spell
            {
                SpellName = "LightningStrike",
                SpellDescription = "Strikes enemies with powerful lightning.",
                ManaCost = 25,
                Cooldown = 4f,
                BaseDamage = 45f,
                IsActive = 1
            },
            new Spell
            {
                SpellName = "HealingLight",
                SpellDescription = "Restores the player's health.",
                ManaCost = 20,
                Cooldown = 5f,
                BaseDamage = 0f,
                IsActive = 1
            },
            new Spell
            {
                SpellName = "PoisonCloud",
                SpellDescription = "Creates a poisonous cloud.",
                ManaCost = 22,
                Cooldown = 5f,
                BaseDamage = 10f,
                IsActive = 1
            },
            new Spell
            {
                SpellName = "WindSlash",
                SpellDescription = "Launches a sharp blade of wind.",
                ManaCost = 12,
                Cooldown = 1.5f,
                BaseDamage = 30f,
                IsActive = 1
            },
            new Spell
            {
                SpellName = "EarthSpike",
                SpellDescription = "Summons a spike from the ground.",
                ManaCost = 20,
                Cooldown = 3.5f,
                BaseDamage = 40f,
                IsActive = 1
            },
            new Spell
            {
                SpellName = "ShadowBolt",
                SpellDescription = "Launches a dark projectile that steals life.",
                ManaCost = 20,
                Cooldown = 2.5f,
                BaseDamage = 38f,
                IsActive = 1
            },
            new Spell
            {
                SpellName = "HolyBeam",
                SpellDescription = "Fires a powerful beam of holy energy.",
                ManaCost = 30,
                Cooldown = 5f,
                BaseDamage = 55f,
                IsActive = 1
            },
            new Spell
            {
                SpellName = "DragonFlame",
                SpellDescription = "Unleashes powerful dragon fire.",
                ManaCost = 40,
                Cooldown = 8f,
                BaseDamage = 70f,
                IsActive = 1
            }
        };

        foreach (Spell spell in spells)
        {
            database.Insert(spell);
        }

        InsertSpellEffects(database);
    }

    private static void InsertSpellEffects(SQLiteConnection database)
    {
        AddSpellEffect(database, "Fireball", "Burn", 8f, 3f);
        AddSpellEffect(database, "IceBlast", "Slow", 40f, 3f);
        AddSpellEffect(database, "LightningStrike", "Stun", 1f, 1f);
        AddSpellEffect(database, "HealingLight", "Heal", 40f, 0f);
        AddSpellEffect(database, "PoisonCloud", "Poison", 6f, 5f);
        AddSpellEffect(database, "WindSlash", "Knockback", 5f, 0f);
        AddSpellEffect(database, "EarthSpike", "Slow", 30f, 2f);
        AddSpellEffect(database, "ShadowBolt", "LifeSteal", 20f, 0f);
        AddSpellEffect(database, "HolyBeam", "Damage", 55f, 0f);
        AddSpellEffect(database, "DragonFlame", "Burn", 15f, 4f);
    }

    private static void AddSpellEffect(
        SQLiteConnection database,
        string spellName,
        string effectType,
        float effectValue,
        float duration)
    {
        int spellId = database.ExecuteScalar<int>(
            "SELECT SpellId FROM Spell WHERE SpellName = ?",
            spellName
        );

        database.Insert(new SpellEffect
        {
            SpellId = spellId,
            EffectType = effectType,
            EffectValue = effectValue,
            Duration = duration
        });
    }

    // ==================================================
    // STAT TYPES
    // ==================================================

    private static void InsertStatTypes(SQLiteConnection database)
    {
        foreach (StatType statType in Enum.GetValues(typeof(StatType)))
        {
            int statTypeId = Convert.ToInt32(statType);
            string statTypeName = Enum.GetName(typeof(StatType), statType);

            database.Execute(
                "INSERT OR IGNORE INTO StatType (StatTypeId, StatTypeName) VALUES (?, ?)",
                statTypeId,
                statTypeName
            );
        }
    }

    // ==================================================
    // ITEMS
    // ==================================================

    private static void InsertItems(SQLiteConnection database)
    {
        AddItem(
            database,
            "Coin",
            1,
            null,
            "Basic game currency.",
            "Items/Currency/Coin",
            1,
            2,
            6
        );

        AddItem(
            database,
            "Diamond",
            1,
            null,
            "Rare game currency.",
            "Items/Currency/Diamond",
            1,
            2,
            6
        );

        InsertArmorItems(database);
        InsertSwordItems(database);
        InsertBowItems(database);
        InsertAdditionalWeaponItems(database);
    }

    // ==================================================
    // ARMOR AND SHIELDS
    // ==================================================

    private static void InsertArmorItems(SQLiteConnection database)
    {
        string[] materials =
        {
            "Cloth",
            "Leather",
            "Wooden",
            "Stone",
            "Iron",
            "Steel",
            "Silver",
            "Gold",
            "Crystal",
            "Platinum"
        };

        int[] materialDefense =
        {
            1, 2, 2, 3, 4, 5, 6, 7, 8, 10
        };

        string[] armorParts =
        {
            "Helmet",
            "Bracers",
            "Chest",
            "Legs",
            "Boots",
            "Shield"
        };

        int[] slotIds =
        {
            1, 2, 3, 4, 5, 6
        };

        int[] defenseMultipliers =
        {
            2, 2, 5, 3, 2, 6
        };

        for (int materialIndex = 0;
             materialIndex < materials.Length;
             materialIndex++)
        {
            for (int partIndex = 0;
                 partIndex < armorParts.Length;
                 partIndex++)
            {
                string itemName =
                    materials[materialIndex] + armorParts[partIndex];

                int defense =
                    materialDefense[materialIndex] *
                    defenseMultipliers[partIndex];

                int[] uniqueness = GetArmorMaterialUniqueness(
                    materials[materialIndex]
                );

                AddEquipmentItem(
                    database,
                    itemName,
                    2,
                    slotIds[partIndex],
                    materials[materialIndex] + " " +
                    armorParts[partIndex] + ".",
                    GetArmorImagePath(armorParts[partIndex], itemName),
                    uniqueness[0],
                    uniqueness[1],
                    uniqueness[2],
                    new StatModifier(StatType.Defense, defense),
                    GetArmorSecondaryModifier(partIndex, materialDefense[materialIndex])
                );
            }
        }
    }

    private static StatModifier GetArmorSecondaryModifier(
        int partIndex,
        int materialValue)
    {
        switch (partIndex)
        {
            case 0:
                return new StatModifier(
                    StatType.CriticalChance,
                    materialValue * 0.1f
                );

            case 1:
                return new StatModifier(
                    StatType.AttackSpeed,
                    materialValue * 0.01f
                );

            case 2:
                return new StatModifier(
                    StatType.Attack,
                    materialValue * 0.5f
                );

            case 3:
                return new StatModifier(
                    StatType.MaxHealth,
                    materialValue * 2f
                );

            case 4:
                return new StatModifier(
                    StatType.MovementSpeed,
                    materialValue * 0.1f
                );

            case 5:
                return new StatModifier(
                    StatType.CriticalDamage,
                    materialValue * 0.02f
                );

            default:
                throw new InvalidOperationException(
                    "Unknown armor part index: " + partIndex
                );
        }
    }

    // ==================================================
    // SWORDS
    // ==================================================

    private static void InsertSwordItems(SQLiteConnection database)
    {
        string[] materials =
        {
            "Wooden",
            "Stone",
            "Iron",
            "Steel",
            "Silver",
            "Gold",
            "Crystal",
            "Dark",
            "Dragon",
            "Legendary"
        };

        int[] attackValues =
        {
            5, 10, 15, 20, 25,
            30, 38, 42, 50, 60
        };

        for (int i = 0; i < materials.Length; i++)
        {
            int[] uniqueness = GetWeaponMaterialUniqueness(materials[i]);

            AddEquipmentItem(
                database,
                materials[i] + "Sword",
                3,
                7,
                materials[i] + " sword.",
                "Items/Sword/" + materials[i] + "Sword",
                uniqueness[0],
                uniqueness[1],
                uniqueness[2],
                new StatModifier(StatType.Attack, attackValues[i]),
                new StatModifier(StatType.CriticalChance, 0.5f + i * 0.15f),
                new StatModifier(StatType.HealingPower, i * 0.25f)
            );
        }
    }

    // ==================================================
    // BOWS
    // ==================================================

    private static void InsertBowItems(SQLiteConnection database)
    {
        string[] materials =
        {
            "Wooden",
            "Stone",
            "Iron",
            "Steel",
            "Silver",
            "Gold",
            "Crystal",
            "Dark",
            "Dragon",
            "Legendary"
        };

        int[] attackValues =
        {
            4, 8, 12, 16, 20,
            24, 30, 34, 42, 50
        };

        for (int i = 0; i < materials.Length; i++)
        {
            int[] uniqueness = GetWeaponMaterialUniqueness(materials[i]);

            AddEquipmentItem(
                database,
                materials[i] + "Bow",
                RangedWeaponItemTypeId,
                8,
                materials[i] + " bow with built-in unlimited ammunition. No separate ammunition is required.",
                "Items/RangedWeapon/" + materials[i] + "Bow",
                uniqueness[0],
                uniqueness[1],
                uniqueness[2],
                new StatModifier(StatType.RangedAttack, attackValues[i]),
                new StatModifier(StatType.CriticalChance, 0.5f + i * 0.1f),
                new StatModifier(StatType.AttackSpeed, 0.02f + i * 0.01f)
            );
        }
    }

    // ==================================================
    // ADDITIONAL WEAPONS
    // ==================================================

    private static void InsertAdditionalWeaponItems(
        SQLiteConnection database)
    {
        string[] weaponNames =
        {
            "Dagger",
            "Axe",
            "Spear",
            "Hammer",
            "Scythe",
            "Katana",
            "Rapier",
            "Mace",
            "Crossbow",
            "Staff"
        };

        int[] attackValues =
        {
            12, 22, 20, 28, 32,
            30, 24, 26, 25, 18
        };

        int[] itemUniquenessValues =
        {
            3, 9, 7, 13, 17,
            15, 11, 11, 11, 5
        };

        int[] coinUniquenessValues =
        {
            2, 8, 8, 12, 16,
            16, 10, 12, 10, 4
        };

        int[] diamondUniquenessValues =
        {
            10, 14, 14, 18, 22,
            22, 18, 18, 18, 10
        };

        for (int i = 0; i < weaponNames.Length; i++)
        {
            string weaponName = weaponNames[i];

            bool isCrossbow = weaponName == "Crossbow";
            bool isStaff = weaponName == "Staff";
            bool isRangedWeapon = isCrossbow || isStaff;

            if (isCrossbow)
            {
                AddEquipmentItem(
                    database,
                    weaponName,
                    RangedWeaponItemTypeId,
                    8,
                    "Crossbow with built-in unlimited ammunition. No separate ammunition is required.",
                    "Items/RangedWeapon/Crossbow",
                    itemUniquenessValues[i],
                    coinUniquenessValues[i],
                    diamondUniquenessValues[i],
                    new StatModifier(StatType.RangedAttack, attackValues[i]),
                    new StatModifier(StatType.CriticalDamage, 0.15f)
                );
            }
            else if (isStaff)
            {
                AddEquipmentItem(
                    database,
                    weaponName,
                    RangedWeaponItemTypeId,
                    8,
                    "Staff weapon.",
                    "Items/RangedWeapon/Staff",
                    itemUniquenessValues[i],
                    coinUniquenessValues[i],
                    diamondUniquenessValues[i],
                    new StatModifier(StatType.MagicAttack, attackValues[i]),
                    new StatModifier(StatType.HealingPower, 5f)
                );
            }
            else
            {
                AddEquipmentItem(
                    database,
                    weaponName,
                    3,
                    SwordEquipmentSlotId,
                    weaponName + " weapon.",
                    "Items/AdditionalWeapons/" + weaponName,
                    itemUniquenessValues[i],
                    coinUniquenessValues[i],
                    diamondUniquenessValues[i],
                    new StatModifier(StatType.Attack, attackValues[i]),
                    new StatModifier(StatType.AttackSpeed, 0.05f),
                    new StatModifier(StatType.CriticalChance, 1f)
                );
            }
        }
    }

    private static string GetArmorImagePath(
        string armorPart,
        string itemName)
    {
        switch (armorPart)
        {
            case "Helmet":
                return "Items/Helmet/" + itemName;

            case "Bracers":
                return "Items/ArmArmor/" + itemName;

            case "Chest":
                return "Items/ChestArmor/" + itemName;

            case "Legs":
                return "Items/LegArmor/" + itemName;

            case "Boots":
                return "Items/Boots/" + itemName;

            case "Shield":
                return "Items/Shield/" + itemName;

            default:
                throw new InvalidOperationException(
                    "Unknown armor part: " + armorPart
                );
        }
    }

    // ==================================================
    // ITEM HELPERS
    // ==================================================

    private static void AddItem(
        SQLiteConnection database,
        string itemName,
        int itemTypeId,
        int? equipmentSlotId,
        string description,
        string itemImage,
        int itemUniqueness,
        int coinUniqueness,
        int diamondUniqueness)
    {
        database.Insert(new Item
        {
            ItemName = itemName,
            ItemTypeId = itemTypeId,
            EquipmentSlotId = equipmentSlotId,
            ItemDescription = description,
            ItemImage = itemImage,
            IsActive = 1,
            CoinUniqueness = coinUniqueness,
            DiamondUniqueness = diamondUniqueness,
            ItemUniqueness = itemUniqueness
        });
    }

    private static void AddEquipmentItem(
        SQLiteConnection database,
        string itemName,
        int itemTypeId,
        int equipmentSlotId,
        string description,
        string itemImage,
        int itemUniqueness,
        int coinUniqueness,
        int diamondUniqueness,
        params StatModifier[] modifiers)
    {
        Item item = new Item
        {
            ItemName = itemName,
            ItemTypeId = itemTypeId,
            EquipmentSlotId = equipmentSlotId,
            ItemDescription = description,
            ItemImage = itemImage,
            IsActive = 1,
            CoinUniqueness = coinUniqueness,
            DiamondUniqueness = diamondUniqueness,
            ItemUniqueness = itemUniqueness
        };

        database.Insert(item);

        foreach (StatModifier modifier in modifiers)
        {
            database.Insert(new ItemStatModifier
            {
                ItemId = item.ItemId,
                StatType = modifier.StatType,
                ModifierValue = modifier.ModifierValue
            });
        }
    }

    private struct StatModifier
    {
        public StatType StatType { get; }
        public float ModifierValue { get; }

        public StatModifier(StatType statType, float modifierValue)
        {
            StatType = statType;
            ModifierValue = modifierValue;
        }
    }

    // ==================================================
    // ITEM UNIQUENESS VALUES
    // ==================================================

    private static int[] GetArmorMaterialUniqueness(string material)
    {
        switch (material)
        {
            case "Cloth": return GetUniquenessValues(1);
            case "Leather": return GetUniquenessValues(3);
            case "Wooden": return GetUniquenessValues(5);
            case "Stone": return GetUniquenessValues(7);
            case "Iron": return GetUniquenessValues(9);
            case "Steel": return GetUniquenessValues(11);
            case "Silver": return GetUniquenessValues(13);
            case "Gold": return GetUniquenessValues(15);
            case "Crystal": return GetUniquenessValues(17);
            case "Platinum": return GetUniquenessValues(19);
            default:
                throw new InvalidOperationException(
                    "Unknown armor material: " + material
                );
        }
    }

    private static int[] GetWeaponMaterialUniqueness(string material)
    {
        switch (material)
        {
            case "Wooden": return GetUniquenessValues(1);
            case "Stone": return GetUniquenessValues(3);
            case "Iron": return GetUniquenessValues(5);
            case "Steel": return GetUniquenessValues(7);
            case "Silver": return GetUniquenessValues(9);
            case "Gold": return GetUniquenessValues(11);
            case "Crystal": return GetUniquenessValues(13);
            case "Dark": return GetUniquenessValues(15);
            case "Dragon": return GetUniquenessValues(17);
            case "Legendary": return GetUniquenessValues(19);
            default:
                throw new InvalidOperationException(
                    "Unknown weapon material: " + material
                );
        }
    }

    private static int[] GetUniquenessValues(int itemUniqueness)
    {
        switch (itemUniqueness)
        {
            case 1: return new[] { 1, 2, 6 };
            case 3: return new[] { 3, 2, 10 };
            case 5: return new[] { 5, 4, 10 };
            case 7: return new[] { 7, 8, 14 };
            case 9: return new[] { 9, 8, 14 };
            case 11: return new[] { 11, 12, 18 };
            case 13: return new[] { 13, 12, 18 };
            case 15: return new[] { 15, 16, 22 };
            case 17: return new[] { 17, 16, 22 };
            case 19: return new[] { 19, 18, 26 };
            default:
                throw new InvalidOperationException(
                    "Unsupported item uniqueness: " + itemUniqueness
                );
        }
    }

    // ==================================================
    // SHOP OFFERS
    // ==================================================

    private static void InsertShopOffers(SQLiteConnection database)
    {
        InsertArmorShopOffers(database);
        InsertSwordShopOffers(database);
        InsertBowShopOffers(database);
        InsertAdditionalWeaponShopOffers(database);
        InsertSpellShopOffers(database);
    }

    private static void InsertArmorShopOffers(
        SQLiteConnection database)
    {
        string[] materials =
        {
            "Cloth",
            "Leather",
            "Wooden",
            "Stone",
            "Iron",
            "Steel",
            "Silver",
            "Gold",
            "Crystal",
            "Platinum"
        };

        int[] coinPrices =
        {
            20, 40, 60, 100, 180,
            300, 450, 650, 900, 1300
        };

        int[] diamondPrices =
        {
            0, 0, 0, 0, 1,
            2, 3, 4, 6, 8
        };

        string[] armorParts =
        {
            "Helmet",
            "Bracers",
            "Chest",
            "Legs",
            "Boots",
            "Shield"
        };

        for (int materialIndex = 0;
             materialIndex < materials.Length;
             materialIndex++)
        {
            for (int partIndex = 0;
                 partIndex < armorParts.Length;
                 partIndex++)
            {
                string itemName =
                    materials[materialIndex] + armorParts[partIndex];

                AddItemShopOffer(
                    database,
                    itemName,
                    coinPrices[materialIndex],
                    diamondPrices[materialIndex]
                );
            }
        }
    }

    private static void InsertSwordShopOffers(
        SQLiteConnection database)
    {
        string[] swordNames =
        {
            "WoodenSword",
            "StoneSword",
            "IronSword",
            "SteelSword",
            "SilverSword",
            "GoldSword",
            "CrystalSword",
            "DarkSword",
            "DragonSword",
            "LegendarySword"
        };

        int[] coinPrices =
        {
            50, 100, 180, 280, 400,
            550, 750, 950, 1300, 1800
        };

        int[] diamondPrices =
        {
            0, 0, 1, 1, 2,
            3, 4, 5, 7, 10
        };

        for (int i = 0; i < swordNames.Length; i++)
        {
            AddItemShopOffer(
                database,
                swordNames[i],
                coinPrices[i],
                diamondPrices[i]
            );
        }
    }

    private static void InsertBowShopOffers(
        SQLiteConnection database)
    {
        string[] bowNames =
        {
            "WoodenBow",
            "StoneBow",
            "IronBow",
            "SteelBow",
            "SilverBow",
            "GoldBow",
            "CrystalBow",
            "DarkBow",
            "DragonBow",
            "LegendaryBow"
        };

        int[] coinPrices =
        {
            45, 90, 160, 250, 360,
            500, 700, 900, 1200, 1700
        };

        int[] diamondPrices =
        {
            0, 0, 1, 1, 2,
            3, 4, 5, 7, 10
        };

        for (int i = 0; i < bowNames.Length; i++)
        {
            AddItemShopOffer(
                database,
                bowNames[i],
                coinPrices[i],
                diamondPrices[i]
            );
        }
    }

    private static void InsertAdditionalWeaponShopOffers(
        SQLiteConnection database)
    {
        string[] weaponNames =
        {
            "Dagger",
            "Axe",
            "Spear",
            "Hammer",
            "Scythe",
            "Katana",
            "Rapier",
            "Mace",
            "Crossbow",
            "Staff"
        };

        int[] coinPrices =
        {
            120, 220, 200, 280, 350,
            400, 320, 300, 380, 250
        };

        int[] diamondPrices =
        {
            0, 1, 1, 1, 2,
            2, 1, 1, 2, 1
        };

        for (int i = 0; i < weaponNames.Length; i++)
        {
            AddItemShopOffer(
                database,
                weaponNames[i],
                coinPrices[i],
                diamondPrices[i]
            );
        }
    }

    private static void InsertSpellShopOffers(
        SQLiteConnection database)
    {
        string[] spellNames =
        {
            "Fireball",
            "IceBlast",
            "LightningStrike",
            "HealingLight",
            "PoisonCloud",
            "WindSlash",
            "EarthSpike",
            "ShadowBolt",
            "HolyBeam",
            "DragonFlame"
        };

        int[] coinPrices =
        {
            150, 200, 300, 250, 350,
            150, 250, 400, 550, 800
        };

        int[] diamondPrices =
        {
            0, 0, 1, 0, 1,
            0, 1, 2, 3, 5
        };

        for (int i = 0; i < spellNames.Length; i++)
        {
            AddSpellShopOffer(
                database,
                spellNames[i],
                coinPrices[i],
                diamondPrices[i]
            );
        }
    }

    private static void AddItemShopOffer(
        SQLiteConnection database,
        string itemName,
        int coinPrice,
        int diamondPrice)
    {
        int itemId = database.ExecuteScalar<int>(
            "SELECT ItemId FROM Item WHERE ItemName = ?",
            itemName
        );

        if (itemId <= 0)
        {
            throw new InvalidOperationException(
                "Shop item not found: " + itemName
            );
        }

        database.Insert(new ShopOffer
        {
            ItemId = itemId,
            SpellId = null,
            CoinPrice = coinPrice,
            DiamondPrice = diamondPrice,
            IsActive = 1
        });
    }

    private static void AddSpellShopOffer(
        SQLiteConnection database,
        string spellName,
        int coinPrice,
        int diamondPrice)
    {
        int spellId = database.ExecuteScalar<int>(
            "SELECT SpellId FROM Spell WHERE SpellName = ?",
            spellName
        );

        if (spellId <= 0)
        {
            throw new InvalidOperationException(
                "Shop spell not found: " + spellName
            );
        }

        database.Insert(new ShopOffer
        {
            ItemId = null,
            SpellId = spellId,
            CoinPrice = coinPrice,
            DiamondPrice = diamondPrice,
            IsActive = 1
        });
    }
}
