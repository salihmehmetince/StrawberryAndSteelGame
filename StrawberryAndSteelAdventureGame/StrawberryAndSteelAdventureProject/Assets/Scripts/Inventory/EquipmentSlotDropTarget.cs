using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class EquipmentSlotDropTarget : MonoBehaviour, IDropHandler
{
    private int equipmentSlotId;
    private Action<InventoryItemSlotUI, int> onItemDropped;

    public void Initialize(
        int slotId,
        Action<InventoryItemSlotUI, int> dropCallback)
    {
        equipmentSlotId = slotId;
        onItemDropped = dropCallback;
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (onItemDropped == null || eventData.pointerDrag == null)
            return;

        InventoryItemSlotUI draggedSlot =
            eventData.pointerDrag.GetComponent<InventoryItemSlotUI>();

        if (draggedSlot != null)
            onItemDropped(draggedSlot, equipmentSlotId);
    }
}
