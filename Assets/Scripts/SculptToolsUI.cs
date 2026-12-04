﻿using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

// Panneau d'outils de l'étape Sculptage (scène Travail).
//
// FORMES RAPIDES (un clic) : Rond, Creuser, Aplatir, Pente
// OUTILS LIBRES (système de découpe de l'équipe) :
//   - Forme libre : clics sur le dessus du gâteau, on referme sur le 1er point -> emporte-pièce
//                   (uniquement sur le gâteau de départ : c'est une limite du système de découpe)
//   - Trancher    : 2 points sur une même face -> coupe en ligne droite (marche tout le temps)
//   - Supprimer   : clic sur un morceau
// + Annuler (revient en arrière) et Recommencer (gâteau neuf)
//
// Pattern Observer : l'historique "Annuler" est mis à jour quand le système de découpe
// (UnifiedMeshSplitter.OnCutPerformed) ou la suppression (MeshDeleter.OnPieceDeleted) préviennent
// d'un changement, au lieu de vérifier le gâteau à chaque image.
public class SculptToolsUI : MonoBehaviour
{
    public enum Tool { None, Draw, Cut, Delete }
    public enum QuickShape { Round, Hollow, Flatten, Slope }

    [Header("Système de découpe")]
    public UnifiedMeshSplitter cake;
    public MeshSegmentDrawer drawer;
    public MeshDeleter deleter;

    [Header("Boutons des outils libres (pour montrer l'outil sélectionné)")]
    public Image drawButton;
    public Image cutButton;
    public Image deleteButton;

    [Header("Consigne affichée en haut de l'écran")]
    public TextMeshProUGUI instructionText;

    [Header("Couleurs")]
    public Color normalColor = Color.white;
    public Color selectedColor = new Color(1f, 0.72f, 0.8f, 1f);

    [Header("Annuler")]
    public int maxUndo = 30;

    public Tool CurrentTool { get; private set; } = Tool.None;

    const string MsgNone = "Choisis une forme rapide, ou un outil libre pour sculpter toi-même";
    const string MsgDraw = "Clique des points sur le dessus du gâteau, puis reclique sur le 1er point pour découper";
    const string MsgCut = "Clique 2 points sur une même face : le gâteau est tranché en ligne droite";
    const string MsgDelete = "Clique sur le morceau à enlever (il devient jaune)";

    // Formes rapides appliquées depuis le dernier "Recommencer" (pour pouvoir les refaire après "Creuser")
    private List<QuickShape> quickShapes = new List<QuickShape>();
    // Vrai dès qu'un outil libre a modifié le gâteau
    private bool freeEdited = false;

    private class Snapshot
    {
        public CakeSculptHelper.CakeState state;
        public List<QuickShape> quickShapes;
        public bool freeEdited;
    }
    private readonly List<Snapshot> history = new List<Snapshot>();
    private Snapshot last;
    private Coroutine messageRoutine;
    private bool applyingQuickShape = false; // une forme rapide = plusieurs découpes = 1 seule étape d'annulation

    private void OnEnable()
    {
        UnifiedMeshSplitter.OnCutPerformed += HandleCutPerformed;
        MeshDeleter.OnPieceDeleted += HandleCakeModified;
        SetTool(Tool.None);
        if (cake != null) last = TakeSnapshot();
    }

    private void OnDisable()
    {
        UnifiedMeshSplitter.OnCutPerformed -= HandleCutPerformed;
        MeshDeleter.OnPieceDeleted -= HandleCakeModified;

        // On quitte l'étape Sculptage : plus aucun outil actif, le gâteau est prêt pour la suite
        SetTool(Tool.None);
        if (cake != null) CakeSculptHelper.FinalizeCake(cake);
    }

    private void Update()
    {
        // Trancher : on peut couper N'IMPORTE QUEL morceau. Quand la souris survole un morceau
        // (et qu'aucun tracé n'est commencé), il devient le morceau "principal" découpable.
        if (cake != null && CurrentTool == Tool.Cut && drawer != null && drawer.PointCount == 0)
            MakeHoveredPieceCuttable();
    }

    // ---- Événements (pattern Observer) ----

    private void HandleCutPerformed(UnifiedMeshSplitter splitter)
    {
        if (splitter != cake) return;
        HandleCakeModified();
    }

    private void HandleCakeModified()
    {
        if (cake == null || applyingQuickShape) return;

        bool byFreeTool = CurrentTool != Tool.None;
        if (byFreeTool) freeEdited = true;
        RecordHistory();

        // Forme libre réussie : elle ne peut pas être refaite sur un gâteau déjà découpé
        if (CurrentTool == Tool.Draw)
        {
            SetTool(Tool.None);
            ShowMessage("Découpé ! Enlève le morceau en trop avec « Supprimer un morceau »");
        }
    }

    // Mémorise l'état précédent pour "Annuler", puis l'état actuel
    private void RecordHistory()
    {
        if (last != null)
        {
            history.Add(last);
            if (history.Count > maxUndo) history.RemoveAt(0);
        }
        last = TakeSnapshot();
    }

    private Snapshot TakeSnapshot(CakeSculptHelper.CakeState state = null)
    {
        return new Snapshot
        {
            state = state ?? CakeSculptHelper.Capture(cake),
            quickShapes = new List<QuickShape>(quickShapes),
            freeEdited = freeEdited
        };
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

    public void SelectDraw()
    {
        if (CurrentTool == Tool.Draw) { SetTool(Tool.None); return; }
        if (!CakeSculptHelper.IsUntouchedBox(cake))
        {
            ShowMessage("La forme libre se fait sur le gâteau de départ : clique sur Recommencer, ou utilise Trancher");
            return;
        }
        SetTool(Tool.Draw);
    }

    public void SelectCut() { SetTool(CurrentTool == Tool.Cut ? Tool.None : Tool.Cut); }
    public void SelectDelete() { SetTool(CurrentTool == Tool.Delete ? Tool.None : Tool.Delete); }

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
        Snapshot previous = history[history.Count - 1];
        history.RemoveAt(history.Count - 1);

        CakeSculptHelper.Restore(cake, previous.state);
        quickShapes = new List<QuickShape>(previous.quickShapes);
        freeEdited = previous.freeEdited;
        last = TakeSnapshot();
    }

    public void ResetCake()
    {
        SetTool(Tool.None);
        if (drawer != null) drawer.ResetChain();
        if (cake == null) return;
        CakeSculptHelper.ResetCake(cake);
        quickShapes.Clear();
        freeEdited = false;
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
        if (drawer != null) drawer.ResetChain();

        applyingQuickShape = true;
        bool changed = TryApplyQuickShape(shape);
        applyingQuickShape = false;
        if (changed) RecordHistory();
    }

    // Applique une forme rapide ; renvoie vrai si le gâteau a changé
    private bool TryApplyQuickShape(QuickShape shape)
    {
        if (shape != QuickShape.Hollow)
        {
            if (DoQuickShape(shape)) { quickShapes.Add(shape); return true; }
            ShowMessage("Impossible ici : essaie Annuler ou Recommencer");
            return false;
        }

        // CREUSER : le système de découpe ne sait creuser que le pavé de départ.
        // On repart donc d'un pavé neuf, on le creuse, puis on refait les formes rapides déjà faites.
        if (quickShapes.Contains(QuickShape.Hollow))
        {
            ShowMessage("Le gâteau est déjà creusé");
            return false;
        }
        if (freeEdited)
        {
            ShowMessage("Creuser doit se faire avant les outils libres : clique sur Recommencer");
            return false;
        }

        CakeSculptHelper.ResetCake(cake);
        bool hollowed = DoQuickShape(QuickShape.Hollow);
        foreach (QuickShape s in quickShapes) DoQuickShape(s);
        if (hollowed) quickShapes.Insert(0, QuickShape.Hollow);
        else ShowMessage("Impossible de creuser");
        return true;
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
