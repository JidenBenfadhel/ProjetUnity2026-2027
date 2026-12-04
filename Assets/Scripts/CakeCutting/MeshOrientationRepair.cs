using UnityEngine;

// Remet dans le bon sens les faces d'un morceau de gâteau (normales vers l'extérieur).
//
// Après plusieurs découpes, certains triangles se retrouvent "à l'envers" : ils sont mal éclairés
// (ou invisibles si le matériau n'affiche qu'une face). Pour chaque triangle, on lance un rayon
// depuis son centre, dans la direction de sa normale, et on compte combien de fois il traverse
// la surface du morceau (test de parité) :
//   - nombre pair   -> le rayon sort du volume : la normale pointe vers l'extérieur (correct)
//   - nombre impair -> le rayon reste dans le volume : la normale pointe vers l'intérieur -> on retourne le triangle
// Les rayons sont lancés avec le moteur physique (MeshCollider.Raycast, voir MeshRaycastUtils).
public static class MeshOrientationRepair
{
    // Direction légèrement décalée pour éviter de passer pile sur une arête
    static readonly Vector3 Jitter = new Vector3(0.0123f, 0.0071f, 0.0037f);

    // Retourne le nombre de triangles corrigés
    public static int FixOutwardNormals(GameObject piece)
    {
        MeshFilter mf = piece != null ? piece.GetComponent<MeshFilter>() : null;
        MeshCollider col = piece != null ? piece.GetComponent<MeshCollider>() : null;
        if (mf == null || mf.sharedMesh == null || col == null) return 0;

        Mesh mesh = mf.sharedMesh;
        col.sharedMesh = null;
        col.sharedMesh = mesh; // collider à jour avec le maillage actuel

        Vector3[] v = mesh.vertices;
        int[] tris = mesh.triangles;
        int[] result = (int[])tris.Clone();
        Transform t = piece.transform;

        float size = mesh.bounds.size.magnitude * Mathf.Max(t.lossyScale.x, t.lossyScale.y, t.lossyScale.z);
        float step = size * 1e-4f;
        float maxDistance = size * 2f;

        int flipped = 0;
        MeshRaycastUtils.WithBackfaces(() =>
        {
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = t.TransformPoint(v[tris[i]]);
                Vector3 b = t.TransformPoint(v[tris[i + 1]]);
                Vector3 c = t.TransformPoint(v[tris[i + 2]]);
                Vector3 normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < 1e-12f) continue; // triangle dégénéré
                normal.Normalize();

                Ray ray = new Ray((a + b + c) / 3f + normal * step, (normal + Jitter).normalized);
                if (MeshRaycastUtils.CountCrossings(col, ray, maxDistance, step) % 2 == 1)
                {
                    result[i + 1] = tris[i + 2]; // on échange deux sommets : le triangle change de sens
                    result[i + 2] = tris[i + 1];
                    flipped++;
                }
            }
        });

        if (flipped > 0)
        {
            mesh.triangles = result;
            mesh.RecalculateNormals();
            col.sharedMesh = null;
            col.sharedMesh = mesh;
        }
        return flipped;
    }
}
