using UnityEngine;
using UnityEngine.UI;

// Bouton pause du HUD : ouvre l'écran de pause (comme la touche Échap).
[RequireComponent(typeof(Button))]
public class PauseButton : MonoBehaviour
{
    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(PauseManager.Pause);
    }
}
