using System.Collections.Generic;
using UnityEngine;

// Construit la "tranche" (face de coupe) d'un maillage fermé coupé par un plan.
//
// Le système de découpe supposait que le gâteau était un pavé : la face de coupe était un rectangle
// aux dimensions de la boîte englobante, ou un polygone trié autour de son centre (forme convexe).
// Sur un gâteau rond, creusé ou en pente, la face dépassait du gâteau ou bouchait les creux.
//
// Méthode utilisée ici, valable pour n'importe quelle forme fermée (même concave ou trouée) :
//   1) on coupe chaque triangle du maillage par le plan -> petits segments 2D = contour de la section ;
//   2) on découpe le plan en bandes verticales aux abscisses des extrémités des segments ;
//   3) dans chaque bande, on trie les segments qui la traversent de bas en haut : d'après la règle
//      pair-impair, l'intérieur du gâteau est entre le 1er et le 2e, entre le 3e et le 4e, etc. ;
//   4) chaque zone intérieure est un trapèze -> 2 triangles.
// Les triangles renvoyés ont leur normale du côté de "planeNormal".
public static class CrossSectionBuilder
{
    const float Epsilon = 1e-5f;

    // Segment du contour, dans le repère 2D du plan (s = abscisse le long de uAxis, d = ordonnée)
    private struct Segment
    {
        public float s0, d0, s1, d1; // s0 < s1

        public float DAt(float s)
        {
            return d0 + (d1 - d0) * (s - s0) / (s1 - s0);
        }
    }

    // triangles   : soupe de triangles du maillage avant la coupe (3 sommets par triangle)
    // planePoint  : un point du plan de coupe, origine du repère 2D
    // planeNormal : normale du plan
    // uAxis       : direction des bandes, dans le plan
    // sMin, sMax  : limite optionnelle le long de uAxis (ex : paroi d'un emporte-pièce, de la longueur d'un côté)
    // Renvoie une soupe de triangles (3 sommets par triangle).
    public static List<Vector3> Build(IList<Vector3> triangles, Vector3 planePoint, Vector3 planeNormal, Vector3 uAxis,
                                      float sMin = float.NegativeInfinity, float sMax = float.PositiveInfinity)
    {
        Vector3 n = planeNormal.normalized;
        Vector3 u = Vector3.ProjectOnPlane(uAxis, n).normalized;
        Vector3 v = Vector3.Cross(n, u);

        List<Segment> segments = ExtractSegments(triangles, planePoint, n, u, v, sMin, sMax);
        List<Vector3> result = new List<Vector3>();
        if (segments.Count < 2) return result;

        List<float> cuts = Breakpoints(segments, sMin, sMax);
        List<Segment> crossing = new List<Segment>();

        for (int i = 0; i < cuts.Count - 1; i++)
        {
            float a = cuts[i], b = cuts[i + 1];
            float mid = (a + b) * 0.5f;

            // Segments qui traversent cette bande, triés de bas en haut
            crossing.Clear();
            foreach (Segment seg in segments)
                if (seg.s0 <= mid && seg.s1 >= mid) crossing.Add(seg);
            crossing.Sort((x, y) => x.DAt(mid).CompareTo(y.DAt(mid)));

            // Règle pair-impair : l'intérieur est entre les segments 0-1, 2-3, ...
            for (int k = 0; k + 1 < crossing.Count; k += 2)
            {
                Segment low = crossing[k], high = crossing[k + 1];
                AddQuad(result, n,
                    ToWorld(planePoint, u, v, a, low.DAt(a)),
                    ToWorld(planePoint, u, v, b, low.DAt(b)),
                    ToWorld(planePoint, u, v, b, high.DAt(b)),
                    ToWorld(planePoint, u, v, a, high.DAt(a)));
            }
        }
        return result;
    }

    // 1) Intersection de chaque triangle avec le plan
    static List<Segment> ExtractSegments(IList<Vector3> triangles, Vector3 origin, Vector3 n, Vector3 u, Vector3 v, float sMin, float sMax)
    {
        List<Segment> segments = new List<Segment>();
        Vector3[] hits = new Vector3[2];

        for (int t = 0; t + 2 < triangles.Count; t += 3)
        {
            int count = 0;
            for (int e = 0; e < 3 && count < 2; e++)
            {
                Vector3 p = triangles[t + e];
                Vector3 q = triangles[t + (e + 1) % 3];
                float dp = Vector3.Dot(p - origin, n);
                float dq = Vector3.Dot(q - origin, n);
                // Même convention de côté pour tous les triangles (> 0 ou non) : les segments se raccordent
                if ((dp > 0f) != (dq > 0f))
                    hits[count++] = Vector3.Lerp(p, q, dp / (dp - dq));
            }
            if (count < 2) continue;

            float s0 = Vector3.Dot(hits[0] - origin, u), d0 = Vector3.Dot(hits[0] - origin, v);
            float s1 = Vector3.Dot(hits[1] - origin, u), d1 = Vector3.Dot(hits[1] - origin, v);
            if (s0 > s1) { (s0, s1) = (s1, s0); (d0, d1) = (d1, d0); }
            if (s1 - s0 < Epsilon) continue;          // segment vertical : ne traverse aucune bande
            if (s1 <= sMin || s0 >= sMax) continue;   // hors de la zone demandée

            Segment seg = new Segment { s0 = s0, d0 = d0, s1 = s1, d1 = d1 };
            if (s0 < sMin) { seg.d0 = seg.DAt(sMin); seg.s0 = sMin; }
            if (s1 > sMax) { seg.d1 = seg.DAt(sMax); seg.s1 = sMax; }
            if (seg.s1 - seg.s0 >= Epsilon) segments.Add(seg);
        }
        return segments;
    }

    // 2) Abscisses des bandes : extrémités de tous les segments (sans doublons)
    static List<float> Breakpoints(List<Segment> segments, float sMin, float sMax)
    {
        List<float> values = new List<float>();
        foreach (Segment seg in segments) { values.Add(seg.s0); values.Add(seg.s1); }
        if (!float.IsInfinity(sMin)) values.Add(sMin);
        if (!float.IsInfinity(sMax)) values.Add(sMax);
        values.Sort();

        List<float> unique = new List<float>();
        foreach (float s in values)
            if (unique.Count == 0 || s - unique[unique.Count - 1] > Epsilon) unique.Add(s);
        return unique;
    }

    static Vector3 ToWorld(Vector3 origin, Vector3 u, Vector3 v, float s, float d)
    {
        return origin + u * s + v * d;
    }

    // 4) Trapèze a-b-c-d -> 2 triangles, orientés vers "normal"
    static void AddQuad(List<Vector3> result, Vector3 normal, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        // normale du quadrilatère par ses diagonales : reste juste si un côté est réduit à un point
        bool flip = Vector3.Dot(Vector3.Cross(c - a, d - b), normal) < 0f;
        if (flip) { result.Add(a); result.Add(c); result.Add(b); result.Add(a); result.Add(d); result.Add(c); }
        else { result.Add(a); result.Add(b); result.Add(c); result.Add(a); result.Add(c); result.Add(d); }
    }
}
