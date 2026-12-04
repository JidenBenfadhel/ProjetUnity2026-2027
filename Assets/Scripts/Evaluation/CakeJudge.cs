using System.Collections.Generic;
using UnityEngine;

// Juge de la scène Travail : à la fin de la préparation, compare le gâteau du joueur
// avec la recette demandée (CakeEvaluator) et transmet les notes à l'écran de score (ScoreData).
//
// Pattern Observer :
//   - écoute FrostingManager.OnFrostingApplied pour connaître la couleur du glaçage,
//   - écoute BakeStepManager.OnBakeFinished pour juger le gâteau au bon moment.
public class CakeJudge : MonoBehaviour
{
    [Tooltip("Morceau principal du gâteau sculpté (trouvé automatiquement si vide)")]
    [SerializeField] private UnifiedMeshSplitter cake;

    [Tooltip("Finesse de la grille 3D utilisée pour comparer les formes")]
    [SerializeField, Range(8, 30)] private int sampleResolution = 18;

    private Color? frostingColor;

    private void OnEnable()
    {
        FrostingManager.OnFrostingApplied += HandleFrostingApplied;
        BakeStepManager.OnBakeFinished += Judge;
    }

    private void OnDisable()
    {
        FrostingManager.OnFrostingApplied -= HandleFrostingApplied;
        BakeStepManager.OnBakeFinished -= Judge;
    }

    private void HandleFrostingApplied(Color color)
    {
        frostingColor = color;
    }

    private void Judge()
    {
        if (GameManager.IsFreeMode) return; // mode Libre : pas de recette, pas de note
        CakeRecipeSO recipe = RecipeSelector.Instance != null ? RecipeSelector.Instance.CurrentRecipe : null;
        if (recipe == null)
        {
            Debug.LogWarning("CakeJudge : aucune recette en cours, impossible de comparer le gâteau.");
            return;
        }

        if (cake == null) cake = FindAnyObjectByType<UnifiedMeshSplitter>();
        if (cake == null)
        {
            Debug.LogWarning("CakeJudge : gâteau introuvable.");
            return;
        }

        Bounds box = StartingBox();
        IShapeTarget target = ShapeTargets.Create(recipe.expectedShape, box);
        float iou = CakeEvaluator.ComputeShapeIoU(PieceColliders(), cake.transform, box, target, sampleResolution);

        IReadOnlyDictionary<GameObject, int> toppings = ToppingPlacer.Instance != null
            ? ToppingPlacer.Instance.CountByPrefab()
            : new Dictionary<GameObject, int>();

        CakeEvaluator.Result result = CakeEvaluator.Evaluate(recipe, iou, frostingColor, toppings);
        ScoreData.SetScore(result.global, result.shape, result.frosting, result.decorations);

        Debug.Log($"CakeJudge : {recipe.DisplayName} -> forme {result.shape:0}% (IoU {iou:0.00}), " +
                  $"glaçage {result.frosting:0}%, décos {result.decorations:0}%, total {result.global:0}%");
    }

    // Pavé de départ, dans le repère du gâteau (référence commune aux deux formes comparées)
    private Bounds StartingBox()
    {
        BoxMeshGenerator generator = cake.GetComponent<BoxMeshGenerator>();
        Vector3 size = generator != null ? generator.boxSize : cake.GetComponent<MeshFilter>().sharedMesh.bounds.size;
        return new Bounds(Vector3.zero, size);
    }

    private List<MeshCollider> PieceColliders()
    {
        List<MeshCollider> colliders = new List<MeshCollider>();
        foreach (GameObject piece in CakeSculptHelper.GetPieces(cake))
        {
            MeshCollider col = piece.GetComponent<MeshCollider>();
            if (col != null) colliders.Add(col);
        }
        return colliders;
    }
}
