using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Étape Sculptage de la scène Travail :
// - crée le "Plateau" (le cylindre + un script qui le fait tourner au clic molette),
// - pose dessus le gâteau à sculpter (système de découpe de l'équipe : BoxMeshGenerator,
//   UnifiedMeshSplitter, MeshSegmentDrawer, MeshDeleter),
// - ajoute le panneau d'outils à gauche, actif seulement pendant l'étape Sculptage.
//
// Menu Unity : Outils > Construire le sculptage de Travail (peut être relancé).
[InitializeOnLoad]
public static class TravailSculptBuilder
{
    const string TravailScenePath = "Assets/Scenes/Travail.unity";
    const string CuttingScenePath = "Assets/Scenes/CakeCutting.unity";
    const string SpriteFolder = "Assets/Items/UI_score/";
    const string PendingFlag = "Library/TravailSculptBuilder.pending";

    // Taille du gâteau de départ (pavé), en unités Unity
    static readonly Vector3 CakeSize = new Vector3(2.6f, 1.1f, 2.6f);

    static readonly Color Pink = new Color32(245, 143, 164, 255);
    static readonly Color Brown = new Color32(113, 89, 80, 255);

    static TMP_FontAsset font;

    static TravailSculptBuilder()
    {
        if (File.Exists(PendingFlag))
            EditorApplication.delayCall += TryAutoBuild;
    }

    static void TryAutoBuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += TryAutoBuild;
            return;
        }
        if (!File.Exists(PendingFlag)) return;
        File.Delete(PendingFlag);
        Build();
    }

    [MenuItem("Outils/Construire le sculptage de Travail")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("TravailSculptBuilder : quitte le mode Play d'abord.");
            return;
        }

        Scene travail = GetOrOpen(TravailScenePath, out bool travailOpenedHere);
        Scene cutting = GetOrOpen(CuttingScenePath, out bool cuttingOpenedHere);
        bool ok = false;

        try
        {
            BuildInto(travail, cutting);
            EditorSceneManager.MarkSceneDirty(travail);
            EditorSceneManager.SaveScene(travail);
            ok = true;
            Debug.Log("TravailSculptBuilder : étape Sculptage ajoutée à la scène Travail.");
        }
        catch (System.Exception e)
        {
            Debug.LogError("TravailSculptBuilder : erreur -> " + e);
        }
        finally
        {
            if (cuttingOpenedHere && cutting.IsValid()) EditorSceneManager.CloseScene(cutting, true);
            if (travailOpenedHere && travail.IsValid()) EditorSceneManager.CloseScene(travail, true);
        }

        if (ok && travailOpenedHere)
        {
            bool anyDirty = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) anyDirty = true;
            if (!anyDirty)
                EditorSceneManager.OpenScene(TravailScenePath, OpenSceneMode.Single);
        }
    }

    static Scene GetOrOpen(string path, out bool openedHere)
    {
        Scene s = SceneManager.GetSceneByPath(path);
        if (s.IsValid() && s.isLoaded)
        {
            openedHere = false;
            return s;
        }
        openedHere = true;
        return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
    }

    static GameObject FindRoot(Scene scene, string name)
    {
        return scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
    }

    static void BuildInto(Scene travail, Scene cutting)
    {
        font = TMP_Settings.defaultFontAsset;
        if (font == null)
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        Sprite panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "panel.png");

        int cakeLayer = LayerMask.NameToLayer("Cake");
        if (cakeLayer == -1) throw new System.Exception("Le layer 'Cake' n'existe pas");

        // ---------- 1) Plateau ----------
        GameObject plateau = FindRoot(travail, "Plateau");
        Transform cylinder = plateau != null ? plateau.transform.Find("Cylinder") : null;
        if (cylinder == null)
        {
            GameObject cylGO = FindRoot(travail, "Cylinder");
            if (cylGO == null) throw new System.Exception("Cylindre (plateau) introuvable dans Travail");
            cylinder = cylGO.transform;
        }
        if (plateau == null)
        {
            plateau = new GameObject("Plateau");
            SceneManager.MoveGameObjectToScene(plateau, travail);
            plateau.transform.position = cylinder.position;
            cylinder.SetParent(plateau.transform, true);
        }
        if (plateau.GetComponent<PlateRotator>() == null) plateau.AddComponent<PlateRotator>();

        // ---------- 2) Gâteau à sculpter ----------
        Transform oldCake = plateau.transform.Find("Cake");
        if (oldCake != null) Object.DestroyImmediate(oldCake.gameObject);

        GameObject cakeGO = new GameObject("Cake");
        cakeGO.transform.SetParent(plateau.transform, false);
        // posé sur le dessus du cylindre (le cylindre Unity fait 2 de haut à l'échelle 1)
        float topY = cylinder.position.y + cylinder.lossyScale.y;
        cakeGO.transform.position = new Vector3(cylinder.position.x, topY + CakeSize.y * 0.5f, cylinder.position.z);
        cakeGO.transform.localRotation = Quaternion.identity;
        cakeGO.layer = cakeLayer;
        cakeGO.tag = "Cake";

        cakeGO.AddComponent<MeshFilter>();
        MeshRenderer renderer = cakeGO.AddComponent<MeshRenderer>();
        cakeGO.AddComponent<MeshCollider>();

        // Même matériau que dans la scène de test de la découpe
        GameObject meshGenerator = FindRoot(cutting, "MeshGenerator");
        Material cakeMat = meshGenerator != null ? meshGenerator.GetComponent<MeshRenderer>()?.sharedMaterial : null;
        if (cakeMat != null) renderer.sharedMaterial = cakeMat;

        BoxMeshGenerator box = cakeGO.AddComponent<BoxMeshGenerator>();
        box.boxSize = CakeSize;
        box.GenerateBox();

        UnifiedMeshSplitter splitter = cakeGO.AddComponent<UnifiedMeshSplitter>();
        splitter.targetLayerName = "Cake";

        MeshSegmentDrawer drawer = cakeGO.AddComponent<MeshSegmentDrawer>();
        drawer.meshSplitter = splitter;
        drawer.targetLayer = 1 << cakeLayer;
        drawer.lineThickness = 0.03f;
        drawer.vertexSnapThreshold = 0.35f;
        drawer.edgeSnapThreshold = 0.08f;
        drawer.minSimpleCutLength = 0.05f;
        drawer.disableAfterCut = false;
        drawer.currentMode = MeshSegmentDrawer.CutDrawMode.None;

        // ---------- 3) Suppression des morceaux ----------
        GameObject old = FindRoot(travail, "SculptTools");
        if (old != null) Object.DestroyImmediate(old);
        GameObject toolsGO = new GameObject("SculptTools");
        SceneManager.MoveGameObjectToScene(toolsGO, travail);
        MeshDeleter deleter = toolsGO.AddComponent<MeshDeleter>();
        deleter.segmentDrawer = drawer;
        deleter.targetLayer = 1 << cakeLayer;

        // ---------- 4) Panneau d'outils (à gauche) ----------
        GameObject canvasGO = FindRoot(travail, "Canvas");
        if (canvasGO == null) throw new System.Exception("Canvas introuvable dans Travail");
        Transform ct = canvasGO.transform;
        Transform oldPanel = ct.Find("Sculpt_Panel");
        if (oldPanel != null) Object.DestroyImmediate(oldPanel.gameObject);

        Image panel = NewImage("Sculpt_Panel", ct, panelSprite, Color.white, Vector2.zero, new Vector2(236, 390));
        panel.type = Image.Type.Sliced;
        panel.pixelsPerUnitMultiplier = 2.4f;
        panel.raycastTarget = true; // pas de découpe à travers le panneau
        RectTransform prt = panel.rectTransform;
        prt.anchorMin = prt.anchorMax = new Vector2(0f, 0.5f);
        prt.pivot = new Vector2(0f, 0.5f);
        prt.anchoredPosition = new Vector2(16f, -20f);
        Transform recipePanel = ct.Find("RecipePanel");
        if (recipePanel != null) prt.SetSiblingIndex(recipePanel.GetSiblingIndex());

        SculptToolsUI tools = panel.gameObject.AddComponent<SculptToolsUI>();
        tools.cake = splitter;
        tools.drawer = drawer;
        tools.deleter = deleter;

        BakeStepManager stepManager = travail.GetRootGameObjects()
            .Select(g => g.GetComponentInChildren<BakeStepManager>(true)).FirstOrDefault(m => m != null);
        tools.instructionText = stepManager != null ? stepManager.instructionText : null;

        const float colL = -53f, colR = 53f, w2 = 100f, w1 = 206f, h = 38f;

        NewText("Titre_Formes", prt, "Formes rapides", 18, Pink, new Vector2(0, 172), new Vector2(220, 26), FontStyles.Bold);
        NewButton("Btn_Rond", prt, "Rond", new Vector2(colL, 138), w2, h, panelSprite, tools.ShapeRound);
        NewButton("Btn_Creuser", prt, "Creuser", new Vector2(colR, 138), w2, h, panelSprite, tools.ShapeHollow);
        NewButton("Btn_Aplatir", prt, "Aplatir", new Vector2(colL, 96), w2, h, panelSprite, tools.ShapeFlatten);
        NewButton("Btn_Pente", prt, "Pente", new Vector2(colR, 96), w2, h, panelSprite, tools.ShapeSlope);

        NewText("Titre_Outils", prt, "Outils libres", 18, Pink, new Vector2(0, 58), new Vector2(220, 26), FontStyles.Bold);
        tools.drawButton = NewButton("Btn_FormeLibre", prt, "Forme libre", new Vector2(colL, 24), w2, h, panelSprite, tools.SelectDraw);
        tools.cutButton = NewButton("Btn_Trancher", prt, "Trancher", new Vector2(colR, 24), w2, h, panelSprite, tools.SelectCut);
        tools.deleteButton = NewButton("Btn_Supprimer", prt, "Supprimer un morceau", new Vector2(0, -18), w1, h, panelSprite, tools.SelectDelete);

        NewButton("Btn_Annuler", prt, "Annuler", new Vector2(colL, -70), w2, h, panelSprite, tools.Undo);
        NewButton("Btn_Recommencer", prt, "Recommencer", new Vector2(colR, -70), w2, h, panelSprite, tools.ResetCake);

        Color help = Brown; help.a = 0.85f;
        NewText("Aide", prt,
            "<b>Clic molette</b> : tourner le plateau\n<b>Molette</b> : zoomer\n<b>Clic droit</b> : effacer le tracé",
            14, help, new Vector2(0, -135), new Vector2(214, 70), FontStyles.Normal);

        // ---------- 5) Lien avec les étapes ----------
        BakeStepManager manager = travail.GetRootGameObjects()
            .Select(g => g.GetComponentInChildren<BakeStepManager>(true)).FirstOrDefault(m => m != null);
        if (manager == null) throw new System.Exception("BakeStepManager introuvable : lance d'abord 'Construire les étapes de Travail'");
        manager.steps[0].objects = new GameObject[] { panel.gameObject };
        manager.steps[0].instruction = "Choisis une forme rapide, ou un outil libre pour sculpter toi-même";
        EditorUtility.SetDirty(manager);
    }

    static Image NewButton(string name, Transform parent, string label, Vector2 pos, float width, float height, Sprite sprite, UnityEngine.Events.UnityAction action)
    {
        Image img = NewImage(name, parent, sprite, Color.white, pos, new Vector2(width, height));
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 3.2f;
        img.raycastTarget = true;
        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        ColorBlock cb = b.colors;
        cb.highlightedColor = new Color(0.95f, 0.95f, 0.95f);
        b.colors = cb;
        TextMeshProUGUI txt = NewText("Text", img.transform, label, 15, Brown, Vector2.zero, new Vector2(width - 8, height - 4), FontStyles.Bold);
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 10;
        txt.fontSizeMax = 15;
        b.onClick = new Button.ButtonClickedEvent();
        UnityEventTools.AddPersistentListener(b.onClick, action);
        return img;
    }

    static RectTransform NewRect(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static Image NewImage(string name, Transform parent, Sprite sprite, Color color, Vector2 pos, Vector2 size)
    {
        RectTransform rt = NewRect(name, parent, pos, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box, FontStyles style)
    {
        RectTransform rt = NewRect(name, parent, pos, box);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }
}
