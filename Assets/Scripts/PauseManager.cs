using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Gère la pause dans toutes les scènes de jeu.
// - Créé automatiquement au lancement du jeu (rien à placer dans les scènes).
// - Échap : ouvre la scène UI-Pause par-dessus le jeu et fige le temps (Time.timeScale = 0).
// - Échap à nouveau (ou bouton Reprendre) : ferme la pause.
// La pause est désactivée dans le menu principal et l'écran de score.
public class PauseManager : MonoBehaviour
{
    public const string PauseSceneName = "UI-Pause";

    // Scènes dans lesquelles on ne peut pas mettre pause
    private static readonly string[] scenesWithoutPause =
    {
        "UI-Menu-Principal",
        "UI-Score",
        PauseSceneName
    };

    public static bool IsPaused { get; private set; }

    private static PauseManager instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateInstance()
    {
        if (instance != null) return;

        GameObject go = new GameObject("PauseManager");
        instance = go.AddComponent<PauseManager>();
        DontDestroyOnLoad(go);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // Quand on change complètement de scène (menu, rejouer...), on enlève la pause.
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            ResetPause();
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        if (IsPaused)
            Resume();
        else if (CanPause())
            Pause();
    }

    private static bool CanPause()
    {
        string activeScene = SceneManager.GetActiveScene().name;
        foreach (string name in scenesWithoutPause)
        {
            if (name == activeScene) return false;
        }
        return true;
    }

    public static void Pause()
    {
        if (IsPaused) return;

        IsPaused = true;
        Time.timeScale = 0f;        // fige le chrono, les animations, la physique...
        AudioListener.pause = true; // coupe le son

        if (!SceneManager.GetSceneByName(PauseSceneName).isLoaded)
            SceneManager.LoadScene(PauseSceneName, LoadSceneMode.Additive);
    }

    public static void Resume()
    {
        if (!IsPaused) return;

        ResetPause();

        Scene pauseScene = SceneManager.GetSceneByName(PauseSceneName);
        if (pauseScene.isLoaded)
            SceneManager.UnloadSceneAsync(pauseScene);
    }

    // Remet le jeu en marche sans toucher aux scènes.
    public static void ResetPause()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
