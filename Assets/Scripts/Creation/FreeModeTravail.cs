using TMPro;
using UnityEngine;

// Mode Libre dans la scène Travail : même préparation (sculpture, glaçage, déco) mais sans recette ni note.
// - au chargement : cache ce qui concerne la recette (miniature, panneau de recette) ;
//   le chrono affiche déjà "Mode Libre" tout seul (TimerManager) ;
// - à la fin (BakeStepManager.OnBakeFinished, pattern Observer) : confie le gâteau à CreationShowcase
//   pour qu'il soit présenté dans la scène de fin.
public class FreeModeTravail : MonoBehaviour
{
    [Tooltip("Composants désactivés en mode Libre (ex : image et bouton de la miniature de recette)")]
    [SerializeField] private Behaviour[] disabledInFreeMode = new Behaviour[0];

    [Tooltip("Objets cachés en mode Libre (ex : panneau de la recette)")]
    [SerializeField] private GameObject[] hiddenInFreeMode = new GameObject[0];

    [Tooltip("Texte du chrono, qui affiche \"Mode Libre\" : recentré dans le bandeau")]
    [SerializeField] private TextMeshProUGUI modeLabel;

    [Tooltip("Texte sur lequel aligner \"Mode Libre\" (ex : le texte de l'étape)")]
    [SerializeField] private RectTransform alignWith;

    [Tooltip("Racine du gâteau (plateau + gâteau + décos) envoyée à la scène de fin")]
    [SerializeField] private GameObject cakeRoot;

    private void Awake()
    {
        if (!GameManager.IsFreeMode) return;

        foreach (Behaviour b in disabledInFreeMode)
            if (b != null) b.enabled = false;
        foreach (GameObject go in hiddenInFreeMode)
            if (go != null) go.SetActive(false);

        CenterModeLabel();
    }

    // "Mode Libre" prend la place de la barre du chrono, centré au-dessus du texte de l'étape
    private void CenterModeLabel()
    {
        if (modeLabel == null || alignWith == null) return;
        RectTransform label = modeLabel.rectTransform;
        label.sizeDelta = new Vector2(alignWith.rect.width, label.sizeDelta.y);
        label.position = new Vector3(alignWith.position.x, label.position.y, label.position.z);
        modeLabel.alignment = TextAlignmentOptions.Center;
    }

    private void OnEnable()
    {
        BakeStepManager.OnBakeFinished += HandleBakeFinished;
    }

    private void OnDisable()
    {
        BakeStepManager.OnBakeFinished -= HandleBakeFinished;
    }

    private void HandleBakeFinished()
    {
        if (GameManager.IsFreeMode && cakeRoot != null)
            CreationShowcase.Carry(cakeRoot);
    }
}
