using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Construit la scène UI-Pause avec le même design que UI-Menu-Principal
// (même Canvas, même fond, mêmes boutons) et que l'écran de score.
//
// Menu Unity : Outils > Construire l'écran de pause
// (on peut le relancer : l'ancien écran de pause est supprimé puis reconstruit).
[InitializeOnLoad]
public static class PauseScreenBuilder
{
    const string MenuScenePath = "Assets/Scenes/UI-Menu-Principal.unity";
    const string PauseScenePath = "Assets/Scenes/UI-Pause.unity";
    const string SpriteFolder = "Assets/Items/UI_score/";
    const string PendingFlag = "Library/PauseScreenBuilder.pending";

    static readonly Color Pink = new Color32(245, 143, 164, 255);
    static readonly Color Brown = new Color32(113, 89, 80, 255);

    static TMP_FontAsset font;

    static PauseScreenBuilder()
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

    [MenuItem("Outils/Construire l'écran de pause")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("PauseScreenBuilder : quitte le mode Play avant de construire l'écran de pause.");
            return;
        }

        bool pauseOpenedHere;
        Scene pause;
        if (!File.Exists(PauseScenePath))
        {
            // La scène n'existe pas encore : on la crée (vide, sans caméra ni lumière,
            // car elle s'affiche par-dessus la scène de jeu).
            pause = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SaveScene(pause, PauseScenePath);
            pauseOpenedHere = true;
        }
        else
        {
            pause = GetOrOpen(PauseScenePath, out pauseOpenedHere);
        }

        Scene menu = GetOrOpen(MenuScenePath, out bool menuOpenedHere);
        bool ok = false;

        try
        {
            BuildInto(menu, pause);
            EditorSceneManager.MarkSceneDirty(pause);
            EditorSceneManager.SaveScene(pause, PauseScenePath);
            AddToBuildSettings(PauseScenePath);
            ok = true;
            Debug.Log("PauseScreenBuilder : écran de pause construit dans " + PauseScenePath);
        }
        catch (System.Exception e)
        {
            Debug.LogError("PauseScreenBuilder : erreur pendant la construction -> " + e);
        }
        finally
        {
            if (menuOpenedHere && menu.IsValid()) EditorSceneManager.CloseScene(menu, true);
            if (pauseOpenedHere && pause.IsValid()) EditorSceneManager.CloseScene(pause, true);
        }

        if (ok && pauseOpenedHere)
        {
            bool anyDirty = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) anyDirty = true;

            if (!anyDirty)
                EditorSceneManager.OpenScene(PauseScenePath, OpenSceneMode.Single);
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

    static void BuildInto(Scene menu, Scene pause)
    {
        font = TMP_Settings.defaultFontAsset;
        if (font == null)
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        Sprite btnBlank = LoadSprite("btn_blank.png", Vector4.zero);
        Sprite panelSprite = LoadSprite("panel.png", new Vector4(50, 50, 50, 50));

        // 1) Nettoyage
        foreach (GameObject go in pause.GetRootGameObjects())
        {
            if (go.name == "Canvas" || go.name == "EventSystem" || go.name == "PauseController")
                Object.DestroyImmediate(go);
        }

        // 2) Copie du Canvas et de l'EventSystem du menu principal
        GameObject menuCanvas = FindRoot(menu, "Canvas");
        GameObject menuEvents = FindRoot(menu, "EventSystem");
        if (menuCanvas == null) throw new System.Exception("Canvas introuvable dans UI-Menu-Principal");

        GameObject canvas = Object.Instantiate(menuCanvas);
        canvas.name = "Canvas";
        SceneManager.MoveGameObjectToScene(canvas, pause);

        // Toujours affiché au-dessus de l'interface du jeu
        Canvas c = canvas.GetComponent<Canvas>();
        if (c != null) c.sortingOrder = 100;

        GameObject events = null;
        if (menuEvents != null)
        {
            events = Object.Instantiate(menuEvents);
            events.name = "EventSystem";
            SceneManager.MoveGameObjectToScene(events, pause);
        }

        Transform ct = canvas.transform;
        Transform mainPanel = ct.Find("MainMenu_Panel");
        Transform modePanel = ct.Find("ModeSelection_Panel");
        if (mainPanel == null) throw new System.Exception("MainMenu_Panel introuvable dans le Canvas du menu");

        Transform playBtn = mainPanel.Find("Button_Play");
        Transform quitBtn = mainPanel.Find("Button_Quit");
        Transform logo = mainPanel.Find("logo");
        if (playBtn == null) throw new System.Exception("Button_Play introuvable");

        // Le fond bloque les clics vers le jeu en dessous
        Transform background = ct.Find("Image_Background");
        if (background != null)
        {
            Image bg = background.GetComponent<Image>();
            if (bg != null) bg.raycastTarget = true;
        }

        RectTransform root = NewRect("Pause_Root", ct, Vector2.zero, Vector2.zero);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        root.SetSiblingIndex(background != null ? background.GetSiblingIndex() + 1 : 0);

        if (logo != null)
        {
            logo.SetParent(root, false);
            RectTransform lrt = (RectTransform)logo;
            lrt.localScale = Vector3.one * 7f;
            lrt.anchoredPosition = new Vector2(-760f, 385f);
        }

        // 3) Panneau central
        Image panel = NewImage("Panel_Pause", root, panelSprite, Color.white, Vector2.zero, new Vector2(760f, 720f));
        panel.type = Image.Type.Sliced;
        NewText("Text_Titre", panel.transform, "Pause", 110, Pink, new Vector2(0, 265), new Vector2(700, 130));
        Color subtle = Brown; subtle.a = 0.8f;
        NewText("Text_Astuce", panel.transform, "Appuie sur Échap pour reprendre", 28, subtle, new Vector2(0, -315), new Vector2(700, 40), FontStyles.Normal);

        // 4) Boutons (copies des boutons du menu), empilés dans le panneau
        Transform menuBtn = Object.Instantiate(playBtn.gameObject).transform;

        Transform resumeBtn = playBtn;
        SetupBlankButton(resumeBtn, "Button_Resume", "Reprendre", 60, root, new Vector2(0, 105), btnBlank);
        SetupBlankButton(menuBtn, "Button_MainMenu", "Menu principal", 50, root, new Vector2(0, -55), btnBlank);

        if (quitBtn != null)
        {
            quitBtn.SetParent(root, false);
            ((RectTransform)quitBtn).anchoredPosition = new Vector2(0f, -215f);
        }

        Object.DestroyImmediate(mainPanel.gameObject);
        if (modePanel != null) Object.DestroyImmediate(modePanel.gameObject);

        // 5) Contrôleur
        GameObject controller = new GameObject("PauseController");
        SceneManager.MoveGameObjectToScene(controller, pause);
        PauseScreenUI ui = controller.AddComponent<PauseScreenUI>();
        ui.ownEventSystem = events;

        Wire(resumeBtn.GetComponent<Button>(), ui.Resume);
        Wire(menuBtn.GetComponent<Button>(), ui.GoToMainMenu);
        if (quitBtn != null) Wire(quitBtn.GetComponent<Button>(), ui.Quit);
    }

    static void SetupBlankButton(Transform btn, string name, string label, float size, Transform parent, Vector2 pos, Sprite blank)
    {
        btn.name = name;
        btn.SetParent(parent, false);
        ((RectTransform)btn).anchoredPosition = pos;

        foreach (Image img in btn.GetComponentsInChildren<Image>(true))
            img.sprite = blank;

        TextMeshProUGUI t = NewText("Text", btn, label, size, Pink, Vector2.zero, new Vector2(400, 130));
        t.transform.SetAsLastSibling();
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

    static void AddToBuildSettings(string path)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == path)) return;
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
