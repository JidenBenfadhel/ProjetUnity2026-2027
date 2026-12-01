using System.Collections.Generic;
using UnityEngine;

public class RecipeSelector : MonoBehaviour
{
    // Accès depuis n'importe quel script : RecipeSelector.Instance
    public static RecipeSelector Instance { get; private set; }

    // Prévient les autres scripts quand une nouvelle recette est tirée
    public static event System.Action<Sprite> OnRecipeChanged;

    [System.Serializable]
    public class DifficultyLevel
    {
        public string levelName = "Facile";
        [Tooltip("Temps alloué (en secondes) pour les recettes de ce niveau")]
        public float timeAllowed = 120f;
        public List<Sprite> recipes = new List<Sprite>();
    }

    [Header("Niveaux de difficulté (du plus facile au plus difficile)")]
    public List<DifficultyLevel> levels = new List<DifficultyLevel>();

    [Tooltip("Nombre de commandes à terminer avant de passer au niveau suivant")]
    public int ordersPerLevel = 3;

    // ----- Mémoire -----
    public Sprite CurrentRecipe { get; private set; }
    public int CompletedOrders { get; private set; }

    public int CurrentLevelIndex
    {
        get
        {
            if (levels.Count == 0) return 0;
            return Mathf.Min(CompletedOrders / Mathf.Max(1, ordersPerLevel), levels.Count - 1);
        }
    }

    public DifficultyLevel CurrentLevel => levels.Count > 0 ? levels[CurrentLevelIndex] : null;

    // Recettes pas encore tirées dans le niveau actuel (évite les répétitions)
    private List<Sprite> remainingRecipes = new List<Sprite>();
    private int remainingLevelIndex = -1;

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
    public Sprite PickNewRecipe()
    {
        if (CurrentLevel == null || CurrentLevel.recipes.Count == 0)
        {
            Debug.LogError("RecipeSelector : aucune recette dans le niveau " + CurrentLevelIndex);
            return null;
        }

        // On remplit la "pioche" si elle est vide ou si on a changé de niveau
        if (remainingLevelIndex != CurrentLevelIndex || remainingRecipes.Count == 0)
        {
            remainingRecipes = new List<Sprite>(CurrentLevel.recipes);
            remainingLevelIndex = CurrentLevelIndex;
        }

        int index = Random.Range(0, remainingRecipes.Count);
        CurrentRecipe = remainingRecipes[index];
        remainingRecipes.RemoveAt(index);

        Debug.Log("RecipeSelector : niveau " + CurrentLevel.levelName + " → " + CurrentRecipe.name);
        OnRecipeChanged?.Invoke(CurrentRecipe);
        return CurrentRecipe;
    }

    // Renvoie la recette en mémoire, ou en tire une s'il n'y en a pas encore
    public Sprite GetOrPickRecipe()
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