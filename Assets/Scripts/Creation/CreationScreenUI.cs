using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// Écran de fin du mode Libre : un compliment, le gâteau du joueur au centre (CreationShowcase)
// et des étoiles autour (StarSparkles). Boutons : refaire une création, ou revenir au menu.
public class CreationScreenUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI subtitleText;

    [Header("Scènes")]
    [SerializeField] private string replaySceneName = "Travail";
    [SerializeField] private string menuSceneName = "UI-Menu-Principal";

    [Header("Animation du titre")]
    [SerializeField] private float pulseAmount = 0.04f;
    [SerializeField] private float pulseSpeed = 2.5f;

    private static readonly string[] Compliments =
    {
        "Super stylé !", "Trop beau !", "Magnifique !", "Quel talent !", "Un vrai chef !"
    };

    private static readonly string[] Subtitles =
    {
        "Ta création est prête à être dégustée",
        "Ce gâteau mérite une vitrine",
        "Les clients vont adorer"
    };

    // Pattern Observer : prévient (ex : les sons) que la création est présentée
    public static event System.Action OnCreationShown;

    private void Start()
    {
        OnCreationShown?.Invoke();
        if (titleText != null) titleText.text = Compliments[Random.Range(0, Compliments.Length)];
        if (subtitleText != null) subtitleText.text = Subtitles[Random.Range(0, Subtitles.Length)];
    }

    private void Update()
    {
        if (titleText != null)
            titleText.rectTransform.localScale = Vector3.one * (1f + pulseAmount * Mathf.Sin(Time.time * pulseSpeed));
    }

    // Nouvelle création : retour direct dans la scène Travail, toujours en mode Libre
    public void Replay()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetGameMode(GameManager.GameMode.Libre);
            GameManager.Instance.ChangeState(GameManager.GameState.Gateau);
        }
        SceneManager.LoadScene(replaySceneName);
    }

    public void Quit()
    {
        SceneManager.LoadScene(menuSceneName);
    }
}
