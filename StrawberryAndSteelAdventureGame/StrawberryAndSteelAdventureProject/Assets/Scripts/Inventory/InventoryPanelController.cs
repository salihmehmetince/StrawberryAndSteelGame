using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryPanelController : MonoBehaviour
{
    private enum InventoryCategory
    {
        All,
        Chest,
        Swords,
        Bracers,
        RangedWeapons,
        Legs,
        Shields,
        Boots,
        Helmets,
        Others
    }

    [Header("Inventory UI")]
    [SerializeField] private RectTransform AllItems;

    [Header("Category Buttons")]
    [SerializeField] private Button AllButton;
    [SerializeField] private Button ChestButton;
    [SerializeField] private Button SwordsButton;
    [SerializeField] private Button BracersButton;
    [SerializeField] private Button RangedWeaponsButton;
    [SerializeField] private Button LegsButton;
    [SerializeField] private Button ShieldsButton;
    [SerializeField] private Button BootsButton;
    [SerializeField] private Button HelmetsButton;
    [SerializeField] private Button OthersButton;

    [Header("Selected Item UI")]
    [SerializeField] private Image ItemIcon;
    [SerializeField] private TMP_Text ItemName;
    [SerializeField] private TMP_Text ItemsStatsText;
    [SerializeField] private Button EquipButton;
    [SerializeField] private Button UnequipButton;

    [Header("Character Stats UI")]
    [SerializeField] private TMP_Text AttackText;
    [SerializeField] private TMP_Text DefenceText;
    [SerializeField] private TMP_Text HealthText;
    [SerializeField] private TMP_Text HealingText;
    [SerializeField] private TMP_Text ManaText;
    [SerializeField] private TMP_Text MovementSpeedText;
    [SerializeField] private TMP_Text AttackSpeedText;
    [SerializeField] private TMP_Text CriticalChanceText;
    [SerializeField] private TMP_Text CriticalDamageText;
    [SerializeField] private TMP_Text RangedAttackText;
    [SerializeField] private TMP_Text SpellAttackText;

    [Header("Equipment Part Buttons")]
    [SerializeField] private Button HelmetsEquipmentButton;
    [SerializeField] private Button SwordsEquipmentButton;
    [SerializeField] private Button ShieldsEquipmentButton;
    [SerializeField] private Button BracersEquipmentButton;
    [SerializeField] private Button LegsEquipmentButton;
    [SerializeField] private Button RangedWeaponEquipmentButton;
    [SerializeField] private Button ChestEquipmentButton;
    [SerializeField] private Button BootsEquipmentButton;

    [Header("Grid Settings")]
    [SerializeField] private int ColumnCount = 5;
    [SerializeField] private float CellSpacing = 8f;
    [SerializeField] private float CellPadding = 6f;
    [SerializeField] private float ScrollbarWidth = 14f;

    private ScrollRect scrollRect;
    private RectTransform viewport;
    private RectTransform content;
    private GridLayoutGroup gridLayout;

    private readonly List<InventoryItemSlotUI> itemSlots =
        new List<InventoryItemSlotUI>();

    private InventoryItemSlotUI selectedSlot;

    private InventoryCategory currentCategory =
        InventoryCategory.All;

    private Image helmetsEquipmentImage;
    private Image swordsEquipmentImage;
    private Image shieldsEquipmentImage;
    private Image bracersEquipmentImage;
    private Image legsEquipmentImage;
    private Image rangedWeaponEquipmentImage;
    private Image chestEquipmentImage;
    private Image bootsEquipmentImage;

    private Sprite defaultHelmetsSprite;
    private Sprite defaultSwordsSprite;
    private Sprite defaultShieldsSprite;
    private Sprite defaultBracersSprite;
    private Sprite defaultLegsSprite;
    private Sprite defaultRangedWeaponSprite;
    private Sprite defaultChestSprite;
    private Sprite defaultBootsSprite;

    private void Start()
    {
        CacheEquipmentButtonImages();

        CreateScrollView();
        ConnectCategoryButtons();
        ConnectEquipmentButtons();

        LoadInventoryItems(InventoryCategory.All);
        RefreshEquipmentPart();
        RefreshCharacterStats();
        ClearItemDetails();
    }

    private void CacheEquipmentButtonImages()
    {
        helmetsEquipmentImage = GetButtonImage(HelmetsEquipmentButton);
        swordsEquipmentImage = GetButtonImage(SwordsEquipmentButton);
        shieldsEquipmentImage = GetButtonImage(ShieldsEquipmentButton);
        bracersEquipmentImage = GetButtonImage(BracersEquipmentButton);
        legsEquipmentImage = GetButtonImage(LegsEquipmentButton);
        rangedWeaponEquipmentImage = GetButtonImage(RangedWeaponEquipmentButton);
        chestEquipmentImage = GetButtonImage(ChestEquipmentButton);
        bootsEquipmentImage = GetButtonImage(BootsEquipmentButton);

        defaultHelmetsSprite = GetDefaultSprite(helmetsEquipmentImage);
        defaultSwordsSprite = GetDefaultSprite(swordsEquipmentImage);
        defaultShieldsSprite = GetDefaultSprite(shieldsEquipmentImage);
        defaultBracersSprite = GetDefaultSprite(bracersEquipmentImage);
        defaultLegsSprite = GetDefaultSprite(legsEquipmentImage);
        defaultRangedWeaponSprite = GetDefaultSprite(rangedWeaponEquipmentImage);
        defaultChestSprite = GetDefaultSprite(chestEquipmentImage);
        defaultBootsSprite = GetDefaultSprite(bootsEquipmentImage);
    }

    private Image GetButtonImage(Button button)
    {
        if (button == null)
            return null;

        Image image = button.targetGraphic as Image;

        if (image == null)
            image = button.GetComponent<Image>();

        return image;
    }

    private Sprite GetDefaultSprite(Image image)
    {
        return image != null ? image.sprite : null;
    }

    private void ConnectEquipmentButtons()
    {
        if (EquipButton != null)
            EquipButton.onClick.AddListener(EquipSelectedItem);

        if (UnequipButton != null)
            UnequipButton.onClick.AddListener(UnequipSelectedItem);
    }

    private void ConnectCategoryButtons()
    {
        AddCategoryListener(AllButton, InventoryCategory.All);
        AddCategoryListener(ChestButton, InventoryCategory.Chest);
        AddCategoryListener(SwordsButton, InventoryCategory.Swords);
        AddCategoryListener(BracersButton, InventoryCategory.Bracers);
        AddCategoryListener(RangedWeaponsButton, InventoryCategory.RangedWeapons);
        AddCategoryListener(LegsButton, InventoryCategory.Legs);
        AddCategoryListener(ShieldsButton, InventoryCategory.Shields);
        AddCategoryListener(BootsButton, InventoryCategory.Boots);
        AddCategoryListener(HelmetsButton, InventoryCategory.Helmets);
        AddCategoryListener(OthersButton, InventoryCategory.Others);
    }

    private void AddCategoryListener(
        Button button,
        InventoryCategory category)
    {
        if (button == null)
            return;

        button.onClick.AddListener(
            () => LoadInventoryItems(category)
        );
    }

    private void CreateScrollView()
    {
        scrollRect = AllItems.GetComponent<ScrollRect>();

        if (scrollRect == null)
            scrollRect = AllItems.gameObject.AddComponent<ScrollRect>();

        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.inertia = true;
        scrollRect.scrollSensitivity = 30f;

        GameObject viewportObject = new GameObject(
            "InventoryViewport",
            typeof(RectTransform),
            typeof(RectMask2D)
        );

        viewportObject.transform.SetParent(AllItems, false);

        viewport = viewportObject.GetComponent<RectTransform>();

        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = Vector2.zero;
        viewport.offsetMax = new Vector2(-ScrollbarWidth, 0f);

        GameObject contentObject = new GameObject(
            "InventoryContent",
            typeof(RectTransform),
            typeof(GridLayoutGroup),
            typeof(ContentSizeFitter)
        );

        contentObject.transform.SetParent(viewport, false);

        content = contentObject.GetComponent<RectTransform>();

        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.offsetMin = Vector2.zero;
        content.offsetMax = Vector2.zero;

        gridLayout = contentObject.GetComponent<GridLayoutGroup>();

        gridLayout.startCorner = GridLayoutGroup.Corner.UpperLeft;
        gridLayout.startAxis = GridLayoutGroup.Axis.Horizontal;
        gridLayout.childAlignment = TextAnchor.UpperLeft;
        gridLayout.constraint =
            GridLayoutGroup.Constraint.FixedColumnCount;
        gridLayout.constraintCount = ColumnCount;
        gridLayout.spacing = new Vector2(CellSpacing, CellSpacing);
        gridLayout.padding = new RectOffset(
            (int)CellPadding,
            (int)CellPadding,
            (int)CellPadding,
            (int)CellPadding
        );

        ContentSizeFitter fitter =
            contentObject.GetComponent<ContentSizeFitter>();

        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        CreateVerticalScrollbar();

        scrollRect.viewport = viewport;
        scrollRect.content = content;

        scrollRect.verticalScrollbar = AllItems
            .Find("InventoryScrollbar")
            .GetComponent<Scrollbar>();

        scrollRect.verticalScrollbarVisibility =
            ScrollRect.ScrollbarVisibility.AutoHide;
    }

    private void CreateVerticalScrollbar()
    {
        GameObject scrollbarObject = new GameObject(
            "InventoryScrollbar",
            typeof(RectTransform),
            typeof(Image),
            typeof(Scrollbar)
        );

        scrollbarObject.transform.SetParent(AllItems, false);

        RectTransform scrollbarRect =
            scrollbarObject.GetComponent<RectTransform>();

        scrollbarRect.anchorMin = new Vector2(1f, 0f);
        scrollbarRect.anchorMax = new Vector2(1f, 1f);
        scrollbarRect.pivot = new Vector2(1f, 0.5f);
        scrollbarRect.sizeDelta = new Vector2(ScrollbarWidth, 0f);
        scrollbarRect.anchoredPosition = Vector2.zero;

        Image scrollbarBackground =
            scrollbarObject.GetComponent<Image>();

        scrollbarBackground.color =
            new Color(0.12f, 0.12f, 0.12f, 0.8f);

        GameObject handleObject = new GameObject(
            "Handle",
            typeof(RectTransform),
            typeof(Image)
        );

        handleObject.transform.SetParent(scrollbarObject.transform, false);

        RectTransform handleRect =
            handleObject.GetComponent<RectTransform>();

        handleRect.anchorMin = Vector2.zero;
        handleRect.anchorMax = Vector2.one;
        handleRect.offsetMin = Vector2.zero;
        handleRect.offsetMax = Vector2.zero;

        Image handleImage = handleObject.GetComponent<Image>();
        handleImage.color = new Color(0.75f, 0.65f, 0.4f, 1f);

        Scrollbar scrollbar =
            scrollbarObject.GetComponent<Scrollbar>();

        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handleImage;
        scrollbar.size = 1f;
    }

    private void LoadInventoryItems(InventoryCategory category)
    {
        currentCategory = category;

        ClearInventorySlots();
        ClearItemDetails();

        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        if (playerId <= 0)
            return;

        List<PlayerHasItem> playerItems =
            GameBootstrapper.Instance.PlayerHasItemService
                .GetPlayerItems(playerId);

        foreach (PlayerHasItem playerItem in playerItems)
        {
            if (playerItem.Quantity <= 0)
                continue;

            Item item =
                GameBootstrapper.Instance.ItemService
                    .GetItemById(playerItem.ItemId);

            if (item == null || item.IsActive != 1)
                continue;

            if (!item.EquipmentSlotId.HasValue)
                continue;

            if (!MatchesCategory(item, category))
                continue;

            CreateItemSlot(item, playerItem.Quantity);
        }

        if (category == InventoryCategory.Others)
            LoadPlayerSpells(playerId);

        UpdateGridCellSize();

        scrollRect.verticalNormalizedPosition = 1f;
    }

    private bool MatchesCategory(
        Item item,
        InventoryCategory category)
    {
        int slotId = item.EquipmentSlotId.Value;

        switch (category)
        {
            case InventoryCategory.All:
                return true;

            case InventoryCategory.Chest:
                return slotId == 3;

            case InventoryCategory.Swords:
                return slotId == 7;

            case InventoryCategory.Bracers:
                return slotId == 2;

            case InventoryCategory.RangedWeapons:
                return slotId == 8 &&
                       item.ItemImage != null &&
                       item.ItemImage.StartsWith(
                           "Items/RangedWeapon/",
                           StringComparison.OrdinalIgnoreCase
                       );

            case InventoryCategory.Legs:
                return slotId == 4;

            case InventoryCategory.Shields:
                return slotId == 6;

            case InventoryCategory.Boots:
                return slotId == 5;

            case InventoryCategory.Helmets:
                return slotId == 1;

            case InventoryCategory.Others:
                return slotId == 8 &&
                       item.ItemImage != null &&
                       item.ItemImage.StartsWith(
                           "Items/AdditionalWeapons/",
                           StringComparison.OrdinalIgnoreCase
                       );

            default:
                return false;
        }
    }

    private void LoadPlayerSpells(int playerId)
    {
        List<PlayerHasSpell> playerSpells =
            GameBootstrapper.Instance.PlayerHasSpellService
                .GetPlayerSpells(playerId);

        foreach (PlayerHasSpell playerSpell in playerSpells)
        {
            Spell spell =
                GameBootstrapper.Instance.SpellService
                    .GetSpellById(playerSpell.SpellId);

            if (spell == null || spell.IsActive != 1)
                continue;

            CreateSpellSlot(spell);
        }
    }

    private void CreateItemSlot(Item item, int quantity)
    {
        GameObject slotObject = new GameObject(
            "InventoryItem_" + item.ItemId,
            typeof(RectTransform)
        );

        slotObject.transform.SetParent(content, false);

        InventoryItemSlotUI slot =
            slotObject.AddComponent<InventoryItemSlotUI>();

        Sprite itemSprite =
            Resources.Load<Sprite>(item.ItemImage);

        slot.Initialize(
            item,
            itemSprite,
            OnSlotSelected
        );

        CreateQuantityText(slotObject.transform, quantity);

        itemSlots.Add(slot);
    }

    private void CreateQuantityText(Transform parent, int quantity)
    {
        GameObject quantityObject = new GameObject(
            "ItemQuantity",
            typeof(RectTransform)
        );

        quantityObject.transform.SetParent(parent, false);

        RectTransform quantityRect =
            quantityObject.GetComponent<RectTransform>();

        quantityRect.anchorMin = new Vector2(1f, 1f);
        quantityRect.anchorMax = new Vector2(1f, 1f);
        quantityRect.pivot = new Vector2(1f, 1f);
        quantityRect.sizeDelta = new Vector2(42f, 28f);
        quantityRect.anchoredPosition = new Vector2(-4f, -4f);

        TextMeshProUGUI quantityText =
            quantityObject.AddComponent<TextMeshProUGUI>();

        quantityText.text = quantity.ToString();
        quantityText.fontSize = 22f;
        quantityText.fontStyle = FontStyles.Bold;
        quantityText.alignment = TextAlignmentOptions.TopRight;
        quantityText.color = Color.white;
        quantityText.raycastTarget = false;
        quantityText.enableAutoSizing = true;
        quantityText.fontSizeMin = 12f;
        quantityText.fontSizeMax = 22f;
        quantityText.margin = Vector4.zero;
    }

    private void CreateSpellSlot(Spell spell)
    {
        GameObject slotObject = new GameObject(
            "InventorySpell_" + spell.SpellId,
            typeof(RectTransform)
        );

        slotObject.transform.SetParent(content, false);

        InventoryItemSlotUI slot =
            slotObject.AddComponent<InventoryItemSlotUI>();

        Sprite spellSprite =
            Resources.Load<Sprite>("Items/Spells/" + spell.SpellName);

        slot.Initialize(
            spell,
            spellSprite,
            OnSlotSelected
        );

        itemSlots.Add(slot);
    }

    private void OnSlotSelected(InventoryItemSlotUI slot)
    {
        if (selectedSlot != null)
            selectedSlot.SetSelected(false);

        selectedSlot = slot;
        selectedSlot.SetSelected(true);

        if (slot.ItemData != null)
        {
            ShowItemDetails(slot.ItemData);
            UpdateEquipmentButtons();
        }
        else if (slot.SpellData != null)
        {
            ShowSpellDetails(slot.SpellData);
            UpdateEquipmentButtons();
        }
    }

    private void ShowItemDetails(Item item)
    {
        ItemIcon.sprite =
            Resources.Load<Sprite>(item.ItemImage);

        ItemIcon.enabled = ItemIcon.sprite != null;
        ItemIcon.preserveAspect = true;

        ItemName.text = item.ItemName;

        List<ItemStatModifier> modifiers =
            GameBootstrapper.Instance.ItemStatModifierService
                .GetModifiersByItemId(item.ItemId);

        StringBuilder statsBuilder = new StringBuilder();

        if (modifiers == null || modifiers.Count == 0)
        {
            statsBuilder.Append("No additional stats.");
        }
        else
        {
            foreach (ItemStatModifier modifier in modifiers)
            {
                string statName = GetStatName(modifier.StatType);

                string value = modifier.ModifierValue > 0
                    ? "+" + modifier.ModifierValue.ToString("0.##")
                    : modifier.ModifierValue.ToString("0.##");

                statsBuilder.AppendLine(
                    statName + ": " + value
                );
            }
        }

        ItemsStatsText.text = statsBuilder.ToString();
    }

    private void ShowSpellDetails(Spell spell)
    {
        ItemIcon.sprite =
            Resources.Load<Sprite>("Items/Spells/" + spell.SpellName);

        ItemIcon.enabled = ItemIcon.sprite != null;
        ItemIcon.preserveAspect = true;

        ItemName.text = spell.SpellName;

        StringBuilder statsBuilder = new StringBuilder();

        if (!string.IsNullOrEmpty(spell.SpellDescription))
        {
            statsBuilder.AppendLine(spell.SpellDescription);
            statsBuilder.AppendLine();
        }

        statsBuilder.AppendLine("Mana Cost: " + spell.ManaCost);
        statsBuilder.AppendLine("Cooldown: " + spell.Cooldown.ToString("0.##"));
        statsBuilder.AppendLine("Base Damage: " + spell.BaseDamage.ToString("0.##"));

        ItemsStatsText.text = statsBuilder.ToString();
    }

    private void UpdateEquipmentButtons()
    {
        bool isItemSelected =
            selectedSlot != null &&
            selectedSlot.ItemData != null;

        if (EquipButton != null)
            EquipButton.interactable = isItemSelected;

        if (UnequipButton != null)
            UnequipButton.interactable =
                isItemSelected && IsSelectedItemEquipped();
    }

    private bool IsSelectedItemEquipped()
    {
        if (selectedSlot == null || selectedSlot.ItemData == null)
            return false;

        Item item = selectedSlot.ItemData;

        if (!item.EquipmentSlotId.HasValue)
            return false;

        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        PlayerHasItem playerItem =
            GameBootstrapper.Instance.PlayerHasItemService
                .GetByPlayerAndItem(playerId, item.ItemId);

        if (playerItem == null)
            return false;

        PlayerEquipment equipment =
            GameBootstrapper.Instance.PlayerEquipmentService
                .GetBySlot(playerId, item.EquipmentSlotId.Value);

        return equipment != null &&
               equipment.PlayerHasItemId == playerItem.PlayerHasItemId;
    }

    private void EquipSelectedItem()
    {
        if (selectedSlot == null || selectedSlot.ItemData == null)
            return;

        Item item = selectedSlot.ItemData;

        if (!item.EquipmentSlotId.HasValue)
            return;

        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        bool success =
            GameBootstrapper.Instance.PlayerEquipmentService.EquipItem(
                playerId,
                item.ItemId,
                item.EquipmentSlotId.Value
            );

        if (success)
            RefreshSelectedItem(item.ItemId);
    }

    private void UnequipSelectedItem()
    {
        if (selectedSlot == null || selectedSlot.ItemData == null)
            return;

        if (!IsSelectedItemEquipped())
            return;

        Item item = selectedSlot.ItemData;

        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        bool success =
            GameBootstrapper.Instance.PlayerEquipmentService.UnequipItem(
                playerId,
                item.EquipmentSlotId.Value
            );

        if (success)
            RefreshSelectedItem(item.ItemId);
    }

    private void RefreshSelectedItem(int itemId)
    {
        RefreshEquipmentPart();
        RefreshCharacterStats();

        LoadInventoryItems(currentCategory);

        InventoryItemSlotUI slot = itemSlots.Find(
            itemSlot =>
                itemSlot.ItemData != null &&
                itemSlot.ItemData.ItemId == itemId
        );

        if (slot != null)
            OnSlotSelected(slot);
    }

    private void RefreshEquipmentPart()
    {
        SetEquipmentButtonSprite(
            helmetsEquipmentImage, defaultHelmetsSprite);

        SetEquipmentButtonSprite(
            swordsEquipmentImage, defaultSwordsSprite);

        SetEquipmentButtonSprite(
            shieldsEquipmentImage, defaultShieldsSprite);

        SetEquipmentButtonSprite(
            bracersEquipmentImage, defaultBracersSprite);

        SetEquipmentButtonSprite(
            legsEquipmentImage, defaultLegsSprite);

        SetEquipmentButtonSprite(
            rangedWeaponEquipmentImage, defaultRangedWeaponSprite);

        SetEquipmentButtonSprite(
            chestEquipmentImage, defaultChestSprite);

        SetEquipmentButtonSprite(
            bootsEquipmentImage, defaultBootsSprite);

        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        if (playerId <= 0)
            return;

        List<PlayerEquipment> equipmentList =
            GameBootstrapper.Instance.PlayerEquipmentService
                .GetPlayerEquipment(playerId);

        List<PlayerHasItem> playerItems =
            GameBootstrapper.Instance.PlayerHasItemService
                .GetPlayerItems(playerId);

        foreach (PlayerEquipment equipment in equipmentList)
        {
            PlayerHasItem playerItem = playerItems.Find(
                x => x.PlayerHasItemId == equipment.PlayerHasItemId
            );

            if (playerItem == null)
                continue;

            Item item =
                GameBootstrapper.Instance.ItemService
                    .GetItemById(playerItem.ItemId);

            if (item == null)
                continue;

            Sprite itemSprite =
                Resources.Load<Sprite>(item.ItemImage);

            SetEquipmentSlotSprite(
                equipment.EquipmentSlotId,
                itemSprite
            );
        }
    }

    private void SetEquipmentSlotSprite(int equipmentSlotId, Sprite sprite)
    {
        switch (equipmentSlotId)
        {
            case 1:
                SetEquipmentButtonSprite(
                    helmetsEquipmentImage, sprite);
                break;

            case 2:
                SetEquipmentButtonSprite(
                    bracersEquipmentImage, sprite);
                break;

            case 3:
                SetEquipmentButtonSprite(
                    chestEquipmentImage, sprite);
                break;

            case 4:
                SetEquipmentButtonSprite(
                    legsEquipmentImage, sprite);
                break;

            case 5:
                SetEquipmentButtonSprite(
                    bootsEquipmentImage, sprite);
                break;

            case 6:
                SetEquipmentButtonSprite(
                    shieldsEquipmentImage, sprite);
                break;

            case 7:
                SetEquipmentButtonSprite(
                    swordsEquipmentImage, sprite);
                break;

            case 8:
                SetEquipmentButtonSprite(
                    rangedWeaponEquipmentImage, sprite);
                break;
        }
    }

    private void SetEquipmentButtonSprite(Image image, Sprite sprite)
    {
        if (image == null)
            return;

        image.sprite = sprite;
        image.preserveAspect = true;
    }

    private void RefreshCharacterStats()
    {
        int playerId =
            GameBootstrapper.Instance.GameSession.CurrentPlayerId;

        if (playerId <= 0)
        {
            ClearCharacterStats();
            return;
        }

        PlayerCharacterLevelStats stats =
            GameBootstrapper.Instance.PlayerCharacterLevelStatsService
                .GetLevelStats(playerId);

        if (stats == null)
        {
            ClearCharacterStats();
            return;
        }

        if (AttackText != null)
            AttackText.text = stats.Attack.ToString("0.##");

        if (DefenceText != null)
            DefenceText.text = stats.Defense.ToString("0.##");

        if (HealthText != null)
            HealthText.text = stats.MaxHealth.ToString("0.##");

        if (HealingText != null)
            HealingText.text = stats.HealingPower.ToString("0.##");

        if (ManaText != null)
            ManaText.text = stats.MaxMana.ToString("0.##");

        if (MovementSpeedText != null)
            MovementSpeedText.text = stats.MovementSpeed.ToString("0.##");

        if (AttackSpeedText != null)
            AttackSpeedText.text = stats.AttackSpeed.ToString("0.##");

        if (CriticalChanceText != null)
            CriticalChanceText.text = stats.CriticalChance.ToString("0.##");

        if (CriticalDamageText != null)
            CriticalDamageText.text = stats.CriticalDamage.ToString("0.##");

        if (RangedAttackText != null)
            RangedAttackText.text = stats.RangedAttack.ToString("0.##");

        if (SpellAttackText != null)
            SpellAttackText.text = stats.SpellAttack.ToString("0.##");
    }

    private void ClearCharacterStats()
    {
        if (AttackText != null)
            AttackText.text = "0";

        if (DefenceText != null)
            DefenceText.text = "0";

        if (HealthText != null)
            HealthText.text = "0";

        if (HealingText != null)
            HealingText.text = "0";

        if (ManaText != null)
            ManaText.text = "0";

        if (MovementSpeedText != null)
            MovementSpeedText.text = "0";

        if (AttackSpeedText != null)
            AttackSpeedText.text = "0";

        if (CriticalChanceText != null)
            CriticalChanceText.text = "0";

        if (CriticalDamageText != null)
            CriticalDamageText.text = "0";

        if (RangedAttackText != null)
            RangedAttackText.text = "0";

        if (SpellAttackText != null)
            SpellAttackText.text = "0";
    }

    private string GetStatName(StatType statType)
    {
        switch (statType)
        {
            case StatType.Attack:
                return "Attack";

            case StatType.Defense:
                return "Defense";

            case StatType.MaxHealth:
                return "Max Health";

            case StatType.MaxMana:
                return "Max Mana";

            case StatType.MovementSpeed:
                return "Movement Speed";

            case StatType.AttackSpeed:
                return "Attack Speed";

            case StatType.CriticalChance:
                return "Critical Chance";

            case StatType.CriticalDamage:
                return "Critical Damage";

            case StatType.RangedAttack:
                return "Ranged Attack";

            case StatType.MagicAttack:
                return "Magic Attack";

            case StatType.HealingPower:
                return "Healing Power";

            default:
                return statType.ToString();
        }
    }

    private void ClearInventorySlots()
    {
        foreach (InventoryItemSlotUI slot in itemSlots)
        {
            if (slot != null)
                Destroy(slot.gameObject);
        }

        itemSlots.Clear();
        selectedSlot = null;
    }

    private void ClearItemDetails()
    {
        if (ItemIcon != null)
        {
            ItemIcon.sprite = null;
            ItemIcon.enabled = false;
        }

        if (ItemName != null)
            ItemName.text = "None";

        if (ItemsStatsText != null)
            ItemsStatsText.text = "None";

        if (EquipButton != null)
            EquipButton.interactable = false;

        if (UnequipButton != null)
            UnequipButton.interactable = false;
    }

    private void UpdateGridCellSize()
    {
        if (viewport == null || gridLayout == null)
            return;

        float availableWidth = viewport.rect.width;

        float totalSpacing =
            CellSpacing * (ColumnCount - 1);

        float totalPadding =
            CellPadding * 2f;

        float cellSize =
            (availableWidth - totalSpacing - totalPadding) /
            ColumnCount;

        cellSize = Mathf.Max(0f, cellSize);

        gridLayout.cellSize = new Vector2(cellSize, cellSize);
    }

    private void OnRectTransformDimensionsChange()
    {
        if (gridLayout != null)
            UpdateGridCellSize();
    }
}