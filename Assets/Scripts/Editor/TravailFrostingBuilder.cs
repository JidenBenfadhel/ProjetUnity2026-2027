using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Étape Glaçage de la scène Travail :
// - ajoute le FrostingManager (glaçage de tout le gâteau en un clic),
// - ajoute la palette de couleurs à gauche, active seulement pendant l'étape Glaçage.
//
// Menu Unity : Outils > Construire le glaçage de Travail (peut être relancé).
[InitializeOnLoad]
public static class TravailFrostingBuilder
{
    const string TravailScenePath = "Assets/Scenes/Travail.unity";
    const string SpriteFolder = "Assets/Items/UI_score/";
    const string PendingFlag = "Library/TravailFrostingBuilder.pending";

    static readonly Color Pink = new Color32(245, 143, 164, 255);
    static readonly Color Brown = new Color32(113, 89, 80, 255);

    // Les couleurs de glaçage des recettes
    static readonly (string name, Color color)[] Colors =
    {
        ("Blanc crème",    new Color(0.98f, 0.95f, 0.88f)),
        ("Chocolat",       new Color(0.30f, 0.18f, 0.12f)),
        ("Jaune pâle",     new Color(0.98f, 0.92f, 0.62f)),
        ("Rose pastel",    new Color(0.96f, 0.80f, 0.82f)),
        ("Vert pistache",  new Color(0.70f, 0.82f, 0.55f)),
        ("Rose framboise", new Color(0.85f, 0.25f, 0.42f)),
    };

    static TMP_FontAsset font;

    static TravailFrostingBuilder()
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

    [MenuItem("Outils/Construire le glaçage de Travail")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("TravailFrostingBuilder : quitte le mode Play d'abord.");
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
            BuildInto(travail);
            EditorSceneManager.MarkSceneDirty(travail);
            EditorSceneManager.SaveScene(travail);
            ok = true;
            Debug.Log("TravailFrostingBuilder : étape Glaçage ajoutée à la scène Travail.");
        }
        catch (System.Exception e)
        {
            Debug.LogError("TravailFrostingBuilder : erreur -> " + e);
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

    static void BuildInto(Scene travail)
    {
        font = TMP_Settings.defaultFontAsset;
        if (font == null)
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        Sprite panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "panel.png");
        Sprite disc = LoadSprite(SpriteFolder + "disc.png");

        // 1) FrostingManager
        foreach (GameObject go in travail.GetRootGameObjects())
            if (go.name == "FrostingManager") Object.DestroyImmediate(go);
        GameObject fmGO = new GameObject("FrostingManager");
        SceneManager.MoveGameObjectToScene(fmGO, travail);
        FrostingManager frosting = fmGO.AddComponent<FrostingManager>();
        frosting.currentColor = Colors[0].color;

        // 2) Palette (à gauche)
        GameObject canvasGO = travail.GetRootGameObjects().FirstOrDefault(g => g.name == "Canvas");
        if (canvasGO == null) throw new System.Exception("Canvas introuvable dans Travail");
        Transform ct = canvasGO.transform;
        Transform old = ct.Find("Frosting_Panel");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        Image panel = NewImage("Frosting_Panel", ct, panelSprite, Color.white, Vector2.zero, new Vector2(236, 330));
        panel.type = Image.Type.Sliced;
        panel.pixelsPerUnitMultiplier = 2.4f;
        panel.raycastTarget = true;
        RectTransform prt = panel.rectTransform;
        prt.anchorMin = prt.anchorMax = new Vector2(0f, 0.5f);
        prt.pivot = new Vector2(0f, 0.5f);
        prt.anchoredPosition = new Vector2(16f, -20f);
        Transform recipePanel = ct.Find("RecipePanel");
        if (recipePanel != null) prt.SetSiblingIndex(recipePanel.GetSiblingIndex());

        FrostingPaletteUI palette = panel.gameObject.AddComponent<FrostingPaletteUI>();
        palette.frosting = frosting;
        palette.swatches = new FrostingPaletteUI.Swatch[Colors.Length];

        NewText("Titre", prt, "Glaçage", 22, Pink, new Vector2(0, 140), new Vector2(220, 30), FontStyles.Bold);

        float[] xs = { -70f, 0f, 70f };
        float[] ys = { 82f, -10f };
        for (int i = 0; i < Colors.Length; i++)
        {
            Vector2 pos = new Vector2(xs[i % 3], ys[i / 3]);

            Image ring = NewImage("Pastille_" + i, prt, disc, Brown, pos, new Vector2(58, 58));
            ring.raycastTarget = true;
            Image inner = NewImage("Couleur", ring.transform, disc, Colors[i].color, Vector2.zero, new Vector2(48, 48));
            Button b = ring.gameObject.AddComponent<Button>();
            b.targetGraphic = inner;
            b.onClick = new Button.ButtonClickedEvent();
            UnityEventTools.AddIntPersistentListener(b.onClick, palette.Select, i);

            Color labelColor = Brown; labelColor.a = 0.85f;
            TextMeshProUGUI label = NewText("Nom", prt, Colors[i].name, 12, labelColor, pos + new Vector2(0, -40), new Vector2(72, 20), FontStyles.Normal);
            label.enableAutoSizing = true;
            label.fontSizeMin = 9;
            label.fontSizeMax = 12;

            palette.swatches[i] = new FrostingPaletteUI.Swatch { colorName = Colors[i].name, color = Colors[i].color, ring = ring };
        }

        palette.selectedLabel = NewText("Choix", prt, "Couleur : <b>" + Colors[0].name + "</b>", 17, Brown, new Vector2(0, -90), new Vector2(220, 26), FontStyles.Normal);

        Color help = Brown; help.a = 0.85f;
        NewText("Aide", prt, "Clique sur le gâteau pour le glacer.\nTu peux changer de couleur\nautant que tu veux.", 14, help, new Vector2(0, -132), new Vector2(214, 56), FontStyles.Normal);

        // 3) Lien avec les étapes
        BakeStepManager manager = travail.GetRootGameObjects()
            .Select(g => g.GetComponentInChildren<BakeStepManager>(true)).FirstOrDefault(m => m != null);
        if (manager == null) throw new System.Exception("BakeStepManager introuvable");
        manager.steps[1].objects = new GameObject[] { panel.gameObject };
        manager.steps[1].instruction = "Choisis une couleur à gauche puis clique sur le gâteau pour le glacer";
        EditorUtility.SetDirty(manager);
    }

    static Sprite LoadSprite(string path)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) throw new System.Exception("Image introuvable : " + path);
        if (ti.textureType != TextureImporterType.Sprite)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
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
