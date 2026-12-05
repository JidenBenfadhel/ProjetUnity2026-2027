using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// Écran de score final (scène UI-Score).
// Affiche : Gagné/Perdu, étoiles, pourcentage de ressemblance, commentaire,
// détail par critère, temps mis, et les boutons Rejouer / Quitter.
public class ScoreScreenUI : MonoBehaviour
{
    [System.Serializable]
    public class CriterionUI
    {
        public TextMeshProUGUI label;
        public RectTransform barFill;
        public TextMeshProUGUI value;
    }

    [Header("Textes")]
    [SerializeField] private TextMeshProUGUI resultText;
    [SerializeField] private TextMeshProUGUI percentText;
    [SerializeField] private TextMeshProUGUI commentText;
    [SerializeField] private TextMeshProUGUI timeText;

    [Header("Étoiles")]
    [SerializeField] private Image[] stars = new Image[3];
    [SerializeField] private Sprite starFull;
    [SerializeField] private Sprite starEmpty;

    [Header("Détail par critère (Forme, Glaçage, Décorations)")]
    [SerializeField] private CriterionUI[] criteria = new CriterionUI[3];

    [Header("Seuils (en %)")]
    [SerializeField] private float threeStarsThreshold = 90f;
    [SerializeField] private float twoStarsThreshold = 70f;
    [Tooltip("En dessous de ce pourcentage, la partie est perdue")]
    [SerializeField] private float winThreshold = 50f;

    [Header("Couleurs")]
    [SerializeField] private Color winColor = new Color32(245, 143, 164, 255);
    [SerializeField] private Color loseColor = new Color32(113, 89, 80, 255);

    [Header("TEMPORAIRE - valeurs utilisées tant que l'algo de comparaison n'existe pas")]
    [SerializeField] private float demoShape = 90f;
    [SerializeField] private float demoFrosting = 60f;
    [SerializeField] private float demoDecorations = 75f;
    [Tooltip("Utilisé si la scène est lancée sans être passée par le chrono (TimerManager)")]
    [SerializeField] private float demoTimeTaken = 83f;
    [SerializeField] private float demoTimeAllowed = 120f;

    [Header("Scènes")]
    [Tooltip("Scène chargée par le bouton Rejouer")]
    [SerializeField] private string replaySceneName = "Boutique";
    [Tooltip("Laisser vide pour quitter le jeu (comme le menu). Sinon, nom de la scène à charger.")]
    [SerializeField] private string quitSceneName = "";

    // Pattern Observer : prévient (ex : les sons) du résultat affiché (vrai = gagné)
    public static event System.Action<bool> OnResultShown;

    private void Start()
    {
        Refresh();
    }

    // Met à jour tout l'affichage avec les données de ScoreData (ou les valeurs de démo).
    public void Refresh()
    {
        float shape, frosting, decorations, similarity;

        if (ScoreData.HasScore)
        {
            shape = ScoreData.Shape;
            frosting = ScoreData.Frosting;
            decorations = ScoreData.Decorations;
            similarity = ScoreData.Similarity;
        }
        else
        {
            // TEMPORAIRE : en attendant l'algorithme, le score global = moyenne des critères.
            shape = demoShape;
            frosting = demoFrosting;
            decorations = demoDecorations;
            similarity = (shape + frosting + decorations) / 3f;
        }

        similarity = Mathf.Clamp(similarity, 0f, 100f);
        int starCount = GetStarCount(similarity);
        bool won = similarity >= winThreshold;
        OnResultShown?.Invoke(won);

        if (resultText != null)
        {
            resultText.text = won ? "Gagné !" : "Perdu...";
            resultText.color = won ? winColor : loseColor;
        }

        if (percentText != null)
            percentText.text = Mathf.RoundToInt(similarity) + " %";

        if (commentText != null)
            commentText.text = GetComment(similarity);

        for (int i = 0; i < stars.Length; i++)
        {
            if (stars[i] != null)
                stars[i].sprite = i < starCount ? starFull : starEmpty;
        }

        SetCriterion(0, shape);
        SetCriterion(1, frosting);
        SetCriterion(2, decorations);

        if (timeText != null)
        {
            if (ScoreData.HasTime)
                timeText.text = FormatTime(ScoreData.TimeTaken, ScoreData.TimeAllowed);
            else if (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameManager.GameMode.Libre)
                timeText.text = "Temps : Mode Libre";
            else
                timeText.text = FormatTime(demoTimeTaken, demoTimeAllowed); // TEMPORAIRE
        }
    }

    private int GetStarCount(float similarity)
    {
        if (similarity >= threeStarsThreshold) return 3;
        if (similarity >= twoStarsThreshold) return 2;
        if (similarity >= winThreshold) return 1;
        return 0;
    }

    private string GetComment(float similarity)
    {
        if (similarity >= threeStarsThreshold) return "Parfait ! Le client est ravi !";
        if (similarity >= twoStarsThreshold) return "Très bien joué !";
        if (similarity >= winThreshold) return "Pas mal, mais peut mieux faire";
        return "Le client repart déçu... Réessaie !";
    }

    private void SetCriterion(int index, float percent)
    {
        if (criteria == null || index >= criteria.Length || criteria[index] == null) return;

        percent = Mathf.Clamp(percent, 0f, 100f);
        CriterionUI c = criteria[index];

        if (c.value != null)
            c.value.text = Mathf.RoundToInt(percent) + " %";

        if (c.barFill != null)
        {
            c.barFill.anchorMin = new Vector2(0f, 0f);
            c.barFill.anchorMax = new Vector2(percent / 100f, 1f);
            c.barFill.offsetMin = Vector2.zero;
            c.barFill.offsetMax = Vector2.zero;
        }
    }

    private string FormatTime(float taken, float allowed)
    {
        string text = "Temps : " + ToMinSec(taken);
        if (allowed > 0f) text += " / " + ToMinSec(allowed);
        return text;
    }

    private string ToMinSec(float seconds)
    {
        seconds = Mathf.Max(0f, seconds);
        int m = Mathf.FloorToInt(seconds / 60f);
        int s = Mathf.FloorToInt(seconds % 60f);
        return string.Format("{0:00}:{1:00}", m, s);
    }

    // ---- Boutons ----

    public void Replay()
    {
        ScoreData.Clear();

        if (GameManager.Instance != null)
            GameManager.Instance.ChangeState(GameManager.GameState.Client);

        if (!string.IsNullOrEmpty(replaySceneName))
            SceneManager.LoadScene(replaySceneName);
        else
            Debug.LogWarning("ScoreScreenUI : aucune scène renseignée pour Rejouer !");
    }

    public void Quit()
    {
        ScoreData.Clear();

        if (!string.IsNullOrEmpty(quitSceneName))
        {
            if (GameManager.Instance != null)
                GameManager.Instance.ChangeState(GameManager.GameState.Menu);
            SceneManager.LoadScene(quitSceneName);
            return;
        }

        GameManager.QuitGame();
    }
}
