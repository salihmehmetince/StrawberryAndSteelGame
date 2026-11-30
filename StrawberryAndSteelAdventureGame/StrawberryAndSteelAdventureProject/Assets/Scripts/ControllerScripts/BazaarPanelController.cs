
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BazaarPanelController : MonoBehaviour
{
    [Serializable]
    public class BazaarSlotView
    {
        public Image ItemImage;
        public TMP_Text ItemName;

        public GameObject ItemStatePanel;
        public TMP_Text ItemStateText;

        public TMP_Text CoinValue;
        public TMP_Text DiamondValue;
        public Button BuyButton;
    }

    [Serializable]
    public class BazaarSlotData
    {
        public Sprite ItemImage;
        public string ItemName;
        public string ItemStateText;
        public int CoinPrice;
        public int DiamondPrice;
        public bool IsPurchased;
    }

    [Header("Bazaar Slots")]
    public BazaarSlotView[] Slots = new BazaarSlotView[6];

    public event Action<int> OnBuyRequested;

    private void Awake()
    {
        InitializeBuyButtons();
        InitializeStatePanels();
    }

    private void InitializeBuyButtons()
    {
        if (Slots == null)
            return;

        for (int i = 0; i < Slots.Length; i++)
        {
            if (Slots[i] == null || Slots[i].BuyButton == null)
                continue;

            int slotNumber = i + 1;

            Slots[i].BuyButton.onClick.AddListener(
                () => HandleBuyButtonClicked(slotNumber)
            );
        }
    }

    private void InitializeStatePanels()
    {
        if (Slots == null)
            return;

        for (int i = 0; i < Slots.Length; i++)
        {
            if (Slots[i] == null)
                continue;

            if (Slots[i].ItemStatePanel != null)
                Slots[i].ItemStatePanel.SetActive(false);
        }
    }

    private void HandleBuyButtonClicked(int slotNumber)
    {
        OnBuyRequested?.Invoke(slotNumber);
    }

    public void DisplaySlot(int slotIndex, BazaarSlotData data)
    {
        if (Slots == null ||
            slotIndex < 0 ||
            slotIndex >= Slots.Length ||
            data == null)
        {
            return;
        }

        BazaarSlotView slot = Slots[slotIndex];

        if (slot == null)
            return;

        bool isVisible = !data.IsPurchased;

        if (slot.ItemImage != null)
        {
            slot.ItemImage.sprite = data.ItemImage;
            slot.ItemImage.gameObject.SetActive(
                isVisible && data.ItemImage != null
            );
        }

        if (slot.ItemName != null)
        {
            slot.ItemName.text = data.ItemName ?? string.Empty;
            slot.ItemName.gameObject.SetActive(isVisible);
        }

        if (slot.ItemStateText != null)
        {
            slot.ItemStateText.text =
                data.ItemStateText ?? string.Empty;
        }

        // Ýstatistik paneli yalnýzca hover sýrasýnda açýlacak.
        if (slot.ItemStatePanel != null)
        {
            slot.ItemStatePanel.SetActive(false);
        }

        if (slot.CoinValue != null)
        {
            slot.CoinValue.text = data.CoinPrice.ToString();
            slot.CoinValue.gameObject.SetActive(isVisible);
        }

        if (slot.DiamondValue != null)
        {
            slot.DiamondValue.text = data.DiamondPrice.ToString();
            slot.DiamondValue.gameObject.SetActive(isVisible);
        }

        if (slot.BuyButton != null)
        {
            slot.BuyButton.gameObject.SetActive(isVisible);
            slot.BuyButton.interactable = isVisible;
        }
    }

    public void DisplaySlots(BazaarSlotData[] slotData)
    {
        if (slotData == null || Slots == null)
            return;

        int count = Mathf.Min(Slots.Length, slotData.Length);

        for (int i = 0; i < count; i++)
        {
            DisplaySlot(i, slotData[i]);
        }
    }

    public void ClearSlot(int slotIndex)
    {
        if (slotIndex < 0 ||
            Slots == null ||
            slotIndex >= Slots.Length)
        {
            return;
        }

        DisplaySlot(slotIndex, new BazaarSlotData
        {
            IsPurchased = true
        });
    }
}
