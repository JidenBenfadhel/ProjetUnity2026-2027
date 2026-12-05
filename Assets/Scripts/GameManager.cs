using UnityEngine;
using System;

public class GameManager : MonoBehaviour
{
    // Le Singleton : permet d'appeler GameManager.Instance depuis n'importe quel autre script
    public static GameManager Instance { get; private set; }

    // Définition des modes et des états
    public enum GameMode { Libre, Challenge }
    public enum GameState { Menu, Client, Gateau, Score }

    public GameMode CurrentMode { get; private set; }

    // Raccourci : vrai si le joueur est en mode Libre (création sans chrono ni recette)
    public static bool IsFreeMode => Instance != null && Instance.CurrentMode == GameMode.Libre;
    public GameState CurrentState { get; private set; }

    // Événements (Actions) pour prévenir automatiquement les autres scripts d'un changement
    public static event Action<GameState> OnGameStateChanged;
    public static event Action<GameMode> OnGameModeChanged;

    // Cree automatiquement au lancement du jeu s'il n'est dans aucune scene.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateInstance()
    {
        if (Instance != null) return;
        new GameObject("GameManager").AddComponent<GameManager>();
    }

    private void Awake()
    {
        // Configuration du Singleton
        if (Instance == null)
        {
            Instance = this;
            // Empêche la destruction du Game Manager lors du changement de scène
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(this); // seulement ce composant (pas les autres scripts du meme objet). Évite d'avoir des clones si on retourne au menu
        }
    }

    public void SetGameMode(GameMode newMode)
    {
        CurrentMode = newMode;
        OnGameModeChanged?.Invoke(newMode);
        Debug.Log($"Mode de jeu choisi : {CurrentMode}");
    }
    // Quitter le jeu (dans l'éditeur : arrête le mode Play). Utilisé par le menu, la pause et l'écran de score.
    public static void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void ChangeState(GameState newState)
    {
        CurrentState = newState;
        Debug.Log($"Nouvel état du jeu : {CurrentState}");

        // Diffuse l'information à tous les autres scripts abonnés
        OnGameStateChanged?.Invoke(newState);

        // Logique centralisée selon l'état
        switch (newState)
        {
            case GameState.Menu:
                break;

            case GameState.Client:
                break;

            case GameState.Gateau:
                break;

            case GameState.Score:
                break;
        }
    }
}