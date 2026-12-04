using System.Collections.Generic;
using UnityEngine;

// Fonctions utiles autour du gâteau sculpté (système de découpe UnifiedMeshSplitter de l'équipe).
// Le "principal" est le seul objet que le système sait découper ; les autres morceaux
// sont des copies posées exactement au même endroit (même repère).
public static class CakeSculptHelper
{
    // ======================= MORCEAUX =======================

    // Tous les morceaux encore présents (le principal + les parts découpées)
    public static List<GameObject> GetPieces(UnifiedMeshSplitter main)
    {
        UnifiedMeshSplitter.TrackedObjects.RemoveAll(o => o == null);
        List<GameObject> pieces = new List<GameObject>();
        foreach (GameObject o in UnifiedMeshSplitter.TrackedObjects)
        {
            if (o == null || !o.activeInHierarchy) continue;
            if (main != null && o.transform.parent != main.transform.parent) continue;
            pieces.Add(o);
        }
        return pieces;
    }

    public static Mesh GetMesh(GameObject go)
    {
        MeshFilter mf = go != null ? go.GetComponent<MeshFilter>() : null;
        return mf != null ? mf.sharedMesh : null;
    }

    static void SetMesh(GameObject go, Mesh mesh)
    {
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshCollider col = go.GetComponent<MeshCollider>();
        if (col != null)
        {
            col.sharedMesh = null;
            col.sharedMesh = mesh;
        }
    }

    static void DestroyPiece(GameObject piece)
    {
        UnifiedMeshSplitter.TrackedObjects.Remove(piece);
        piece.SetActive(false); // disparaît tout de suite (Destroy n'agit qu'en fin d'image)
        Object.Destroy(piece);
    }

    // Le principal prend la forme d'un autre morceau, qui disparaît
    public static void ReplaceMainWith(UnifiedMeshSplitter main, GameObject piece)
    {
        SetMesh(main.gameObject, GetMesh(piece));
        DestroyPiece(piece);
    }

    // Échange les formes du principal et d'un morceau (invisible pour le joueur) :
    // permet de découper n'importe quel morceau.
    public static void SwapWithMain(UnifiedMeshSplitter main, GameObject piece)
    {
        Mesh a = GetMesh(main.gameObject);
        Mesh b = GetMesh(piece);
        SetMesh(main.gameObject, b);
        SetMesh(piece, a);
    }

    // Supprimer le principal = le remplacer par le plus gros morceau restant
    public static void DeleteMain(UnifiedMeshSplitter main)
    {
        GameObject biggest = null;
        float biggestVolume = 0f;
        foreach (GameObject piece in GetPieces(main))
        {
            if (piece == main.gameObject) continue;
            Mesh m = GetMesh(piece);
            if (m == null) continue;
            float volume = m.bounds.size.x * m.bounds.size.y * m.bounds.size.z;
            if (volume > biggestVolume) { biggestVolume = volume; biggest = piece; }
        }

        if (biggest == null)
        {
            Debug.Log("CakeSculptHelper : impossible de supprimer tout le gâteau !");
            return;
        }
        ReplaceMainWith(main, biggest);
    }

    // Gâteau neuf (pavé de départ), les autres morceaux disparaissent
    public static void ResetCake(UnifiedMeshSplitter main)
    {
        foreach (GameObject piece in GetPieces(main))
            if (piece != main.gameObject) DestroyPiece(piece);

        BoxMeshGenerator generator = main.GetComponent<BoxMeshGenerator>();
        if (generator != null) generator.GenerateBox();
    }

    // À la fin du sculptage : tous les morceaux restants font partie du gâteau
    public static void FinalizeCake(UnifiedMeshSplitter main)
    {
        foreach (GameObject piece in GetPieces(main))
        {
            piece.tag = "Cake";
            piece.layer = main.gameObject.layer;

            // Faces remises dans le bon sens (éclairage correct du glaçage)
            MeshOrientationRepair.FixOutwardNormals(piece);
        }
    }

    // ======================= DÉCOUPES AUTOMATIQUES =======================

    // Découpe le principal et renvoie le nouveau morceau créé (null si la découpe a échoué)
    public static GameObject CutAndGetNewPiece(UnifiedMeshSplitter main, List<Vector3> worldPoints, List<Vector3> worldNormals)
    {
        HashSet<GameObject> before = new HashSet<GameObject>(GetPieces(main));
        if (!main.PerformCut(worldPoints, worldNormals)) return null;
        foreach (GameObject piece in GetPieces(main))
            if (!before.Contains(piece)) return piece;
        return null;
    }

    // Découpe le principal selon un plan et enlève la partie située du côté vers lequel pointe "normal"
    public static bool CutByPlane(UnifiedMeshSplitter main, Vector3 worldPoint, Vector3 worldNormal)
    {
        worldNormal.Normalize();
        Vector3 t1 = Vector3.Cross(worldNormal, Vector3.up);
        if (t1.sqrMagnitude < 0.01f) t1 = Vector3.Cross(worldNormal, Vector3.right);
        t1.Normalize();
        Vector3 t2 = Vector3.Cross(worldNormal, t1).normalized;
        float s = 0.5f;

        // 3 points dans le plan, avec des normales différentes -> le système fait une coupe plane
        List<Vector3> points = new List<Vector3> { worldPoint + t1 * s, worldPoint - t1 * s, worldPoint + t2 * s };
        List<Vector3> normals = new List<Vector3> { t2, t2, worldNormal };

        GameObject piece = CutAndGetNewPiece(main, points, normals);
        if (piece == null) return false;

        // Quel morceau est du côté à enlever ?
        bool pieceIsOutside = SideOfPlane(piece, worldPoint, worldNormal) > 0f;
        if (pieceIsOutside) DestroyPiece(piece);
        else ReplaceMainWith(main, piece);
        return true;
    }

    // Somme des distances (signées) des sommets du morceau au plan : > 0 = le morceau est du côté de la normale
    static float SideOfPlane(GameObject piece, Vector3 worldPoint, Vector3 worldNormal)
    {
        Mesh m = GetMesh(piece);
        if (m == null) return 0f;
        float sum = 0f;
        foreach (Vector3 v in m.vertices)
            sum += Vector3.Dot(piece.transform.TransformPoint(v) - worldPoint, worldNormal);
        return sum;
    }

    // Découpe une forme ronde sur le dessus. keepInside = garder le rond (sinon : le creuser)
    public static bool CutCircleFromTop(UnifiedMeshSplitter main, float radiusRatio, bool keepInside, int segments = 32)
    {
        Mesh mesh = GetMesh(main.gameObject);
        if (mesh == null) return false;
        Bounds b = mesh.bounds;
        float radius = radiusRatio * Mathf.Min(b.size.x, b.size.z);

        Transform t = main.transform;
        Vector3 up = t.up;
        List<Vector3> points = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            Vector3 local = new Vector3(b.center.x + Mathf.Cos(a) * radius, b.max.y, b.center.z + Mathf.Sin(a) * radius);
            points.Add(t.TransformPoint(local) + up * 0.002f);
            normals.Add(up);
        }
        points.Add(points[0]);
        normals.Add(normals[0]);

        GameObject piece = CutAndGetNewPiece(main, points, normals);
        if (piece == null) return false;

        if (keepInside) ReplaceMainWith(main, piece); // on garde le rond
        else DestroyPiece(piece);                     // on enlève le rond (creux)
        return true;
    }

    // Arrondit le gâteau avec des coupes planes verticales tout autour (marche sur n'importe quelle forme)
    public static bool RoundByPlanes(UnifiedMeshSplitter main, float radiusRatio, int segments = 24)
    {
        Mesh mesh = GetMesh(main.gameObject);
        if (mesh == null) return false;
        Bounds b = mesh.bounds;
        float radius = radiusRatio * Mathf.Min(b.size.x, b.size.z);
        Transform t = main.transform;
        Vector3 center = t.TransformPoint(b.center);

        bool any = false;
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            Vector3 dir = t.TransformDirection(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))).normalized;
            if (CutByPlane(main, center + dir * radius, dir)) any = true;
        }
        return any;
    }

    // Le gâteau est-il encore le pavé de départ (rien n'a été découpé) ?
    public static bool IsUntouchedBox(UnifiedMeshSplitter main)
    {
        Mesh m = GetMesh(main.gameObject);
        return m != null && m.name == "InitialBox" && GetPieces(main).Count <= 1;
    }

    // ======================= ANNULER =======================

    public class CakeState
    {
        public Mesh main;
        public List<Mesh> pieces = new List<Mesh>();
    }

    public static CakeState Capture(UnifiedMeshSplitter main)
    {
        CakeState s = new CakeState { main = GetMesh(main.gameObject) };
        foreach (GameObject piece in GetPieces(main))
            if (piece != main.gameObject) s.pieces.Add(GetMesh(piece));
        return s;
    }

    // Même ensemble de formes ? (l'ordre et le rôle de "principal" ne comptent pas)
    public static bool SameState(CakeState a, CakeState b)
    {
        if (a == null || b == null) return false;
        if (a.pieces.Count != b.pieces.Count) return false;
        HashSet<Mesh> setA = new HashSet<Mesh>(a.pieces) { a.main };
        HashSet<Mesh> setB = new HashSet<Mesh>(b.pieces) { b.main };
        return setA.SetEquals(setB);
    }

    public static void Restore(UnifiedMeshSplitter main, CakeState s)
    {
        foreach (GameObject piece in GetPieces(main))
            if (piece != main.gameObject) DestroyPiece(piece);

        SetMesh(main.gameObject, s.main);
        foreach (Mesh m in s.pieces)
            CreatePiece(main, m);
    }

    // Recrée un morceau comme le fait UnifiedMeshSplitter
    static GameObject CreatePiece(UnifiedMeshSplitter main, Mesh mesh)
    {
        GameObject go = new GameObject("Morceau");
        go.layer = main.gameObject.layer;
        go.transform.SetParent(main.transform.parent, false);
        go.transform.position = main.transform.position;
        go.transform.rotation = main.transform.rotation;
        go.transform.localScale = main.transform.localScale;

        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = main.cutPieceMaterial != null
            ? main.cutPieceMaterial : main.GetComponent<MeshRenderer>().sharedMaterial;
        MeshCollider col = go.AddComponent<MeshCollider>();
        col.sharedMesh = mesh;

        UnifiedMeshSplitter.TrackedObjects.Add(go);
        return go;
    }
}
