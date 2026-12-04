using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TimerManager : MonoBehaviour
{
    [Header("UI - Interface")]
    [Tooltip("Composant texte du chrono (HUD)")]
    public TextMeshProUGUI timerText;

    [Tooltip("Image de remplissage de la barre (Image Type = Filled, Horizontal)")]
    public Image timerBar;

    [Tooltip("Couleur de la barre selon le temps restant (gauche = vide, droite = plein)")]
    public Gradient barColor;

    [Header("Démarrage")]
    [Tooltip("Lance le chrono dès l'ouverture de la scène (pratique pour tester la scène Travail seule)")]
    public bool startOnSceneLoad = false;

    [Tooltip("Temps utilisé si aucune recette/commande n'est trouvée")]
    public float defaultTime = 60f;

    private float currentTime;
    private float totalTime;
    private bool isTimerRunning = false;
    private ClientManager clientManager;

    // Temps ecoule depuis le debut de la preparation (en secondes).
    public float ElapsedTime => totalTime - currentTime;

    private void Awake()
    {
        clientManager = FindAnyObjectByType<ClientManager>();
    }

    private void OnEnable()
    {
        GameManager.OnGameStateChanged += HandleGameStateChanged;
    }

    private void OnDisable()
    {
        GameManager.OnGameStateChanged -= HandleGameStateChanged;
    }

    private void Start()
    {
        // Cas normal : on arrive de la Boutique, le jeu est deja en etat "Gateau".
        if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameManager.GameState.Gateau)
        {
            HandleGameStateChanged(GameManager.GameState.Gateau);
        }
        else if (startOnSceneLoad)
        {
            Debug.Log("TimerManager : démarrage automatique (Start On Scene Load)");
            StartTimer();
        }
        else if (GameManager.Instance != null)
        {
            // Si l'état "Gateau" a été annoncé AVANT que cette scène soit chargée,
            // on ne l'a pas reçu : on le vérifie nous-mêmes.
            HandleGameStateChanged(GameManager.Instance.CurrentState);
        }
    }

    private void HandleGameStateChanged(GameManager.GameState newState)
    {
        // Fin de partie : on transmet le temps mis a l'ecran de score (UI-Score).
        if (newState == GameManager.GameState.Score && totalTime > 0f)
        {
            ScoreData.SetTime(totalTime - currentTime, totalTime);
        }

        Debug.Log("TimerManager : état = " + newState);

        if (newState == GameManager.GameState.Gateau)
        {
            if (GameManager.Instance.CurrentMode == GameManager.GameMode.Challenge)
            {
                StartTimer();
            }
            else
            {
                if (timerText != null) timerText.text = "Mode Libre";
                if (timerBar != null) timerBar.gameObject.SetActive(false);
                isTimerRunning = false;
            }
        }
        else
        {
            isTimerRunning = false;
        }
    }

    private void StartTimer()
    {
        // 1) Temps de la recette actuelle (ou de son niveau) via le RecipeSelector
        if (RecipeSelector.Instance != null && RecipeSelector.Instance.GetOrPickRecipe() != null
            && RecipeSelector.Instance.CurrentTimeAllowed > 0f)
        {
            totalTime = RecipeSelector.Instance.CurrentTimeAllowed;
        }
        // 2) Sinon, temps de la commande du ClientManager
        else if (clientManager != null && clientManager.currentOrder != null)
        {
            totalTime = clientManager.currentOrder.timeAllowed;
        }
        // 3) Sinon, temps par défaut
        else
        {
            Debug.LogWarning("TimerManager : aucune recette trouvée, temps par défaut utilisé");
            totalTime = defaultTime;
        }

        currentTime = totalTime;
        isTimerRunning = true;
        if (timerBar != null) timerBar.gameObject.SetActive(true);
        UpdateTimerUI();
    }

    private void Update()
    {
        if (!isTimerRunning) return;

        currentTime -= Time.deltaTime;

        if (currentTime <= 0)
        {
            currentTime = 0;
            isTimerRunning = false;
            UpdateTimerUI();
            Debug.Log("Temps écoulé ! Fin de la préparation.");

            if (GameManager.Instance != null)
                GameManager.Instance.ChangeState(GameManager.GameState.Score);
            return;
        }

        UpdateTimerUI();
    }

    private void UpdateTimerUI()
    {
        if (timerText != null)
        {
            int minutes = Mathf.FloorToInt(currentTime / 60);
            int seconds = Mathf.FloorToInt(currentTime % 60);
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        }

        if (timerBar != null && totalTime > 0)
        {
            float ratio = currentTime / totalTime;
            if (timerBar.type == Image.Type.Filled)
            {
                timerBar.fillAmount = ratio;
            }
            else
            {
                // Barre arrondie (Sliced) : on reduit sa largeur au lieu de la rogner.
                RectTransform rt = timerBar.rectTransform;
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(ratio, 1f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            timerBar.color = barColor.Evaluate(ratio);
        }
    }
}