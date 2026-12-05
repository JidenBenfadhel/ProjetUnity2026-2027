using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Boutique : quand le client arrive au comptoir, sa commande (fiche recette)
// s'affiche en grand avec le bouton "Go to Bake", qui ouvre la scène Travail.
public class BoutiqueOrderUI : MonoBehaviour
{
    [Header("Interface")]
    [Tooltip("Panneau de la commande (fond assombri + recette + bouton), caché au départ")]
    [SerializeField] private GameObject orderPanel;

    [Tooltip("Image qui affiche la fiche recette")]
    public Image recipeImage;

    [Tooltip("Contenu qui fait un petit effet de zoom à l'apparition (optionnel)")]
    [SerializeField] private RectTransform popContent;

    [Header("Scène suivante")]
    [SerializeField] private string bakeSceneName = "Travail";

    [Header("Sécurité")]
    [Tooltip("Si aucun client n'arrive (ex : pas de connexion Genies), la commande s'affiche quand même après ce délai (en secondes). 0 = jamais.")]
    [SerializeField] private float fallbackDelay = 20f;

    private bool shown = false;

    private void OnEnable()
    {
        NPCManager.OnCustomerArrived += HandleCustomerArrived;
    }

    private void OnDisable()
    {
        NPCManager.OnCustomerArrived -= HandleCustomerArrived;
    }

    private void Start()
    {
        if (orderPanel != null) orderPanel.SetActive(false);

        if (GameManager.Instance != null)
            GameManager.Instance.ChangeState(GameManager.GameState.Client);

        if (fallbackDelay > 0f)
            StartCoroutine(FallbackRoutine());
    }

    private IEnumerator FallbackRoutine()
    {
        yield return new WaitForSeconds(fallbackDelay);
        if (!shown)
        {
            Debug.LogWarning("BoutiqueOrderUI : aucun client n'est arrivé au comptoir, la commande s'affiche quand même.");
            ShowOrder();
        }
    }

    private void HandleCustomerArrived(NPCManager customer)
    {
        ShowOrder();
    }

    // Affiche la commande (une nouvelle recette est tirée pour ce client)
    public void ShowOrder()
    {
        if (shown) return;
        shown = true;

        CakeRecipeSO recipe = null;
        if (RecipeSelector.Instance != null)
            recipe = RecipeSelector.Instance.PickNewRecipe();

        if (recipeImage != null && recipe != null && recipe.recipeImage != null)
            recipeImage.sprite = recipe.recipeImage;

        if (orderPanel != null) orderPanel.SetActive(true);

        if (popContent != null)
            StartCoroutine(PopRoutine());
    }

    private IEnumerator PopRoutine()
    {
        float t = 0f;
        const float duration = 0.25f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            // petit rebond : 0.8 -> 1.05 -> 1
            float s = k < 0.7f ? Mathf.Lerp(0.8f, 1.05f, k / 0.7f) : Mathf.Lerp(1.05f, 1f, (k - 0.7f) / 0.3f);
            popContent.localScale = Vector3.one * s;
            yield return null;
        }
        popContent.localScale = Vector3.one;
    }

    // Bouton "Go to Bake"
    public void GoToBake()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.ChangeState(GameManager.GameState.Gateau); // lance le chrono dans Travail

        SceneManager.LoadScene(bakeSceneName);
    }
}
