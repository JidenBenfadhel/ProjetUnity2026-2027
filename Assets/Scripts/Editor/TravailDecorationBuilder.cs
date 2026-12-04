using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Étape Déco de la scène Travail :
// - crée une case d'inventaire compacte (Prefabs/DecoSlot.prefab),
// - ajoute l'inventaire des décorations (InventoryManager de l'équipe) avec ses onglets,
// - ajoute le ToppingPlacer (pose des décos sur le gâteau) et les boutons pour retirer des décos.
//
// Menu Unity : Outils > Construire la déco de Travail (peut être relancé).
[InitializeOnLoad]
public static class TravailDecorationBuilder
{
    const string TravailScenePath = "Assets/Scenes/Travail.unity";
    const string SpriteFolder = "Assets/Items/UI_score/";
    const string SlotPrefabPath = "Assets/Prefabs/DecoSlot.prefab";
    const string PendingFlag = "Library/TravailDecorationBuilder.pending";

    static readonly string[] DecorationAssets =
    {
        "Assets/Items/Fraise/Fraise.asset",
        "Assets/Items/Cherry/Cherry.asset",
        "Assets/Items/kiwi/kiwi.asset",
        "Assets/Items/RoseRed/RoseRed.asset",
        "Assets/Items/RoseRose/RoseRose.asset",
        "Assets/Items/Butterfly/Butterfly.asset",
    };

    // Onglets : nom + index attendu par InventoryManager.GenerateInventory (0 = tous, puis catégorie + 1)
    static readonly (string label, int index)[] Tabs =
    {
        ("Tous", 0), ("Fruits", 1 + (int)ItemCategory.Fruits), ("Fleurs", 1 + (int)ItemCategory.Fleurs), ("Papillons", 1 + (int)ItemCategory.Papillons),
    };

    static readonly Color Pink = new Color32(245, 143, 164, 255);
    static readonly Color Brown = new Color32(113, 89, 80, 255);

    static TMP_FontAsset font;

    static TravailDecorationBuilder()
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

    [MenuItem("Outils/Construire la déco de Travail")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("TravailDecorationBuilder : quitte le mode Play d'abord.");
            return;
        }

        Scene travail = SceneManager.GetSceneByPath(TravailScenePath);
        bool openedHere = false;
        if (!travail.IsValid() || !travail.isLoaded)
        {
            travail = EditorSceneManager.OpenScene(TravailScenePath, OpenSceneMode.Additive);
            openedHere = true;
        }

        bool ok = false;
        try
        {
            font = TMP_Settings.defaultFontAsset;
            if (font == null)
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

            GameObject slotPrefab = BuildSlotPrefab();
            BuildInto(travail, slotPrefab);
            EditorSceneManager.MarkSceneDirty(travail);
            EditorSceneManager.SaveScene(travail);
            ok = true;
            Debug.Log("TravailDecorationBuilder : étape Déco ajoutée à la scène Travail.");
        }
        catch (System.Exception e)
        {
            Debug.LogError("TravailDecorationBuilder : erreur -> " + e);
        }
        finally
        {
            if (openedHere && travail.IsValid()) EditorSceneManager.CloseScene(travail, true);
        }

        if (ok && openedHere)
        {
            bool anyDirty = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) anyDirty = true;
            if (!anyDirty)
                EditorSceneManager.OpenScene(TravailScenePath, OpenSceneMode.Single);
        }
    }

    // Case d'inventaire : fond crème + icône + bouton
    static GameObject BuildSlotPrefab()
    {
        Sprite panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "panel.png");

        GameObject root = new GameObject("DecoSlot", typeof(RectTransform));
        root.layer = 5;
        ((RectTransform)root.transform).sizeDelta = new Vector2(64, 64);
        Image bg = root.AddComponent<Image>();
        bg.sprite = panelSprite;
        bg.type = Image.Type.Sliced;
        bg.pixelsPerUnitMultiplier = 3f;

        Image icon = NewImage("Icon", root.transform, null, Color.white, Vector2.zero, Vector2.zero);
        RectTransform irt = icon.rectTransform;
        irt.anchorMin = Vector2.zero;
        irt.anchorMax = Vector2.one;
        irt.offsetMin = new Vector2(8, 8);
        irt.offsetMax = new Vector2(-8, -8);
        icon.preserveAspect = true;

        InventorySlotUI slot = root.AddComponent<InventorySlotUI>();
        slot.iconDisplay = icon;
        slot.background = bg;

        Button button = root.AddComponent<Button>();
        button.targetGraphic = bg;
        button.onClick = new Button.ButtonClickedEvent();
        UnityEventTools.AddPersistentListener(button.onClick, slot.OnSlotClicked);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, SlotPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static void BuildInto(Scene travail, GameObject slotPrefab)
    {
        Sprite panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "panel.png");

        // 1) ToppingPlacer
        foreach (GameObject go in travail.GetRootGameObjects())
            if (go.name == "ToppingPlacer") Object.DestroyImmediate(go);
        GameObject tpGO = new GameObject("ToppingPlacer");
        SceneManager.MoveGameObjectToScene(tpGO, travail);
        ToppingPlacer placer = tpGO.AddComponent<ToppingPlacer>();

        // 2) Panneau (à gauche)
        GameObject canvasGO = travail.GetRootGameObjects().FirstOrDefault(g => g.name == "Canvas");
        if (canvasGO == null) throw new System.Exception("Canvas introuvable dans Travail");
        Transform ct = canvasGO.transform;
        Transform old = ct.Find("Deco_Panel");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        Image panel = NewImage("Deco_Panel", ct, panelSprite, Color.white, Vector2.zero, new Vector2(236, 370));
        panel.type = Image.Type.Sliced;
        panel.pixelsPerUnitMultiplier = 2.4f;
        panel.raycastTarget = true;
        RectTransform prt = panel.rectTransform;
        prt.anchorMin = prt.anchorMax = new Vector2(0f, 0.5f);
        prt.pivot = new Vector2(0f, 0.5f);
        prt.anchoredPosition = new Vector2(16f, -20f);
        Transform recipePanel = ct.Find("RecipePanel");
        if (recipePanel != null) prt.SetSiblingIndex(recipePanel.GetSiblingIndex());

        NewText("Titre", prt, "Décorations", 22, Pink, new Vector2(0, 160), new Vector2(220, 30), FontStyles.Bold);

        // Grille des cases
        RectTransform grid = NewRect("Grille", prt, new Vector2(0, 30), new Vector2(220, 150));
        GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(64, 64);
        layout.spacing = new Vector2(8, 8);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 3;
        layout.childAlignment = TextAnchor.UpperCenter;

        // Inventaire de l'équipe
        InventoryManager inventory = panel.gameObject.AddComponent<InventoryManager>();
        inventory.allDecorations = DecorationAssets.Select(path => AssetDatabase.LoadAssetAtPath<DecorationItem>(path)).Where(d => d != null).ToList();
        inventory.inventorySlotPrefab = slotPrefab;
        inventory.inventoryPanel = grid;

        // Onglets
        float tabWidth = 52f;
        for (int i = 0; i < Tabs.Length; i++)
        {
            float x = (i - (Tabs.Length - 1) / 2f) * (tabWidth + 2f);
            Image tab = NewButton("Onglet_" + Tabs[i].label, prt, Tabs[i].label, new Vector2(x, 124), tabWidth, 28, panelSprite);
            Button b = tab.GetComponent<Button>();
            UnityEventTools.AddIntPersistentListener(b.onClick, inventory.GenerateInventory, Tabs[i].index);
        }

        // Retirer des décos
        Image removeLast = NewButton("Btn_RetirerDerniere", prt, "Retirer la dernière", new Vector2(-53, -78), 100, 36, panelSprite);
        UnityEventTools.AddPersistentListener(removeLast.GetComponent<Button>().onClick, placer.RemoveLast);
        Image removeAll = NewButton("Btn_ToutRetirer", prt, "Tout retirer", new Vector2(53, -78), 100, 36, panelSprite);
        UnityEventTools.AddPersistentListener(removeAll.GetComponent<Button>().onClick, placer.RemoveAll);

        Color help = Brown; help.a = 0.85f;
        NewText("Aide", prt, "Clique sur une déco, puis clique\nsur le gâteau à l'endroit voulu.\nTu peux en poser plusieurs.", 14, help, new Vector2(0, -135), new Vector2(214, 60), FontStyles.Normal);

        // 3) Lien avec les étapes
        BakeStepManager manager = travail.GetRootGameObjects()
            .Select(g => g.GetComponentInChildren<BakeStepManager>(true)).FirstOrDefault(m => m != null);
        if (manager == null) throw new System.Exception("BakeStepManager introuvable");
        manager.steps[2].objects = new GameObject[] { panel.gameObject };
        manager.steps[2].instruction = "Choisis une déco à gauche puis clique sur le gâteau pour la poser";
        EditorUtility.SetDirty(manager);
    }

    static Image NewButton(string name, Transform parent, string label, Vector2 pos, float width, float height, Sprite sprite)
    {
        Image img = NewImage(name, parent, sprite, Color.white, pos, new Vector2(width, height));
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 3.2f;
        img.raycastTarget = true;
        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick = new Button.ButtonClickedEvent();
        TextMeshProUGUI txt = NewText("Text", img.transform, label, 14, Brown, Vector2.zero, new Vector2(width - 6, height - 4), FontStyles.Bold);
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 9;
        txt.fontSizeMax = 14;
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
