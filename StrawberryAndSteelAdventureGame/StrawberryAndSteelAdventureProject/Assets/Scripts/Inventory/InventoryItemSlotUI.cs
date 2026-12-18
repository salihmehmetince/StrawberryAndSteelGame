
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventoryItemSlotUI : MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    private Image backgroundImage;
    private Image itemIcon;
    private Button slotButton;
    private CanvasGroup canvasGroup;
    private RectTransform dragPreview;
    private Canvas dragCanvas;

    public Item ItemData { get; private set; }
    public Spell SpellData { get; private set; }

    private Action<InventoryItemSlotUI> onSelected;

    public void Initialize(
        Item item,
        Sprite sprite,
        Action<InventoryItemSlotUI> selectionCallback)
    {
        ItemData = item;
        SpellData = null;
        Setup(sprite, selectionCallback);
    }

    public void Initialize(
        Spell spell,
        Sprite sprite,
        Action<InventoryItemSlotUI> selectionCallback)
    {
        SpellData = spell;
        ItemData = null;
        Setup(sprite, selectionCallback);
    }

    private void Setup(
        Sprite sprite,
        Action<InventoryItemSlotUI> selectionCallback)
    {
        onSelected = selectionCallback;

        canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        backgroundImage = gameObject.AddComponent<Image>();
        backgroundImage.color = new Color(0.18f, 0.18f, 0.18f, 1f);

        slotButton = gameObject.AddComponent<Button>();
        slotButton.targetGraphic = backgroundImage;
        slotButton.onClick.AddListener(Select);

        GameObject iconObject = new GameObject(
            "ItemIcon",
            typeof(RectTransform),
            typeof(Image)
        );

        iconObject.transform.SetParent(transform, false);

        RectTransform iconRect =
            iconObject.GetComponent<RectTransform>();

        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(6f, 6f);
        iconRect.offsetMax = new Vector2(-6f, -6f);

        itemIcon = iconObject.GetComponent<Image>();
        itemIcon.sprite = sprite;
        itemIcon.preserveAspect = true;
        itemIcon.raycastTarget = false;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        CleanupDragPreview();

        if ((ItemData == null && SpellData == null) || itemIcon == null)
            return;

        dragCanvas = GetComponentInParent<Canvas>();

        if (dragCanvas == null)
            return;

        GameObject previewObject = new GameObject(
            "InventoryDragPreview",
            typeof(RectTransform),
            typeof(CanvasGroup),
            typeof(Image));

        previewObject.transform.SetParent(dragCanvas.transform, false);

        dragPreview = previewObject.GetComponent<RectTransform>();
        dragPreview.anchorMin = new Vector2(0.5f, 0.5f);
        dragPreview.anchorMax = new Vector2(0.5f, 0.5f);
        dragPreview.pivot = new Vector2(0.5f, 0.5f);
        dragPreview.sizeDelta = ((RectTransform)transform).rect.size;
        dragPreview.SetAsLastSibling();

        Image previewImage = previewObject.GetComponent<Image>();
        previewImage.sprite = itemIcon.sprite;
        previewImage.preserveAspect = true;
        previewImage.raycastTarget = false;

        CanvasGroup previewGroup = previewObject.GetComponent<CanvasGroup>();
        previewGroup.blocksRaycasts = false;
        previewGroup.interactable = false;

        canvasGroup.alpha = 0.55f;
        canvasGroup.blocksRaycasts = false;
        UpdateDragPreviewPosition(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        UpdateDragPreviewPosition(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        CleanupDragPreview();
    }

    private void OnDisable()
    {
        CleanupDragPreview();
    }

    private void OnDestroy()
    {
        CleanupDragPreview();
    }

    private void CleanupDragPreview()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;
        }

        if (dragPreview != null)
        {
            GameObject previewObject = dragPreview.gameObject;
            dragPreview = null;
            previewObject.SetActive(false);
            Destroy(previewObject);
        }

        dragCanvas = null;
    }

    private void UpdateDragPreviewPosition(PointerEventData eventData)
    {
        if (dragPreview == null || dragCanvas == null)
            return;

        RectTransform canvasRect = dragCanvas.transform as RectTransform;

        if (canvasRect != null &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPosition))
        {
            dragPreview.anchoredPosition = localPosition;
        }
    }

    private void Select()
    {
        onSelected?.Invoke(this);
    }

    public void SetSelected(bool selected)
    {
        if (backgroundImage == null)
            return;

        backgroundImage.color = selected
            ? new Color(0.85f, 0.65f, 0.2f, 1f)
            : new Color(0.18f, 0.18f, 0.18f, 1f);
    }
}
