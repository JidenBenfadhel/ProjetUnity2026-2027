using System.Collections.Generic;
using UnityEngine;

// Outils de lancer de rayons sur les maillages du gâteau (moteur physique PhysX).
// Utilisés par la réparation des faces (MeshOrientationRepair) et par la comparaison des formes (CakeEvaluator).
public static class MeshRaycastUtils
{
    const int MaxCrossings = 64;

    // Nombre de fois où le rayon traverse la surface d'un collider (on continue après chaque impact)
    public static int CountCrossings(MeshCollider collider, Ray ray, float maxDistance, float step)
    {
        int crossings = 0;
        float travelled = 0f;
        while (crossings < MaxCrossings && collider.Raycast(ray, out RaycastHit hit, maxDistance - travelled))
        {
            crossings++;
            travelled += hit.distance + step;
            ray.origin = hit.point + ray.direction * step;
        }
        return crossings;
    }

    // Le point est-il à l'intérieur d'un des volumes fermés ? (test de parité)
    public static bool IsInside(Vector3 point, IList<MeshCollider> colliders, Vector3 direction, float maxDistance, float step)
    {
        Ray ray = new Ray(point, direction);
        foreach (MeshCollider col in colliders)
        {
            if (col == null) continue;
            if (CountCrossings(col, ray, maxDistance, step) % 2 == 1) return true;
        }
        return false;
    }

    // Exécute une action avec la détection des faces arrière activée (indispensable au test de parité)
    public static void WithBackfaces(System.Action action)
    {
        bool previous = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;
        try { action(); }
        finally { Physics.queriesHitBackfaces = previous; }
    }
}
