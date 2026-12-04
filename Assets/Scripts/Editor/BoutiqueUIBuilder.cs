using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Ajoute à la scène Boutique la fenêtre de commande (fiche recette + bouton "Go to Bake"),
// dans le même style que les autres écrans. Nettoie aussi les scripts manquants
// et met à jour les Build Settings (ajoute Travail, retire les scènes qui n'existent plus).
//
// Menu Unity : Outils > Construire l'UI de la Boutique (peut être relancé).
[InitializeOnLoad]
public static class BoutiqueUIBuilder
{
    const string BoutiqueScenePath = "Assets/Scenes/Boutique.unity";
    const string MenuScenePath = "Assets/Scenes/UI-Menu-Principal.unity";
    const string TravailScenePath = "Assets/Scenes/Travail.unity";
    const string SpriteFolder = "Assets/Items/UI_score/";
    const string PendingFlag = "Library/BoutiqueUIBuilder.pending";

    static readonly Color Pink = new Color32(245, 143, 164, 255);

    static TMP_FontAsset font;

    static BoutiqueUIBuilder()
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

    [MenuItem("Outils/Construire l'UI de la Boutique")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("BoutiqueUIBuilder : quitte le mode Play d'abord.");
            return;
        }

        Scene boutique = GetOrOpen(BoutiqueScenePath, out bool boutiqueOpenedHere);
        Scene menu = GetOrOpen(MenuScenePath, out bool menuOpenedHere);
        bool ok = false;

        try
        {
            BuildInto(boutique, menu);
            EditorSceneManager.MarkSceneDirty(boutique);
            EditorSceneManager.SaveScene(boutique);
            FixBuildSettings();
            ok = true;
            Debug.Log("BoutiqueUIBuilder : fenêtre de commande ajoutée à la Boutique.");
        }
        catch (System.Exception e)
        {
            Debug.LogError("BoutiqueUIBuilder : erreur -> " + e);
        }
        finally
        {
            if (menuOpenedHere && menu.IsValid()) EditorSceneManager.CloseScene(menu, true);
            if (boutiqueOpenedHere && boutique.IsValid()) EditorSceneManager.CloseScene(boutique, true);
        }

        if (ok && boutiqueOpenedHere)
        {
            bool anyDirty = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) anyDirty = true;
            if (!anyDirty)
                EditorSceneManager.OpenScene(BoutiqueScenePath, OpenSceneMode.Single);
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

    static void BuildInto(Scene boutique, Scene menu)
    {
        font = TMP_Settings.defaultFontAsset;
        if (font == null)
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        Sprite btnBlank = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "btn_blank.png");
        Sprite panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "panel.png");

        // 1) Scripts manquants (ex : ancien GeniesNPCSpawner supprimé)
        int removed = 0;
        foreach (GameObject root in boutique.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        if (removed > 0) Debug.Log("BoutiqueUIBuilder : " + removed + " script(s) manquant(s) retiré(s) de la Boutique.");

        // 2) Nettoyage d'une construction précédente
        foreach (GameObject go in boutique.GetRootGameObjects())
            if (go.name == "Order_Canvas" || go.name == "Order_EventSystem" || go.name == "OrderController")
                Object.DestroyImmediate(go);

        // 3) EventSystem (copie de celui du menu, déjà réglé pour le nouvel Input System)
        bool hasEventSystem = boutique.GetRootGameObjects()
            .Any(g => g.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true) != null);
        if (!hasEventSystem)
        {
            GameObject menuEvents = menu.GetRootGameObjects().FirstOrDefault(g => g.name == "EventSystem");
            if (menuEvents != null)
            {
                GameObject es = Object.Instantiate(menuEvents);
                es.name = "Order_EventSystem";
                SceneManager.MoveGameObjectToScene(es, boutique);
            }
        }

        // 4) Canvas
        GameObject canvasGO = new GameObject("Order_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(canvasGO, boutique);
        canvasGO.layer = 5;
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f;

        // Fond assombri plein écran
        Image overlay = NewImage("Order_Panel", canvasGO.transform, null, new Color(0f, 0f, 0f, 0.55f), Vector2.zero, Vector2.zero);
        overlay.raycastTarget = true;
        RectTransform ort = overlay.rectTransform;
        ort.anchorMin = Vector2.zero;
        ort.anchorMax = Vector2.one;
        ort.offsetMin = Vector2.zero;
        ort.offsetMax = Vector2.zero;

        // Contenu (zoom à l'apparition)
        RectTransform content = NewRect("Content", ort, Vector2.zero, new Vector2(1920, 1080));

        // Cadre crème autour de la fiche
        Image frame = NewImage("Cadre", content, panelSprite, Color.white, new Vector2(0, 50), new Vector2(620, 860));
        frame.type = Image.Type.Sliced;

        Image recipe = NewImage("Recette", frame.transform, null, Color.white, Vector2.zero, new Vector2(576, 815));
        recipe.preserveAspect = true;

        // Bouton "Go to Bake" (même pilule que les autres boutons)
        RectTransform btn = NewRect("Button_GoToBake", content, new Vector2(0, -455), new Vector2(420, 130));
        Image btnImg = btn.gameObject.AddComponent<Image>();
        btnImg.sprite = btnBlank;
        btnImg.preserveAspect = false;
        btnImg.type = Image.Type.Simple;
        // la pilule occupe le centre de l'image 500x500 : on la recadre avec un enfant
        btnImg.color = new Color(1, 1, 1, 0); // zone cliquable invisible
        // (la pilule est un peu au-dessus du centre de l'image : on décale de 71 px vers le bas)
        Image pill = NewImage("Visual", btn, btnBlank, Color.white, new Vector2(0, -71), new Vector2(1130, 1130));
        Button button = btn.gameObject.AddComponent<Button>();
        button.targetGraphic = pill;
        TextMeshProUGUI label = NewText("Text", btn, "Go to Bake", 58, Pink, Vector2.zero, new Vector2(420, 130));
        label.transform.SetAsLastSibling();

        // 5) Contrôleur
        GameObject controllerGO = new GameObject("OrderController");
        SceneManager.MoveGameObjectToScene(controllerGO, boutique);
        BoutiqueOrderUI ui = controllerGO.AddComponent<BoutiqueOrderUI>();
        ui.orderPanel = overlay.gameObject;
        ui.recipeImage = recipe;
        ui.popContent = content;

        button.onClick = new Button.ButtonClickedEvent();
        UnityEventTools.AddPersistentListener(button.onClick, ui.GoToBake);

        overlay.gameObject.SetActive(false);
    }

    // Ajoute Travail aux Build Settings et retire les scènes qui n'existent plus
    static void FixBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => File.Exists(s.path)).ToList();
        if (!scenes.Any(s => s.path == TravailScenePath))
            scenes.Add(new EditorBuildSettingsScene(TravailScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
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

    static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box)
    {
        RectTransform rt = NewRect(name, parent, pos, box);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }
}
