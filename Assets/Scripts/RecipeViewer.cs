using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class RecipeViewer : MonoBehaviour
{
    [Header("Miniature (en haut de l'écran)")]
    [Tooltip("Image de la miniature cliquable")]
    [SerializeField] private Image thumbnailImage;

    [Header("Affichage en grand")]
    [Tooltip("Panneau qui contient la recette en grand (désactivé au départ)")]
    [SerializeField] private GameObject recipePanel;

    [Tooltip("Image qui affiche la recette en grand")]
    [SerializeField] private Image fullRecipeImage;

    [Header("Recette (utilisée seulement s'il n'y a pas de RecipeSelector)")]
    [SerializeField] private Sprite recipeSprite;

    [Header("Option")]
    [Tooltip("Touche pour ouvrir/fermer la recette")]
    [SerializeField] private Key toggleKey = Key.R;

    private void Start()
    {
        if (RecipeSelector.Instance != null)
        {
            // Récupère la recette en mémoire (ou en tire une si on lance Travail directement)
            SetRecipe(RecipeSelector.Instance.GetOrPickRecipe());
        }
        else
        {
            // Pas de RecipeSelector : on utilise l'image mise à la main
            SetRecipe(recipeSprite);
        }
        HideRecipe();
    }

    private void OnEnable() { RecipeSelector.OnRecipeChanged += SetRecipe; }
    private void OnDisable() { RecipeSelector.OnRecipeChanged -= SetRecipe; }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
            ToggleRecipe();
    }

    // Change la recette affichée (miniature + grand format)
    public void SetRecipe(CakeRecipeSO recipe)
    {
        if (recipe != null && recipe.recipeImage != null)
            SetRecipe(recipe.recipeImage);
    }

    public void SetRecipe(Sprite sprite)
    {
        recipeSprite = sprite;
        if (thumbnailImage != null) thumbnailImage.sprite = sprite;
        if (fullRecipeImage != null) fullRecipeImage.sprite = sprite;
    }

    public void ShowRecipe()
    {
        if (recipePanel != null) recipePanel.SetActive(true);
    }

    public void HideRecipe()
    {
        if (recipePanel != null) recipePanel.SetActive(false);
    }

    public void ToggleRecipe()
    {
        if (recipePanel != null) recipePanel.SetActive(!recipePanel.activeSelf);
    }
}
