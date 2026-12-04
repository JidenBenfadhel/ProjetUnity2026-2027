using UnityEngine;

// Réglages des formes du gâteau, partagés par les formes rapides (SculptToolsUI)
// et par les formes attendues de l'algorithme de comparaison (ShapeTargets) : DRY.
// Les rapports sont exprimés par rapport au pavé de départ.
public static class CakeShapeSettings
{
    // Rayon du gâteau rond (rapport à la plus petite largeur du pavé)
    public const float RoundRadiusRatio = 0.46f;

    // Rayon du creux central (rapport à la plus petite largeur du pavé)
    public const float HollowRadiusRatio = 0.2f;

    // Hauteur gardée par "Aplatir" (rapport à la hauteur)
    public const float FlattenHeightRatio = 0.5f;

    // Pente : hauteur au centre (rapport à la hauteur) et inclinaison (degrés)
    public const float SlopeHeightRatio = 0.6f;
    public const float SlopeAngle = 25f;

    // Normale du plan de la pente, dans le repère du gâteau
    public static Vector3 SlopeNormal => Quaternion.Euler(0f, 0f, -SlopeAngle) * Vector3.up;
}
