// Données transmises à l'écran de score (UI-Score).
// Classe statique : les valeurs survivent au changement de scène.
//
// - Le temps est enregistré automatiquement par TimerManager quand le jeu passe en état Score.
// - Le score sera rempli plus tard par l'algorithme de comparaison avec ScoreData.SetScore(...).
// Tant que rien n'est rempli, l'écran de score affiche des valeurs temporaires (démo).
public static class ScoreData
{
    // Score (en %, de 0 à 100)
    public static bool HasScore { get; private set; }
    public static float Similarity { get; private set; }
    public static float Shape { get; private set; }
    public static float Frosting { get; private set; }
    public static float Decorations { get; private set; }

    // Temps (en secondes)
    public static bool HasTime { get; private set; }
    public static float TimeTaken { get; private set; }
    public static float TimeAllowed { get; private set; }

    public static void SetScore(float similarity, float shape, float frosting, float decorations)
    {
        Similarity = similarity;
        Shape = shape;
        Frosting = frosting;
        Decorations = decorations;
        HasScore = true;
    }

    public static void SetTime(float timeTaken, float timeAllowed)
    {
        TimeTaken = timeTaken;
        TimeAllowed = timeAllowed;
        HasTime = true;
    }

    public static void Clear()
    {
        HasScore = false;
        HasTime = false;
        Similarity = Shape = Frosting = Decorations = 0f;
        TimeTaken = TimeAllowed = 0f;
    }
}
