using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Palette de couleurs de l'étape Glaçage (scène Travail).
// Un clic sur une pastille choisit la couleur du glaçage (FrostingManager.SetColor).
public class FrostingPaletteUI : MonoBehaviour
{
    [System.Serializable]
    public class Swatch
    {
        public string colorName;
        public Color color = Color.white;
        [Tooltip("Contour de la pastille (change de couleur quand elle est sélectionnée)")]
        public Image ring;
    }

    public FrostingManager frosting;
    [SerializeField] private Swatch[] swatches = new Swatch[0];

    [Tooltip("Texte qui affiche la couleur choisie")]
    [SerializeField] private TextMeshProUGUI selectedLabel;

    [SerializeField] private Color ringNormal = new Color32(113, 89, 80, 255);
    [SerializeField] private Color ringSelected = new Color32(245, 143, 164, 255);

    public int SelectedIndex { get; private set; }

    private void OnEnable()
    {
        Select(SelectedIndex);
    }

    // Appelée par les boutons des pastilles
    public void Select(int index)
    {
        if (swatches.Length == 0) return;
        SelectedIndex = Mathf.Clamp(index, 0, swatches.Length - 1);
        Swatch chosen = swatches[SelectedIndex];

        if (frosting != null) frosting.SetColor(chosen.color);

        for (int i = 0; i < swatches.Length; i++)
        {
            Image ring = swatches[i].ring;
            if (ring == null) continue;
            bool selected = i == SelectedIndex;
            ring.color = selected ? ringSelected : ringNormal;
            ring.rectTransform.localScale = Vector3.one * (selected ? 1.15f : 1f);
        }

        if (selectedLabel != null) selectedLabel.text = "Couleur : <b>" + chosen.colorName + "</b>";
    }
}
