using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// Écran de pause (scène UI-Pause), chargé par-dessus le jeu par PauseManager.
public class PauseScreenUI : MonoBehaviour
{
    [Tooltip("EventSystem de la scène de pause (désactivé si le jeu en a déjà un)")]
    public GameObject ownEventSystem;

    [Tooltip("Scène chargée par le bouton Menu principal")]
    public string mainMenuSceneName = "UI-Menu-Principal";

    private void Awake()
    {
        // Deux EventSystem en même temps = avertissements et clics qui marchent mal.
        // L'EventSystem de la pause est désactivé dans la scène : on ne l'allume
        // que si le jeu en dessous n'en a pas déjà un.
        if (ownEventSystem == null) return;

        bool otherExists = false;
        foreach (EventSystem es in FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
        {
            if (es.gameObject.scene != gameObject.scene) { otherExists = true; break; }
        }
        ownEventSystem.SetActive(!otherExists);
    }

    private void Start()
    {
        // Sécurité : si la pause a été annulée pendant le chargement, on se referme.
        if (!PauseManager.IsPaused && SceneManager.sceneCount > 1)
            SceneManager.UnloadSceneAsync(gameObject.scene);
    }

    // ---- Boutons ----

    public void Resume()
    {
        PauseManager.Resume();
    }

    public void GoToMainMenu()
    {
        PauseManager.ResetPause();
        ScoreData.Clear();

        if (GameManager.Instance != null)
            GameManager.Instance.ChangeState(GameManager.GameState.Menu);

        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
