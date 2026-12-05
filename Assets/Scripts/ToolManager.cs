using UnityEngine;

// La liste de nos outils disponibles
public enum ToolType { Glacage, Decoration, Sculptage, Aucun }

// Outil actif dans la scène Travail (glaçage, décoration...).
// Pattern Observer : OnDecorationSelected prévient quand une déco est choisie dans l'inventaire
// (les cases de l'inventaire s'en servent pour se mettre en surbrillance).
public class ToolManager : MonoBehaviour
{
    public static ToolManager Instance { get; private set; }

    // Déco choisie dans l'inventaire (null = aucune)
    public static event System.Action<GameObject> OnDecorationSelected;

    public ToolType currentTool = ToolType.Glacage; // Glaçage par défaut au lancement
    public GameObject currentDecorationPrefab;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void SetTool(ToolType tool)
    {
        currentTool = tool;
        if (tool != ToolType.Decoration && currentDecorationPrefab != null)
            ClearDecoration();
    }

    // Appelée par les cases de l'inventaire
    public void SelectDecoration(GameObject prefab)
    {
        currentDecorationPrefab = prefab;
        currentTool = ToolType.Decoration; // On passe automatiquement en mode Déco
        OnDecorationSelected?.Invoke(prefab);
        Debug.Log("Outil actuel : Décoration (" + prefab.name + ")");
    }

    public void ClearDecoration()
    {
        currentDecorationPrefab = null;
        OnDecorationSelected?.Invoke(null);
    }

    public void SelectGlacage()
    {
        SetTool(ToolType.Glacage);
        Debug.Log("Outil actuel : Glaçage");
    }
}
