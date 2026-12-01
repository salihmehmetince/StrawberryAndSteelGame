
using UnityEngine;
using UnityEngine.UI;

public class InventoryPanelToggle : MonoBehaviour
{
    [SerializeField] private GameObject InventoryPanel;
    [SerializeField] private Button OpenButton;
    [SerializeField] private Button CloseButton;

    private void Start()
    {
        OpenButton.onClick.AddListener(OpenInventory);
        CloseButton.onClick.AddListener(CloseInventory);
    }

    private void OpenInventory()
    {
        InventoryPanel.SetActive(true);
    }

    private void CloseInventory()
    {
        InventoryPanel.SetActive(false);
    }
}
