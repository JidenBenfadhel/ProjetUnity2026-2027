using System.Collections.Generic;
using UnityEngine;

// Algorithme de comparaison entre le gâteau du joueur et le gâteau attendu par la recette.
// Fonctions pures (aucun état) : faciles à tester et à réutiliser.
//
// 1) FORME : comparaison de volumes par échantillonnage 3D.
//    On répartit une grille de points dans le pavé de départ. Pour chaque point on sait :
//      - s'il est dans le gâteau du joueur (test de parité par lancer de rayons sur ses morceaux),
//      - s'il est dans la forme attendue (forme implicite, voir ShapeTargets).
//    Indice de Jaccard (IoU) = points dans les deux / points dans au moins un des deux.
// 2) GLAÇAGE : distance perceptuelle entre couleurs (ΔE CIE76) dans l'espace CIELAB.
// 3) DÉCORATIONS : types attendus présents (rappel) et part de décos correctes (précision).
// Chaque note est volontairement laxiste pour laisser une vraie chance au joueur.
public static class CakeEvaluator
{
    public struct Result
    {
        public float shape;       // 0..100
        public float frosting;    // 0..100
        public float decorations; // 0..100
        public float global;      // 0..100
    }

    // Poids de chaque critère dans la note globale
    const float ShapeWeight = 0.4f;
    const float FrostingWeight = 0.3f;
    const float DecorationWeight = 0.3f;

    // Tolérances (laxisme)
    const float IoUZero = 0.55f;   // IoU en dessous duquel la forme vaut 0
    const float IoUFull = 0.95f;   // IoU à partir duquel la forme vaut 100
    const float DeltaEFull = 5f;   // écart de couleur considéré comme identique
    const float DeltaEZero = 30f;  // écart de couleur considéré comme totalement différent
    const float RecallWeight = 0.6f;    // décos demandées présentes
    const float PrecisionWeight = 0.4f; // décos posées qui font partie de la recette

    public static Result Evaluate(CakeRecipeSO recipe, float shapeIoU, Color? frosting, IReadOnlyDictionary<GameObject, int> placedToppings)
    {
        Result r = new Result
        {
            shape = ShapeScore(shapeIoU) * 100f,
            frosting = FrostingScore(recipe.expectedFrostingColor, frosting) * 100f,
            decorations = DecorationScore(RequiredPrefabs(recipe), placedToppings) * 100f
        };
        r.global = r.shape * ShapeWeight + r.frosting * FrostingWeight + r.decorations * DecorationWeight;
        return r;
    }

    // ======================= 1) FORME =======================

    // IoU entre le gâteau du joueur (morceaux) et la forme attendue, dans le repère du gâteau
    public static float ComputeShapeIoU(IList<MeshCollider> playerPieces, Transform cakeFrame, Bounds box, IShapeTarget target, int resolution = 18)
    {
        int both = 0, either = 0;
        float maxDistance = box.size.magnitude * 3f;
        float step = box.size.magnitude * 1e-4f;
        // Rayon vers le haut, légèrement penché pour éviter les arêtes
        Vector3 direction = cakeFrame.TransformDirection(new Vector3(0.0123f, 1f, 0.0071f).normalized);

        int nx = resolution, nz = resolution;
        int ny = Mathf.Max(4, Mathf.RoundToInt(resolution * box.size.y / Mathf.Max(box.size.x, box.size.z)));

        MeshRaycastUtils.WithBackfaces(() =>
        {
            for (int ix = 0; ix < nx; ix++)
            for (int iy = 0; iy < ny; iy++)
            for (int iz = 0; iz < nz; iz++)
            {
                // centre de chaque petite cellule de la grille
                Vector3 local = new Vector3(
                    box.min.x + (ix + 0.5f) * box.size.x / nx,
                    box.min.y + (iy + 0.5f) * box.size.y / ny,
                    box.min.z + (iz + 0.5f) * box.size.z / nz);

                bool inTarget = target.Contains(local);
                bool inPlayer = MeshRaycastUtils.IsInside(cakeFrame.TransformPoint(local), playerPieces, direction, maxDistance, step);

                if (inTarget && inPlayer) both++;
                if (inTarget || inPlayer) either++;
            }
        });

        return either == 0 ? 0f : (float)both / either;
    }

    public static float ShapeScore(float iou)
    {
        return SmoothStep01(Mathf.InverseLerp(IoUZero, IoUFull, iou));
    }

    // ======================= 2) GLAÇAGE =======================

    public static float FrostingScore(Color expected, Color? applied)
    {
        if (!applied.HasValue) return 0f; // pas de glaçage
        float deltaE = DeltaE(expected, applied.Value);
        return 1f - Mathf.InverseLerp(DeltaEFull, DeltaEZero, deltaE);
    }

    // Distance perceptuelle ΔE (CIE76) entre deux couleurs
    public static float DeltaE(Color a, Color b)
    {
        return Vector3.Distance(ToLab(a), ToLab(b));
    }

    // sRGB -> XYZ (illuminant D65) -> CIELAB
    public static Vector3 ToLab(Color c)
    {
        float r = SrgbToLinear(c.r), g = SrgbToLinear(c.g), b = SrgbToLinear(c.b);

        float x = (r * 0.4124f + g * 0.3576f + b * 0.1805f) / 0.95047f;
        float y = (r * 0.2126f + g * 0.7152f + b * 0.0722f) / 1.00000f;
        float z = (r * 0.0193f + g * 0.1192f + b * 0.9505f) / 1.08883f;

        float fx = LabF(x), fy = LabF(y), fz = LabF(z);
        return new Vector3(116f * fy - 16f, 500f * (fx - fy), 200f * (fy - fz));
    }

    static float SrgbToLinear(float v)
    {
        return v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
    }

    static float LabF(float t)
    {
        const float delta = 6f / 29f;
        return t > delta * delta * delta ? Mathf.Pow(t, 1f / 3f) : t / (3f * delta * delta) + 4f / 29f;
    }

    // ======================= 3) DÉCORATIONS =======================

    // Modèles 3D des décos demandées par la recette
    public static List<GameObject> RequiredPrefabs(CakeRecipeSO recipe)
    {
        List<GameObject> prefabs = new List<GameObject>();
        if (recipe.requiredToppings == null) return prefabs;
        foreach (DecorationItem item in recipe.requiredToppings)
            if (item != null && item.prefab3D != null && !prefabs.Contains(item.prefab3D)) prefabs.Add(item.prefab3D);
        return prefabs;
    }

    // placed : nombre de décos posées pour chaque modèle 3D
    public static float DecorationScore(IList<GameObject> required, IReadOnlyDictionary<GameObject, int> placed)
    {
        int totalPlaced = 0;
        foreach (int n in placed.Values) totalPlaced += n;

        if (required.Count == 0) return 1f; // rien n'est demandé
        if (totalPlaced == 0) return 0f;

        // Rappel : part des types demandés qui sont présents
        int presentKinds = 0;
        foreach (GameObject prefab in required)
            if (placed.TryGetValue(prefab, out int n) && n > 0) presentKinds++;
        float recall = (float)presentKinds / required.Count;

        // Précision : part des décos posées qui font partie de la recette
        int correctPlaced = 0;
        foreach (KeyValuePair<GameObject, int> pair in placed)
            if (required.Contains(pair.Key)) correctPlaced += pair.Value;
        float precision = (float)correctPlaced / totalPlaced;

        return Mathf.Clamp01(RecallWeight * recall + PrecisionWeight * precision);
    }

    // ======================= OUTILS =======================

    static float SmoothStep01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }
}
