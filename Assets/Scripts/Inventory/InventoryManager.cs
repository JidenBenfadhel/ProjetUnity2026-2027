using System.Collections.Generic;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    [SerializeField] private List<DecorationItem> allDecorations;
    [SerializeField] private GameObject inventorySlotPrefab;
    [SerializeField] private Transform inventoryPanel;

    void Start()
    {
        // Affiche "Tous" au lancement
        GenerateInventory(0);
    }

    // Cette fonction sera maintenant appelée par tes boutons
    public void GenerateInventory(int categoryIndex)
    {
        foreach (Transform child in inventoryPanel)
        {
            Destroy(child.gameObject);
        }

        foreach (DecorationItem item in allDecorations)
        {
            if (categoryIndex == 0 || (int)item.category == (categoryIndex - 1))
            {
                GameObject newSlot = Instantiate(inventorySlotPrefab, inventoryPanel);
                InventorySlotUI slotUI = newSlot.GetComponent<InventorySlotUI>();
                slotUI.Setup(item);
            }
        }
    }
}