using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// Scène Travail : enchaîne les étapes de préparation du gâteau
//   Sculptage -> Glaçage -> Déco
// - Le bouton "Next Step" passe à l'étape suivante, il devient "Finish" à la dernière.
// - "Finish" (ou la fin du chrono) termine la préparation et ouvre l'écran de score.
// - Chaque étape active ses propres objets (outils, inventaires...) et désactive ceux des autres.
public class BakeStepManager : MonoBehaviour
{
    public enum BakeStep { Sculptage, Glacage, Decoration }

    public static BakeStepManager Instance { get; private set; }

    // Prévient les autres scripts quand l'étape change
    public static event System.Action<BakeStep> OnStepChanged;

    // Prévient quand la préparation est terminée (le juge compare alors le gâteau à la recette)
    public static event System.Action OnBakeFinished;

    [System.Serializable]
    public class StepInfo
    {
        public string title = "Sculptage";
        [TextArea] public string instruction = "";
        [Tooltip("Objets actifs uniquement pendant cette étape (outils, panneaux d'interface...)")]
        public GameObject[] objects = new GameObject[0];
    }

    [Header("Étapes (dans l'ordre : Sculptage, Glaçage, Déco)")]
    [SerializeField] private StepInfo[] steps = new StepInfo[3]
    {
        new StepInfo { title = "Sculptage", instruction = "Sculpte la forme du gâteau" },
        new StepInfo { title = "Glaçage", instruction = "Choisis une couleur puis clique sur le gâteau" },
        new StepInfo { title = "Déco", instruction = "Choisis une déco puis clique sur le gâteau pour la poser" },
    };

    [Header("Interface")]
    [Tooltip("Texte de l'étape dans le bandeau du haut (ex : Étape 1/3 · Sculptage)")]
    [SerializeField] private TextMeshProUGUI stepText;
    [Tooltip("Texte de la consigne en bas de l'écran")]
    [SerializeField] private TextMeshProUGUI instructionText;
    [Tooltip("Bouton Next Step (caché à la dernière étape)")]
    [SerializeField] private GameObject nextButton;
    [Tooltip("Bouton Finish (affiché seulement à la dernière étape)")]
    [SerializeField] private GameObject finishButton;

    [Header("Fin de partie")]
    [SerializeField] private string scoreSceneName = "UI-Score";
    [Tooltip("Scène de fin du mode Libre (présentation de la création)")]
    [SerializeField] private string creationSceneName = "UI-Creation";

    public BakeStep CurrentStep { get; private set; } = BakeStep.Sculptage;
    public bool IsFinished { get; private set; }

    private void Awake()
    {
        Instance = this;

        // Scène lancée directement (test) : on se met en mode Challenge + état Gâteau
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Gateau)
        {
            GameManager.Instance.SetGameMode(GameManager.GameMode.Challenge);
            GameManager.Instance.ChangeState(GameManager.GameState.Gateau);
        }
    }

    private void OnEnable()
    {
        GameManager.OnGameStateChanged += HandleGameStateChanged;
    }

    private void OnDisable()
    {
        GameManager.OnGameStateChanged -= HandleGameStateChanged;
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        GoToStep(BakeStep.Sculptage);
    }

    // ---- Bouton Next Step / Finish ----
    public void NextStep()
    {
        if (IsFinished) return;

        if (CurrentStep == BakeStep.Decoration)
            Finish();
        else
            GoToStep(CurrentStep + 1);
    }

    public void GoToStep(BakeStep step)
    {
        CurrentStep = step;
        int index = (int)step;

        // Active les objets de l'étape, désactive ceux des autres
        for (int i = 0; i < steps.Length; i++)
        {
            if (steps[i] == null || steps[i].objects == null) continue;
            foreach (GameObject go in steps[i].objects)
                if (go != null && i != index) go.SetActive(false);
        }
        if (index < steps.Length && steps[index] != null && steps[index].objects != null)
        {
            foreach (GameObject go in steps[index].objects)
                if (go != null) go.SetActive(true);
        }

        // Outil actif (utilisé par le glaçage et la pose des décos)
        if (ToolManager.Instance != null)
        {
            switch (step)
            {
                case BakeStep.Sculptage: ToolManager.Instance.SetTool(ToolType.Sculptage); break;
                case BakeStep.Glacage: ToolManager.Instance.SetTool(ToolType.Glacage); break;
                case BakeStep.Decoration: ToolManager.Instance.SetTool(ToolType.Aucun); break; // en attente du choix d'une déco
            }
        }

        // Interface
        StepInfo info = index < steps.Length ? steps[index] : null;
        if (stepText != null && info != null)
            stepText.text = "Étape " + (index + 1) + "/" + steps.Length + " · " + info.title;
        if (instructionText != null && info != null)
            instructionText.text = info.instruction;
        bool lastStep = step == BakeStep.Decoration;
        if (nextButton != null) nextButton.SetActive(!lastStep);
        if (finishButton != null) finishButton.SetActive(lastStep);

        OnStepChanged?.Invoke(step);
        Debug.Log("BakeStepManager : étape " + info?.title);
    }

    // ---- Fin de la préparation ----
    public void Finish()
    {
        if (IsFinished) return;
        IsFinished = true;

        // L'état Score arrête le chrono et lui fait enregistrer le temps mis (ScoreData)
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Score)
            GameManager.Instance.ChangeState(GameManager.GameState.Score);

        // Prévient les autres scripts avant de quitter la scène :
        //  - Challenge : CakeJudge compare le gâteau à la recette
        //  - Libre     : FreeModeTravail garde le gâteau pour la scène de présentation
        OnBakeFinished?.Invoke();

        if (GameManager.IsFreeMode)
        {
            SceneManager.LoadScene(creationSceneName);
            return;
        }

        if (RecipeSelector.Instance != null)
            RecipeSelector.Instance.CompleteOrder(); // passe à la commande suivante (et au niveau suivant)

        SceneManager.LoadScene(scoreSceneName);
    }

    // Fin du chrono : TimerManager passe le jeu en état Score -> on termine aussi
    private void HandleGameStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.Score && !IsFinished)
            Finish();
    }
}
