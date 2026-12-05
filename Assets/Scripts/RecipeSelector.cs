using System.Collections.Generic;
using UnityEngine;

// Choisit la recette demandée par le client et la garde en mémoire entre les scènes.
// - Créé automatiquement au lancement du jeu à partir de Resources/RecipeSelector
//   (rien à placer dans les scènes).
// - Les recettes sont rangées par niveau de difficulté.
public class RecipeSelector : MonoBehaviour
{
    // Accès depuis n'importe quel script : RecipeSelector.Instance
    public static RecipeSelector Instance { get; private set; }

    // Prévient les autres scripts quand une nouvelle recette est tirée
    public static event System.Action<CakeRecipeSO> OnRecipeChanged;

    [System.Serializable]
    public class DifficultyLevel
    {
        public string levelName = "Facile";
        [Tooltip("Temps utilisé seulement si la recette n'a pas de temps renseigné (en secondes)")]
        public float timeAllowed = 240f;
        public List<CakeRecipeSO> recipes = new List<CakeRecipeSO>();
    }

    [Header("Niveaux de difficulté (du plus facile au plus difficile)")]
    [SerializeField] private List<DifficultyLevel> levels = new List<DifficultyLevel>();

    [Tooltip("Nombre de commandes à terminer avant de passer au niveau suivant")]
    [SerializeField] private int ordersPerLevel = 3;

    // ----- Mémoire -----
    public CakeRecipeSO CurrentRecipe { get; private set; }
    public int CompletedOrders { get; private set; }

    public Sprite CurrentRecipeImage => CurrentRecipe != null ? CurrentRecipe.recipeImage : null;

    public int CurrentLevelIndex
    {
        get
        {
            if (levels.Count == 0) return 0;
            return Mathf.Min(CompletedOrders / Mathf.Max(1, ordersPerLevel), levels.Count - 1);
        }
    }

    public DifficultyLevel CurrentLevel => levels.Count > 0 ? levels[CurrentLevelIndex] : null;

    // Temps accordé pour la recette actuelle (en secondes)
    public float CurrentTimeAllowed
    {
        get
        {
            if (CurrentRecipe != null && CurrentRecipe.timeAllowed > 0f) return CurrentRecipe.timeAllowed;
            if (CurrentLevel != null) return CurrentLevel.timeAllowed;
            return 0f;
        }
    }

    // Recettes pas encore tirées dans le niveau actuel (évite les répétitions)
    private List<CakeRecipeSO> remainingRecipes = new List<CakeRecipeSO>();
    private int remainingLevelIndex = -1;

    // Création automatique au lancement du jeu
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateInstance()
    {
        if (Instance != null) return;

        RecipeSelector prefab = Resources.Load<RecipeSelector>("RecipeSelector");
        if (prefab == null)
        {
            Debug.LogWarning("RecipeSelector : prefab introuvable dans Assets/Resources/RecipeSelector.prefab");
            return;
        }
        Instantiate(prefab).name = "RecipeSelector";
    }

    private void Awake()
    {
        // Un seul RecipeSelector dans tout le jeu
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);   // survit aux changements de scène
    }

    // À appeler dans la Boutique quand un client arrive
    [ContextMenu("Tirer une nouvelle recette")]
    public CakeRecipeSO PickNewRecipe()
    {
        if (CurrentLevel == null || CurrentLevel.recipes.Count == 0)
        {
            Debug.LogError("RecipeSelector : aucune recette dans le niveau " + CurrentLevelIndex);
            return null;
        }

        // On remplit la "pioche" si elle est vide ou si on a changé de niveau
        if (remainingLevelIndex != CurrentLevelIndex || remainingRecipes.Count == 0)
        {
            remainingRecipes = new List<CakeRecipeSO>(CurrentLevel.recipes);
            remainingRecipes.RemoveAll(r => r == null);
            remainingLevelIndex = CurrentLevelIndex;
        }

        if (remainingRecipes.Count == 0)
        {
            Debug.LogError("RecipeSelector : les recettes du niveau " + CurrentLevel.levelName + " sont vides");
            return null;
        }

        int index = Random.Range(0, remainingRecipes.Count);
        CurrentRecipe = remainingRecipes[index];
        remainingRecipes.RemoveAt(index);

        Debug.Log("RecipeSelector : niveau " + CurrentLevel.levelName + " -> " + CurrentRecipe.DisplayName);
        OnRecipeChanged?.Invoke(CurrentRecipe);
        return CurrentRecipe;
    }

    // Renvoie la recette en mémoire, ou en tire une s'il n'y en a pas encore
    public CakeRecipeSO GetOrPickRecipe()
    {
        if (CurrentRecipe == null) PickNewRecipe();
        return CurrentRecipe;
    }

    // À appeler quand une commande est terminée (écran de score)
    [ContextMenu("Terminer la commande")]
    public void CompleteOrder()
    {
        CompletedOrders++;
        CurrentRecipe = null;
    }

    // Recommencer une partie depuis le début
    public void ResetProgress()
    {
        CompletedOrders = 0;
        CurrentRecipe = null;
        remainingRecipes.Clear();
        remainingLevelIndex = -1;
    }
}
