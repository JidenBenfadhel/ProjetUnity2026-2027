using UnityEngine;
using UnityEngine.SceneManagement;

// Relie les événements du jeu aux bruitages (pattern Observer).
// Aucun script de jeu ne connaît l'audio : ils annoncent ce qui se passe (découpe, glaçage, client...)
// et ce composant choisit le son correspondant via AudioManager.
[RequireComponent(typeof(AudioManager))]
public class GameAudioEvents : MonoBehaviour
{
    private AudioManager audioManager;
    private int toppingCount; // pour savoir si une déco a été posée ou retirée

    private void Awake()
    {
        audioManager = GetComponent<AudioManager>();
    }

    private void OnEnable()
    {
        SculptToolsUI.OnFreeCut += HandleFreeCut;
        SculptToolsUI.OnQuickShapeApplied += HandleQuickShape;
        MeshDeleter.OnPieceDeleted += HandlePieceDeleted;
        FrostingManager.OnFrostingApplied += HandleFrosting;
        ToolManager.OnDecorationSelected += HandleDecorationSelected;
        ToppingPlacer.OnToppingsChanged += HandleToppingsChanged;
        BakeStepManager.OnStepChanged += HandleStepChanged;
        NPCManager.OnCustomerArrived += HandleCustomerArrived;
        ScoreScreenUI.OnResultShown += HandleResultShown;
        CreationScreenUI.OnCreationShown += HandleCreationShown;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SculptToolsUI.OnFreeCut -= HandleFreeCut;
        SculptToolsUI.OnQuickShapeApplied -= HandleQuickShape;
        MeshDeleter.OnPieceDeleted -= HandlePieceDeleted;
        FrostingManager.OnFrostingApplied -= HandleFrosting;
        ToolManager.OnDecorationSelected -= HandleDecorationSelected;
        ToppingPlacer.OnToppingsChanged -= HandleToppingsChanged;
        BakeStepManager.OnStepChanged -= HandleStepChanged;
        NPCManager.OnCustomerArrived -= HandleCustomerArrived;
        ScoreScreenUI.OnResultShown -= HandleResultShown;
        CreationScreenUI.OnCreationShown -= HandleCreationShown;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) toppingCount = 0;
    }

    private void HandleFreeCut() { audioManager.Play(AudioManager.Sfx.Cut); }
    private void HandleQuickShape(SculptToolsUI.QuickShape shape) { audioManager.Play(AudioManager.Sfx.Shape); }
    private void HandlePieceDeleted() { audioManager.Play(AudioManager.Sfx.Delete); }
    private void HandleFrosting(Color color) { audioManager.Play(AudioManager.Sfx.Frosting); }
    private void HandleCustomerArrived(NPCManager npc) { audioManager.Play(AudioManager.Sfx.Bell); }

    private void HandleDecorationSelected(GameObject prefab)
    {
        if (prefab != null) audioManager.Play(AudioManager.Sfx.Select);
    }

    private void HandleToppingsChanged()
    {
        int count = ToppingPlacer.Instance != null ? ToppingPlacer.Instance.Count : 0;
        audioManager.Play(count > toppingCount ? AudioManager.Sfx.Pop : AudioManager.Sfx.Unpop);
        toppingCount = count;
    }

    private void HandleStepChanged(BakeStepManager.BakeStep step)
    {
        if (step != BakeStepManager.BakeStep.Sculptage) // pas au chargement de la scène, seulement en avançant
            audioManager.Play(AudioManager.Sfx.Step);
    }

    private void HandleResultShown(bool won)
    {
        audioManager.Play(won ? AudioManager.Sfx.Win : AudioManager.Sfx.Lose);
    }

    private void HandleCreationShown()
    {
        audioManager.Play(AudioManager.Sfx.Win);
        audioManager.Play(AudioManager.Sfx.Sparkle);
    }
}
