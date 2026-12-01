using UnityEngine;
using UnityEngine.UI;

public class ColorButton : MonoBehaviour
{
    public Color frostingColor = Color.white;

    private void Start()
    {
        // Récupère automatiquement la couleur du bouton UI si tu l'as teinté dans l'Inspector
        Image btnImage = GetComponent<Image>();
        if (btnImage != null)
        {
            frostingColor = btnImage.color;
        }

        GetComponent<Button>().onClick.AddListener(OnColorClicked);
    }

    private void OnColorClicked()
    {
        if (ToolManager.Instance != null)
        {
            ToolManager.Instance.SelectFrostingColor(frostingColor);
        }
    }
}