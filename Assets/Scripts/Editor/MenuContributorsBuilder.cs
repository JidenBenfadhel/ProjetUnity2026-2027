using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Ajoute au menu principal (UI-Menu-Principal) :
// - le logo ESIEE en bas à gauche,
// - un bouton "Contributeurs" sous le bouton Play,
// - la page des contributeurs, affichée par-dessus le menu (fond assombri).
//
// Menu Unity : Outils > Ajouter les contributeurs au menu
// (on peut le relancer : les anciens éléments sont supprimés puis recréés).
[InitializeOnLoad]
public static class MenuContributorsBuilder
{
    const string MenuScenePath = "Assets/Scenes/UI-Menu-Principal.unity";
    const string EsieeLogoPath = "Assets/Items/UI_accueil/ESIEE-Paris-Logo.png";
    const string ScoreSprites = "Assets/Items/UI_score/";
    const string IconFolder = "Assets/Items/UI_contributeurs/";
    const string PendingFlag = "Library/MenuContributorsBuilder.pending";

    static readonly Color Pink = new Color32(245, 143, 164, 255);
    static readonly Color Brown = new Color32(113, 89, 80, 255);

    // Nom, rôle, icône
    static readonly string[,] Contributors =
    {
        { "Thaïs Castillo",   "Cheffe de projet, UX/UI et direction artistique", "icon_cheffe.png" },
        { "Jiden Ben Fadhel", "Client, boutique et monde 3D",                    "icon_boutique.png" },
        { "India Cabo",       "Gameplay de la pâtisserie et architecte du jeu",  "icon_gateau.png" },
        { "Lucas Crespy",     "Gameplay de la pâtisserie",                       "icon_cupcake.png" },
    };

    static TMP_FontAsset font;

    static MenuContributorsBuilder()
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

    [MenuItem("Outils/Ajouter les contributeurs au menu")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("MenuContributorsBuilder : quitte le mode Play d'abord.");
            return;
        }

        Scene menu = SceneManager.GetSceneByPath(MenuScenePath);
        bool openedHere = false;
        if (!menu.IsValid() || !menu.isLoaded)
        {
            menu = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Additive);
            openedHere = true;
        }

        bool ok = false;
        try
        {
            BuildInto(menu);
            EditorSceneManager.MarkSceneDirty(menu);
            EditorSceneManager.SaveScene(menu);
            ok = true;
            Debug.Log("MenuContributorsBuilder : logo ESIEE et page Contributeurs ajoutés au menu principal.");
        }
        catch (System.Exception e)
        {
            Debug.LogError("MenuContributorsBuilder : erreur -> " + e);
        }
        finally
        {
            if (openedHere && menu.IsValid()) EditorSceneManager.CloseScene(menu, true);
        }

        if (ok && openedHere)
        {
            bool anyDirty = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) anyDirty = true;
            if (!anyDirty)
                EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        }
    }

    static void BuildInto(Scene menu)
    {
        font = TMP_Settings.defaultFontAsset;
        if (font == null)
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        GameObject canvasGO = menu.GetRootGameObjects().FirstOrDefault(g => g.name == "Canvas");
        if (canvasGO == null) throw new System.Exception("Canvas introuvable dans UI-Menu-Principal");
        Transform ct = canvasGO.transform;

        Transform mainPanel = ct.Find("MainMenu_Panel");
        Transform modePanel = ct.Find("ModeSelection_Panel");
        if (mainPanel == null) throw new System.Exception("MainMenu_Panel introuvable");
        Transform playBtn = mainPanel.Find("Button_Play");
        if (playBtn == null) throw new System.Exception("Button_Play introuvable");
        Transform backTemplate = modePanel != null ? modePanel.Find("Button_Back") : null;

        // 1) Nettoyage (pour pouvoir relancer)
        DestroyIfExists(ct.Find("ESIEE_Logo"));
        DestroyIfExists(ct.Find("Contributors_Panel"));
        DestroyIfExists(mainPanel.Find("Button_Contributors"));
        foreach (GameObject go in menu.GetRootGameObjects())
            if (go.name == "ContributorsController") Object.DestroyImmediate(go);

        Sprite esiee = LoadSprite(EsieeLogoPath, Vector4.zero);
        Sprite btnBlank = LoadSprite(ScoreSprites + "btn_blank.png", Vector4.zero);
        Sprite panelSprite = LoadSprite(ScoreSprites + "panel.png", new Vector4(50, 50, 50, 50));

        // 2) Contrôleur
        GameObject controllerGO = new GameObject("ContributorsController");
        SceneManager.MoveGameObjectToScene(controllerGO, menu);
        ContributorsPanelUI controller = controllerGO.AddComponent<ContributorsPanelUI>();

        // 3) Logo ESIEE en bas à gauche
        Image logo = NewImage("ESIEE_Logo", ct, esiee, Color.white, Vector2.zero, new Vector2(300, 300));
        RectTransform lrt = logo.rectTransform;
        lrt.anchorMin = lrt.anchorMax = Vector2.zero;
        lrt.pivot = Vector2.zero;
        lrt.anchoredPosition = new Vector2(-25f, -80f); // l'image a des marges transparentes
        logo.preserveAspect = true;

        // 4) Bouton "Contributeurs" (copie du bouton Play), entre Play et Quit
        Transform contribBtn = Object.Instantiate(playBtn.gameObject, mainPanel).transform;
        contribBtn.name = "Button_Contributors";
        contribBtn.SetSiblingIndex(playBtn.GetSiblingIndex() + 1);
        RectTransform playRT = (RectTransform)playBtn;
        ((RectTransform)contribBtn).anchoredPosition = new Vector2(playRT.anchoredPosition.x, playRT.anchoredPosition.y - 152f);
        foreach (Image img in contribBtn.GetComponentsInChildren<Image>(true))
            img.sprite = btnBlank;
        TextMeshProUGUI btnText = NewText("Text", contribBtn, "Contributeurs", 46, Pink, Vector2.zero, new Vector2(400, 130), FontStyles.Bold);
        btnText.transform.SetAsLastSibling();
        Wire(contribBtn.GetComponent<Button>(), controller.Show);

        // 5) Page des contributeurs : fond noir + panneau
        Image overlay = NewImage("Contributors_Panel", ct, null, new Color(0f, 0f, 0f, 0.75f), Vector2.zero, Vector2.zero);
        overlay.raycastTarget = true; // bloque les clics vers le menu derrière
        RectTransform ort = overlay.rectTransform;
        ort.anchorMin = Vector2.zero;
        ort.anchorMax = Vector2.one;
        ort.offsetMin = Vector2.zero;
        ort.offsetMax = Vector2.zero;
        ort.SetAsLastSibling();

        Image page = NewImage("Panel_Contributeurs", ort, panelSprite, Color.white, new Vector2(0, 20), new Vector2(1100, 720));
        page.type = Image.Type.Sliced;
        page.raycastTarget = true;
        Transform p = page.transform;

        NewText("Text_Titre", p, "Contributeurs", 80, Pink, new Vector2(0, 285), new Vector2(1000, 100), FontStyles.Bold);

        float[] ys = { 165f, 45f, -75f, -195f };
        Color roleColor = Brown; roleColor.a = 0.85f;
        for (int i = 0; i < Contributors.GetLength(0); i++)
        {
            RectTransform row = NewRect("Contributeur_" + (i + 1), p, new Vector2(0, ys[i]), new Vector2(1000, 110));

            Sprite icon = LoadSprite(IconFolder + Contributors[i, 2], Vector4.zero);
            Image ic = NewImage("Icone", row, icon, Color.white, new Vector2(-430, 0), new Vector2(95, 95));
            ic.preserveAspect = true;

            TextMeshProUGUI name = NewText("Nom", row, Contributors[i, 0], 40, Brown, new Vector2(80, 20), new Vector2(840, 50), FontStyles.Bold);
            name.alignment = TextAlignmentOptions.Left;
            TextMeshProUGUI role = NewText("Role", row, Contributors[i, 1], 32, roleColor, new Vector2(80, -25), new Vector2(840, 44), FontStyles.Normal);
            role.alignment = TextAlignmentOptions.Left;
        }

        // Bouton retour (copie du bouton Back du choix de mode)
        if (backTemplate != null)
        {
            Transform back = Object.Instantiate(backTemplate.gameObject, ort).transform;
            back.name = "Button_Back";
            ((RectTransform)back).anchoredPosition = new Vector2(0f, -430f);
            Wire(back.GetComponent<Button>(), controller.Hide);
        }

        controller.panel = overlay.gameObject;
        overlay.gameObject.SetActive(false); // caché au départ
    }

    static void DestroyIfExists(Transform t)
    {
        if (t != null) Object.DestroyImmediate(t.gameObject);
    }

    static void Wire(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;
        button.onClick = new Button.ButtonClickedEvent();
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    static Sprite LoadSprite(string path, Vector4 border)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) throw new System.Exception("Image introuvable : " + path);

        if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single || ti.spriteBorder != border)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spriteBorder = border;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) throw new System.Exception("Sprite introuvable : " + path);
        return sprite;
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
