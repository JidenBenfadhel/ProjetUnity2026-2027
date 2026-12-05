using UnityEngine;
using UnityEngine.InputSystem;

// Page "Contributeurs" du menu principal : un panneau affiché par-dessus le menu
// (fond assombri), comme la recette en grand dans la scène Travail.
public class ContributorsPanelUI : MonoBehaviour
{
    [Tooltip("Panneau à afficher/cacher (fond noir + page des contributeurs)")]
    [SerializeField] private GameObject panel;

    private void Start()
    {
        Hide();
    }

    private void Update()
    {
        // Échap ferme la page
        if (panel != null && panel.activeSelf &&
            Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Hide();
        }
    }

    public void Show()
    {
        if (panel != null) panel.SetActive(true);
    }

    public void Hide()
    {
        if (panel != null) panel.SetActive(false);
    }
}
