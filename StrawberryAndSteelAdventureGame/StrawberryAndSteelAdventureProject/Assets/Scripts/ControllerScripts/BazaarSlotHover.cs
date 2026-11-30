
using UnityEngine;
using UnityEngine.EventSystems;

public class BazaarSlotHover : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [SerializeField]
    private GameObject itemStatePanel;

    private void Awake()
    {
        if (itemStatePanel != null)
            itemStatePanel.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (itemStatePanel != null)
            itemStatePanel.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (itemStatePanel != null)
            itemStatePanel.SetActive(false);
    }
}
