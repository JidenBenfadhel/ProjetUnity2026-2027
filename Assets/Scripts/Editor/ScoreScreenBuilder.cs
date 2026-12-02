using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Construit la scène UI-Score avec le même design que UI-Menu-Principal
// (même Canvas, même fond, mêmes boutons), puis ajoute les éléments du score.
//
// Menu Unity : Outils > Construire l'écran de score
// (on peut le relancer : l'ancien écran de score est supprimé puis reconstruit).
[InitializeOnLoad]
public static class ScoreScreenBuilder
{
    const string MenuScenePath = "Assets/Scenes/UI-Menu-Principal.unity";
    const string ScoreScenePath = "Assets/Scenes/UI-Score.unity";
    const string SpriteFolder = "Assets/Items/UI_score/";
    const string PendingFlag = "Library/ScoreScreenBuilder.pending";

    static readonly Color Pink = new Color32(245, 143, 164, 255);
    static readonly Color Brown = new Color32(113, 89, 80, 255);

    static TMP_FontAsset font;

    // Construction automatique une seule fois (fichier drapeau local, dans Library/, jamais versionné).
    static ScoreScreenBuilder()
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

    [MenuItem("Outils/Construire l'écran de score")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("ScoreScreenBuilder : quitte le mode Play avant de construire l'écran de score.");
            return;
        }

        Scene menu = GetOrOpen(MenuScenePath, out bool menuOpenedHere);
        Scene score = GetOrOpen(ScoreScenePath, out bool scoreOpenedHere);
        bool ok = false;

        try
        {
            BuildInto(menu, score);
            EditorSceneManager.MarkSceneDirty(score);
            EditorSceneManager.SaveScene(score);
            AddScoreSceneToBuildSettings();
            ok = true;
            Debug.Log("ScoreScreenBuilder : écran de score construit dans " + ScoreScenePath);
        }
        catch (System.Exception e)
        {
            Debug.LogError("ScoreScreenBuilder : erreur pendant la construction -> " + e);
        }
        finally
        {
            if (menuOpenedHere && menu.IsValid()) EditorSceneManager.CloseScene(menu, true);
            if (scoreOpenedHere && score.IsValid()) EditorSceneManager.CloseScene(score, true);
        }

        // Ouvre la scène de score pour la voir, seulement s'il n'y a rien de non sauvegardé.
        if (ok && scoreOpenedHere)
        {
            bool anyDirty = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) anyDirty = true;

            if (!anyDirty)
                EditorSceneManager.OpenScene(ScoreScenePath, OpenSceneMode.Single);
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

    static void BuildInto(Scene menu, Scene score)
    {
        font = TMP_Settings.defaultFontAsset;
        if (font == null)
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        Sprite btnBlank = LoadSprite("btn_blank.png", Vector4.zero);
        Sprite panelSprite = LoadSprite("panel.png", new Vector4(50, 50, 50, 50));
        Sprite rounded = LoadSprite("rounded.png", new Vector4(31, 31, 31, 31));
        Sprite starFull = LoadSprite("star_full.png", Vector4.zero);
        Sprite starEmpty = LoadSprite("star_empty.png", Vector4.zero);

        // 1) Nettoyage d'un éventuel ancien écran de score
        foreach (GameObject go in score.GetRootGameObjects())
        {
            if (go.name == "Canvas" || go.name == "EventSystem" || go.name == "ScoreController")
                Object.DestroyImmediate(go);
        }

        // 2) Copie du Canvas (fond + boutons) et de l'EventSystem du menu principal
        GameObject menuCanvas = FindRoot(menu, "Canvas");
        GameObject menuEvents = FindRoot(menu, "EventSystem");
        if (menuCanvas == null) throw new System.Exception("Canvas introuvable dans UI-Menu-Principal");

        GameObject canvas = Object.Instantiate(menuCanvas);
        canvas.name = "Canvas";
        SceneManager.MoveGameObjectToScene(canvas, score);

        if (menuEvents != null)
        {
            GameObject events = Object.Instantiate(menuEvents);
            events.name = "EventSystem";
            SceneManager.MoveGameObjectToScene(events, score);
        }

        Transform ct = canvas.transform;
        Transform mainPanel = ct.Find("MainMenu_Panel");
        Transform modePanel = ct.Find("ModeSelection_Panel");
        if (mainPanel == null) throw new System.Exception("MainMenu_Panel introuvable dans le Canvas du menu");

        Transform playBtn = mainPanel.Find("Button_Play");
        Transform quitBtn = mainPanel.Find("Button_Quit");
        Transform logo = mainPanel.Find("logo");

        // Conteneur de l'écran de score (plein écran, juste au-dessus du fond)
        RectTransform root = NewRect("Score_Root", ct, Vector2.zero, Vector2.zero);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        Transform background = ct.Find("Image_Background");
        root.SetSiblingIndex(background != null ? background.GetSiblingIndex() + 1 : 0);

        // Logo en haut à gauche (plus petit que sur le menu)
        if (logo != null)
        {
            logo.SetParent(root, false);
            RectTransform lrt = (RectTransform)logo;
            lrt.localScale = Vector3.one * 7f;
            lrt.anchoredPosition = new Vector2(-760f, 385f);
        }

        // 3) Panneau central
        Image panel = NewImage("Panel_Score", root, panelSprite, Color.white, new Vector2(0f, 20f), new Vector2(1040f, 740f));
        panel.type = Image.Type.Sliced;
        Transform p = panel.transform;

        TextMeshProUGUI result = NewText("Text_Resultat", p, "Gagné !", 100, Pink, new Vector2(0, 290), new Vector2(900, 120));

        Image[] stars = new Image[3];
        stars[0] = NewImage("Star_1", p, starFull, Color.white, new Vector2(-150, 170), new Vector2(120, 120));
        stars[1] = NewImage("Star_2", p, starFull, Color.white, new Vector2(0, 190), new Vector2(150, 150));
        stars[2] = NewImage("Star_3", p, starEmpty, Color.white, new Vector2(150, 170), new Vector2(120, 120));
        foreach (Image s in stars) s.preserveAspect = true;

        TextMeshProUGUI percent = NewText("Text_Pourcentage", p, "75 %", 110, Brown, new Vector2(0, 50), new Vector2(600, 130));
        Color subtle = Brown; subtle.a = 0.8f;
        NewText("Text_Ressemblance", p, "de ressemblance", 34, subtle, new Vector2(0, -20), new Vector2(600, 50), FontStyles.Normal);
        TextMeshProUGUI comment = NewText("Text_Commentaire", p, "Très bien joué !", 46, Pink, new Vector2(0, -95), new Vector2(940, 70), FontStyles.Bold | FontStyles.Italic);

        // Détail par critère
        string[] names = { "Forme", "Glaçage", "Décorations" };
        float[] demo = { 90, 60, 75 };
        float[] xs = { -320, 0, 320 };
        ScoreScreenUI.CriterionUI[] criteria = new ScoreScreenUI.CriterionUI[3];
        Color barBack = Brown; barBack.a = 0.2f;

        for (int i = 0; i < 3; i++)
        {
            RectTransform col = NewRect("Critere_" + names[i], p, new Vector2(xs[i], -215), new Vector2(280, 120));
            TextMeshProUGUI label = NewText("Label", col, names[i], 34, Brown, new Vector2(0, 38), new Vector2(280, 46));

            Image bar = NewImage("Barre_Fond", col, rounded, barBack, new Vector2(0, 0), new Vector2(240, 26));
            bar.type = Image.Type.Sliced;
            Image fill = NewImage("Barre_Remplissage", bar.transform, rounded, Pink, Vector2.zero, Vector2.zero);
            fill.type = Image.Type.Sliced;
            RectTransform frt = fill.rectTransform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(demo[i] / 100f, 1f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;

            TextMeshProUGUI value = NewText("Valeur", col, demo[i] + " %", 32, Brown, new Vector2(0, -40), new Vector2(280, 44), FontStyles.Normal);

            criteria[i] = new ScoreScreenUI.CriterionUI { label = label, barFill = frt, value = value };
        }

        TextMeshProUGUI time = NewText("Text_Temps", p, "Temps : 01:23 / 02:00", 40, Brown, new Vector2(0, -320), new Vector2(900, 56));

        // 4) Boutons (copies exactes des boutons du menu)
        Transform replayBtn = null;
        if (playBtn != null)
        {
            replayBtn = playBtn;
            replayBtn.name = "Button_Replay";
            replayBtn.SetParent(root, false);
            ((RectTransform)replayBtn).anchoredPosition = new Vector2(-260f, -445f);

            // Même bouton que "Play", mais avec un fond vierge + le texte "Rejouer"
            foreach (Image img in replayBtn.GetComponentsInChildren<Image>(true))
                img.sprite = btnBlank;

            TextMeshProUGUI label = NewText("Text", replayBtn, "Rejouer", 60, Pink, Vector2.zero, new Vector2(400, 130));
            label.transform.SetAsLastSibling();
        }

        if (quitBtn != null)
        {
            quitBtn.SetParent(root, false);
            ((RectTransform)quitBtn).anchoredPosition = new Vector2(260f, -445f);
        }

        // On enlève les panneaux du menu devenus inutiles
        Object.DestroyImmediate(mainPanel.gameObject);
        if (modePanel != null) Object.DestroyImmediate(modePanel.gameObject);

        // 5) Contrôleur
        GameObject controller = new GameObject("ScoreController");
        SceneManager.MoveGameObjectToScene(controller, score);
        ScoreScreenUI ui = controller.AddComponent<ScoreScreenUI>();
        ui.resultText = result;
        ui.percentText = percent;
        ui.commentText = comment;
        ui.timeText = time;
        ui.stars = stars;
        ui.starFull = starFull;
        ui.starEmpty = starEmpty;
        ui.criteria = criteria;

        if (replayBtn != null) Wire(replayBtn.GetComponent<Button>(), ui.Replay);
        if (quitBtn != null) Wire(quitBtn.GetComponent<Button>(), ui.Quit);

        ui.Refresh(); // affiche directement les valeurs de démo dans l'éditeur
    }

    static void Wire(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;
        button.onClick = new Button.ButtonClickedEvent();
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    static Sprite LoadSprite(string file, Vector4 border)
    {
        string path = SpriteFolder + file;
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            ti = AssetImporter.GetAtPath(path) as TextureImporter;
        }
        if (ti == null) throw new System.Exception("Image introuvable : " + path);

        if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single || ti.spriteBorder != border || !ti.alphaIsTransparency)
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
        go.layer = 5; // UI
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

    static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box, FontStyles style = FontStyles.Bold)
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

    static void AddScoreSceneToBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == ScoreScenePath)) return;
        scenes.Add(new EditorBuildSettingsScene(ScoreScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
