using UnityEngine;
using UnityEngine.UI;

// Une case de l'inventaire des décorations.
// Pattern Observer : la case écoute ToolManager.OnDecorationSelected pour se mettre en surbrillance
// quand sa déco est sélectionnée.
public class InventorySlotUI : MonoBehaviour
{
    [SerializeField] private Image iconDisplay; // Glisse ton ItemIcon ici dans l'inspecteur

    [Tooltip("Fond de la case (optionnel) : change de couleur quand la déco est sélectionnée")]
    [SerializeField] private Image background;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = new Color(1f, 0.72f, 0.8f, 1f);

    private DecorationItem currentItem; // L'objet stocké dans cette case

    private void OnEnable()
    {
        ToolManager.OnDecorationSelected += HandleDecorationSelected;
    }

    private void OnDisable()
    {
        ToolManager.OnDecorationSelected -= HandleDecorationSelected;
    }

    // Fonction appelée par le Manager pour configurer la case
    public void Setup(DecorationItem itemData)
    {
        // On demande à Unity de vérifier d'où vient le problème
        if (itemData == null)
        {
            Debug.LogError("Erreur : Un des éléments dans la liste 'All Decorations' du InventoryManager est vide (None) !");
            return;
        }

        if (iconDisplay == null)
        {
            Debug.LogError("Erreur : La case 'Icon Display' du bouton " + gameObject.name + " est vide dans le Prefab !");
            return;
        }

        // Si tout va bien, le code normal s'exécute
        currentItem = itemData;
        iconDisplay.sprite = itemData.icon;
        iconDisplay.color = Color.white;

        GameObject selected = ToolManager.Instance != null ? ToolManager.Instance.currentDecorationPrefab : null;
        HandleDecorationSelected(selected);
    }

    // Fonction appelée quand on clique sur le bouton
    public void OnSlotClicked()
    {
        if (currentItem == null) return;

        // On vérifie d'abord que le modèle 3D existe bien dans le Scriptable Object
        if (currentItem.prefab3D != null)
        {
            // Au lieu de l'instancier, on le donne au ToolManager !
            if (ToolManager.Instance != null)
            {
                ToolManager.Instance.SelectDecoration(currentItem.prefab3D);
            }
        }
        else
        {
            Debug.LogWarning("Attention : Le Prefab 3D de " + currentItem.itemName + " est vide !");
        }
    }

    private void HandleDecorationSelected(GameObject prefab)
    {
        if (background == null) return;
        bool isMine = currentItem != null && prefab != null && prefab == currentItem.prefab3D;
        background.color = isMine ? selectedColor : normalColor;
    }
}
