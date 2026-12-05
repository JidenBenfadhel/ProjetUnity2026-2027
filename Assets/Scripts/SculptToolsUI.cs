using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

// Panneau d'outils de l'étape Sculptage (scène Travail).
//
// 1) FORMES RAPIDES (un clic) : Rond, Creuser, Aplatir, Pente -> une base propre
// 2) OUTILS LIBRES pour personnaliser cette base (système de découpe de l'équipe) :
//   - Forme libre (emporte-pièce) : on clique un contour sur le dessus du gâteau et on le referme
//                                    sur le 1er point -> la forme dessinée est découpée sur toute la hauteur
//   - Trancher (couteau)           : 2 points sur une face -> coupe en ligne droite à travers tout le gâteau
//   Après une découpe, on clique sur le morceau à enlever (ou on choisit un outil pour tout garder).
//   - Supprimer : clic sur un morceau
// + Annuler (revient en arrière) et Recommencer (gâteau neuf)
//
// Pattern Observer : l'historique "Annuler" et l'enchaînement des outils réagissent aux événements
// du système de découpe (UnifiedMeshSplitter.OnCutPerformed) et de la suppression (MeshDeleter.OnPieceDeleted),
// au lieu de vérifier le gâteau à chaque image.
public class SculptToolsUI : MonoBehaviour
{
    public enum Tool { None, Draw, Cut, Delete }
    public enum QuickShape { Round, Hollow, Flatten, Slope }

    [Header("Système de découpe")]
    [SerializeField] private UnifiedMeshSplitter cake;
    [SerializeField] private MeshSegmentDrawer drawer;
    [SerializeField] private MeshDeleter deleter;

    [Header("Boutons des outils libres (pour montrer l'outil sélectionné)")]
    [SerializeField] private Image drawButton;
    [SerializeField] private Image cutButton;
    [SerializeField] private Image deleteButton;

    [Header("Consigne affichée en haut de l'écran")]
    [SerializeField] private TextMeshProUGUI instructionText;

    [Header("Couleurs")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = new Color(1f, 0.72f, 0.8f, 1f);

    [Header("Annuler")]
    [SerializeField] private int maxUndo = 30;

    public Tool CurrentTool { get; private set; } = Tool.None;

    // Pattern Observer : prévient (ex : les sons) d'une découpe faite par le joueur ou d'une forme rapide
    public static event System.Action OnFreeCut;
    public static event System.Action<QuickShape> OnQuickShapeApplied;

    const string MsgNone = "Choisis une forme rapide, puis personnalise-la avec les outils libres";
    const string MsgDraw = "Forme libre : clique des points sur le dessus, puis reclique sur le 1er point";
    const string MsgCut = "Trancher : clique 2 points sur une face, le gâteau est coupé en ligne droite";
    const string MsgDelete = "Clique sur le morceau à enlever (il devient jaune)";
    const string MsgPickPiece = "Coupé ! Clique sur le morceau à enlever, ou choisis un outil pour tout garder";

    private readonly List<CakeSculptHelper.CakeState> history = new List<CakeSculptHelper.CakeState>();
    private CakeSculptHelper.CakeState last;
    private Coroutine messageRoutine;
    private bool applyingQuickShape = false; // une forme rapide = plusieurs découpes = 1 seule étape d'annulation
    private Tool resumeTool = Tool.None;     // outil à reprendre après avoir enlevé le morceau découpé

    private void OnEnable()
    {
        UnifiedMeshSplitter.OnCutPerformed += HandleCutPerformed;
        MeshDeleter.OnPieceDeleted += HandlePieceDeleted;
        SetTool(Tool.None);
        if (cake != null) last = CakeSculptHelper.Capture(cake);
    }

    private void OnDisable()
    {
        UnifiedMeshSplitter.OnCutPerformed -= HandleCutPerformed;
        MeshDeleter.OnPieceDeleted -= HandlePieceDeleted;

        // On quitte l'étape Sculptage : plus aucun outil actif, le gâteau est prêt pour la suite
        SetTool(Tool.None);
        if (cake != null) CakeSculptHelper.FinalizeCake(cake);
    }

    private void Update()
    {
        // On peut découper N'IMPORTE QUEL morceau : quand la souris le survole (et qu'aucun tracé
        // n'est commencé), il devient le morceau "principal", le seul que le système sait découper.
        bool cuttingTool = CurrentTool == Tool.Draw || CurrentTool == Tool.Cut;
        if (cake != null && cuttingTool && drawer != null && drawer.PointCount == 0)
            MakeHoveredPieceCuttable();
    }

    // ---- Événements (pattern Observer) ----

    private void HandleCutPerformed(UnifiedMeshSplitter splitter)
    {
        if (splitter != cake || applyingQuickShape) return;
        RecordHistory();
        OnFreeCut?.Invoke();

        // Découpe faite avec un outil libre : le joueur choisit ensuite le morceau à enlever.
        // (attendre une image : le clic qui vient de fermer le tracé ne doit pas supprimer un morceau)
        if (CurrentTool == Tool.Draw || CurrentTool == Tool.Cut)
        {
            resumeTool = CurrentTool;
            StartCoroutine(SetToolNextFrame(Tool.Delete, MsgPickPiece));
        }
    }

    private void HandlePieceDeleted()
    {
        if (cake == null) return;
        RecordHistory();

        // Morceau enlevé après une découpe : on reprend l'outil d'avant pour continuer à sculpter
        if (resumeTool != Tool.None)
        {
            Tool tool = resumeTool;
            resumeTool = Tool.None;
            StartCoroutine(SetToolNextFrame(tool, null));
        }
    }

    private IEnumerator SetToolNextFrame(Tool tool, string message)
    {
        yield return null;
        SetTool(tool);
        if (message != null) ShowMessage(message);
    }

    // Mémorise l'état précédent pour "Annuler", puis l'état actuel
    private void RecordHistory()
    {
        if (last != null)
        {
            history.Add(last);
            if (history.Count > maxUndo) history.RemoveAt(0);
        }
        last = CakeSculptHelper.Capture(cake);
    }

    private void MakeHoveredPieceCuttable()
    {
        if (Mouse.current == null || Camera.main == null) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        int mask = 1 << cake.gameObject.layer;
        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, mask))
        {
            GameObject hitGO = hit.collider.gameObject;
            if (hitGO != cake.gameObject && UnifiedMeshSplitter.TrackedObjects.Contains(hitGO))
                CakeSculptHelper.SwapWithMain(cake, hitGO);
        }
    }

    // ======================= OUTILS LIBRES =======================

    public void SelectDraw() { SelectTool(Tool.Draw); }
    public void SelectCut() { SelectTool(Tool.Cut); }
    public void SelectDelete() { SelectTool(Tool.Delete); }

    // Un clic sur un bouton sélectionne toujours son outil (pas de bascule : l'outil peut déjà
    // avoir été repris automatiquement après une découpe, le joueur ne doit pas le désactiver sans le vouloir)
    private void SelectTool(Tool tool)
    {
        resumeTool = Tool.None;
        SetTool(tool);
    }

    public void SetTool(Tool tool)
    {
        CurrentTool = tool;

        if (deleter != null)
            deleter.SetDeleteMode(tool == Tool.Delete); // réactive aussi le dessin quand on quitte la suppression

        if (drawer != null)
        {
            drawer.disableAfterCut = false;
            if (tool == Tool.Draw) drawer.SetDrawingEnabled(true);
            else if (tool == Tool.Cut) drawer.SetSimpleCutEnabled(true);
            else drawer.SetDrawingEnabled(false);
        }

        if (drawButton != null) drawButton.color = tool == Tool.Draw ? selectedColor : normalColor;
        if (cutButton != null) cutButton.color = tool == Tool.Cut ? selectedColor : normalColor;
        if (deleteButton != null) deleteButton.color = tool == Tool.Delete ? selectedColor : normalColor;

        ShowInstruction();
    }

    // ======================= ANNULER / RECOMMENCER =======================

    public void Undo()
    {
        if (cake == null) return;
        if (drawer != null && drawer.PointCount > 0)
        {
            drawer.ResetChain(); // annule d'abord le tracé en cours
            return;
        }
        if (history.Count == 0)
        {
            ShowMessage("Rien à annuler");
            return;
        }
        CakeSculptHelper.CakeState previous = history[history.Count - 1];
        history.RemoveAt(history.Count - 1);
        CakeSculptHelper.Restore(cake, previous);
        last = CakeSculptHelper.Capture(cake);
    }

    public void ResetCake()
    {
        SetTool(Tool.None);
        resumeTool = Tool.None;
        if (drawer != null) drawer.ResetChain();
        if (cake == null) return;
        CakeSculptHelper.ResetCake(cake);
        RecordHistory();
    }

    // ======================= FORMES RAPIDES =======================

    public void ShapeRound() { ApplyQuickShape(QuickShape.Round); }
    public void ShapeHollow() { ApplyQuickShape(QuickShape.Hollow); }
    public void ShapeFlatten() { ApplyQuickShape(QuickShape.Flatten); }
    public void ShapeSlope() { ApplyQuickShape(QuickShape.Slope); }

    private void ApplyQuickShape(QuickShape shape)
    {
        if (cake == null) return;
        SetTool(Tool.None);
        resumeTool = Tool.None;
        if (drawer != null) drawer.ResetChain();

        applyingQuickShape = true;
        bool changed = DoQuickShape(shape);
        applyingQuickShape = false;

        if (changed)
        {
            RecordHistory();
            OnQuickShapeApplied?.Invoke(shape);
        }
        else ShowMessage("Impossible ici : essaie Annuler ou Recommencer");
    }

    private bool DoQuickShape(QuickShape shape)
    {
        Bounds b = CakeBounds();
        Transform t = cake.transform;

        switch (shape)
        {
            case QuickShape.Round:
                return CakeSculptHelper.RoundByPlanes(cake, CakeShapeSettings.RoundRadiusRatio);

            case QuickShape.Hollow:
                return CakeSculptHelper.CutCircleFromTop(cake, CakeShapeSettings.HollowRadiusRatio, keepInside: false);

            case QuickShape.Flatten:
            {
                Vector3 point = t.TransformPoint(new Vector3(b.center.x, b.min.y + b.size.y * CakeShapeSettings.FlattenHeightRatio, b.center.z));
                return CakeSculptHelper.CutByPlane(cake, point, t.up);
            }

            case QuickShape.Slope:
            {
                Vector3 point = t.TransformPoint(new Vector3(b.center.x, b.min.y + b.size.y * CakeShapeSettings.SlopeHeightRatio, b.center.z));
                Vector3 normal = t.TransformDirection(CakeShapeSettings.SlopeNormal);
                return CakeSculptHelper.CutByPlane(cake, point, normal);
            }
        }
        return false;
    }

    private Bounds CakeBounds()
    {
        Mesh m = CakeSculptHelper.GetMesh(cake.gameObject);
        return m != null ? m.bounds : new Bounds(Vector3.zero, Vector3.one);
    }

    // ======================= CONSIGNES =======================

    private void ShowInstruction()
    {
        if (instructionText == null || messageRoutine != null) return;
        switch (CurrentTool)
        {
            case Tool.Draw: instructionText.text = MsgDraw; break;
            case Tool.Cut: instructionText.text = MsgCut; break;
            case Tool.Delete: instructionText.text = MsgDelete; break;
            default: instructionText.text = MsgNone; break;
        }
    }

    private void ShowMessage(string message)
    {
        if (instructionText == null) return;
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(message));
    }

    private IEnumerator MessageRoutine(string message)
    {
        instructionText.text = message;
        yield return new WaitForSeconds(3f);
        messageRoutine = null;
        ShowInstruction();
    }
}
