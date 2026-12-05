using UnityEngine;
using System.Collections.Generic;

// Une recette de gâteau : l'image affichée au joueur + ce qui est attendu
// (forme, glaçage, décorations). Sert aussi à l'algorithme de comparaison.
// Clic droit dans le dossier Project > Create > Pâtisserie > Nouvelle Recette
[CreateAssetMenu(fileName = "NewCakeRecipe", menuName = "Pâtisserie/Nouvelle Recette", order = 1)]
public class CakeRecipeSO : ScriptableObject
{
    // Formes possibles pour l'étape de sculptage
    public enum CakeShape
    {
        CylindreStandard, // gâteau rond classique
        CylindreCreux,    // cylindre avec un creux au centre
        Vague,            // base sculptée en vague / colline
        BaseBasse         // base basse et aplatie (tartelette)
    }

    [Header("Infos")]
    [SerializeField] private string recipeName;

    [Tooltip("Fiche recette affichée à l'écran (Boutique + miniature dans Travail)")]
    public Sprite recipeImage;

    [Tooltip("Temps accordé en mode Challenge (en secondes)")]
    public float timeAllowed = 240f;

    [Header("Sculptage")]
    public CakeShape expectedShape = CakeShape.CylindreStandard;
    [SerializeField] private string shapeDescription;

    [Header("Glaçage")]
    [Tooltip("La couleur du glaçage attendue")]
    public Color expectedFrostingColor = Color.white;
    [SerializeField] private string frostingColorName;

    [Header("Décorations")]
    [Tooltip("Décorations attendues sur le gâteau")]
    public List<DecorationItem> requiredToppings = new List<DecorationItem>();

    [TextArea]
    [SerializeField] private string decorationDescription;

    // Nom à afficher (nom du fichier si le nom n'est pas rempli)
    public string DisplayName => string.IsNullOrEmpty(recipeName) ? name : recipeName;
}
