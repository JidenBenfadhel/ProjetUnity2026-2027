using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Remet en page les écrans d'interface (menu principal, score, pause, création) pour tous les formats d'écran,
// le 16:9 en priorité.
//
// Ces écrans avaient été placés dans une fenêtre de jeu étroite : le Canvas suivait la largeur de l'écran, le fond
// était étiré à la main et les images (exportées de Canva avec de grandes marges transparentes) agrandies jusqu'à x16.
// En 16:9, tout débordait. Ici :
//  - le Canvas garde toujours visible une zone de 1920 x 1080 (mode Expand) ;
//  - le fond couvre tout l'écran sans être déformé ;
//  - logo et boutons sont placés d'après la partie VISIBLE de leur image, et la zone cliquable = le bouton dessiné.
// Menu Unity : Outils > Remettre en page les écrans d'interface. Peut être relancé sans risque.
[InitializeOnLoad]
public static class MenuLayoutBuilder
{
    const string MenuPath = "Assets/Scenes/UI-Menu-Principal.unity";
    const string ScorePath = "Assets/Scenes/UI-Score.unity";
    const string PausePath = "Assets/Scenes/UI-Pause.unity";
    const string CreationPath = "Assets/Scenes/UI-Creation.unity";
    const string PendingFlag = "Library/MenuLayoutBuilder.pending";

    // Les images des boutons (play.png, libre.png...) : partie visible = 37 % x 12 % de l'image, 6,3 % au-dessus du centre
    const float ButtonVisibleWidth = 0.374f;
    const float ButtonVisibleOffsetY = 0.063f;
    // logo.png : partie visible = 58,6 % x 41,6 % de l'image, 1,7 % à gauche du centre
    const float LogoVisibleWidth = 0.586f;
    const float LogoVisibleOffsetX = -0.017f;
    // mode.png ("Choose your mode!") : 73,8 % x 31,2 %, 1 % sous le centre
    const float ModeVisibleWidth = 0.738f;
    const float ModeVisibleOffsetY = -0.01f;
    // pause.png (titre "Pause") : 39 % x 11,8 %, 8,3 % au-dessus du centre
    const float PauseTitleVisibleWidth = 0.3905f;
    const float PauseTitleVisibleOffsetY = 0.083f;

    const float ButtonWidth = 380f;   // largeur du bouton dessiné à l'écran
    const float ButtonHeight = 120f;

    static MenuLayoutBuilder()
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

    [MenuItem("Outils/Remettre en page les écrans d'interface")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("MenuLayoutBuilder : quitte le mode Play d'abord."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Layout(MenuPath, LayoutMenu);
        Layout(ScorePath, LayoutScore);
        Layout(PausePath, LayoutPause);
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(CreationPath) != null) Layout(CreationPath, LayoutCreation);

        EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
        Debug.Log("MenuLayoutBuilder : écrans d'interface remis en page.");
    }

    static void Layout(string path, System.Action<Transform> layout)
    {
        Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        GameObject canvasGO = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Canvas");
        if (canvasGO == null) { Debug.LogError("MenuLayoutBuilder : Canvas introuvable dans " + path); return; }
        layout(canvasGO.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ======================= MENU PRINCIPAL =======================
    static void LayoutMenu(Transform canvas)
    {
        SetupCanvas(canvas, CanvasScaler.ScreenMatchMode.Expand);

        Transform main = canvas.Find("MainMenu_Panel");
        if (main != null)
        {
            Stretch((RectTransform)main);
            PlaceLogo(main.Find("logo"), 235f, 640f);
            PlaceButton(main.Find("Button_Play"), 0f, -95f);
            PlaceButton(main.Find("Button_Contributors"), 0f, -230f);
            PlaceButton(main.Find("Button_Quit"), 0f, -365f);
        }

        Transform mode = canvas.Find("ModeSelection_Panel");
        if (mode != null)
        {
            Stretch((RectTransform)mode);
            PlaceLogo(mode.Find("logo"), 345f, 460f);
            PlaceImage(mode.Find("Choose_Mode"), new Vector2(0f, 60f), 540f, ModeVisibleWidth, new Vector2(0f, ModeVisibleOffsetY));
            PlaceButton(mode.Find("Button_ModeLibre"), 0f, -130f);
            PlaceButton(mode.Find("Button_ModeChallenge"), 0f, -260f);
            PlaceButton(mode.Find("Button_Back"), 0f, -390f);
        }

        Transform contributors = canvas.Find("Contributors_Panel");
        if (contributors != null)
        {
            Stretch((RectTransform)contributors);
            PlaceButton(contributors.Find("Button_Back"), 0f, -425f);
        }

        // Logo ESIEE : coin bas gauche de l'écran
        Transform esiee = canvas.Find("ESIEE_Logo");
        if (esiee != null)
        {
            RectTransform rt = (RectTransform)esiee;
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.localScale = Vector3.one;
            rt.sizeDelta = new Vector2(260f, 260f);
            rt.anchoredPosition = new Vector2(10f, -80f); // l'image a de grandes marges : le logo visible tombe près du coin
        }
    }

    // ======================= SCORE =======================
    static void LayoutScore(Transform canvas)
    {
        SetupCanvas(canvas, CanvasScaler.ScreenMatchMode.Expand);
        Transform root = canvas.Find("Score_Root");
        if (root == null) return;
        Stretch((RectTransform)root);

        PlaceLogo(root.Find("logo"), 460f, 220f);
        Transform panel = root.Find("Panel_Score");
        if (panel != null)
        {
            panel.localScale = Vector3.one * 0.85f; // le panneau des notes, un peu réduit pour laisser la place au logo et aux boutons
            ((RectTransform)panel).anchoredPosition = new Vector2(0f, 55f);
        }
        PlaceButton(root.Find("Button_Replay"), -230f, -390f);
        PlaceButton(root.Find("Button_Quit"), 230f, -390f);
    }

    // ======================= PAUSE =======================
    static void LayoutPause(Transform canvas)
    {
        SetupCanvas(canvas, CanvasScaler.ScreenMatchMode.Expand);
        Transform root = canvas.Find("Pause_Root");
        if (root == null) return;
        Stretch((RectTransform)root);

        PlaceLogo(root.Find("logo"), 455f, 180f);
        Transform panel = root.Find("Panel_Pause");
        if (panel != null)
        {
            RectTransform prt = (RectTransform)panel;
            prt.anchoredPosition = new Vector2(0f, -10f);
            prt.sizeDelta = new Vector2(760f, 500f);
            // Titre "Pause" posé au-dessus du panneau
            PlaceImage(ChildWithSprite(panel, "pause"), new Vector2(0f, 325f), 420f, PauseTitleVisibleWidth, new Vector2(0f, PauseTitleVisibleOffsetY));
        }
        PlaceButton(root.Find("Button_Resume"), 0f, 130f);
        PlaceButton(root.Find("Button_MainMenu"), 0f, 0f);
        PlaceButton(root.Find("Button_Quit"), 0f, -130f);
    }

    // ======================= CRÉATION (mode Libre) =======================
    // L'interface suit la hauteur de l'écran, comme la caméra qui filme le gâteau 3D :
    // le gâteau et la couronne d'étoiles restent ainsi alignés sur tous les formats.
    public static void LayoutCreation(Transform canvas)
    {
        SetupCanvas(canvas, CanvasScaler.ScreenMatchMode.MatchWidthOrHeight);
        Transform root = canvas.Find("Creation_Root");
        if (root == null) return;
        Stretch((RectTransform)root);

        PlaceLogo(root.Find("logo"), 460f, 220f);
        SetY(root.Find("Text_Compliment"), 300f);
        SetY(root.Find("Text_SousTitre"), 215f);
        PlaceButton(root.Find("Button_Replay"), -230f, -390f);
        PlaceButton(root.Find("Button_Quit"), 230f, -390f);
    }

    // ======================= OUTILS =======================

    // Canvas de référence 1920 x 1080 + fond qui couvre tout l'écran
    static void SetupCanvas(Transform canvas, CanvasScaler.ScreenMatchMode matchMode)
    {
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = matchMode;
        scaler.matchWidthOrHeight = 1f; // utilisé seulement en MatchWidthOrHeight : on suit la hauteur

        Transform background = canvas.Find("Image_Background");
        if (background == null) return;
        RectTransform rt = (RectTransform)background;
        Stretch(rt);
        Image img = background.GetComponent<Image>();
        img.preserveAspect = false;
        AspectRatioFitter fitter = background.GetComponent<AspectRatioFitter>();
        if (fitter == null) fitter = background.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        if (img.sprite != null) fitter.aspectRatio = img.sprite.rect.width / img.sprite.rect.height;
    }

    static void PlaceLogo(Transform logo, float centerY, float visibleWidth)
    {
        PlaceImage(logo, new Vector2(0f, centerY), visibleWidth, LogoVisibleWidth, new Vector2(LogoVisibleOffsetX, 0f));
    }

    // Enfant dont l'image utilise ce sprite (plus fiable que le nom de l'objet)
    static Transform ChildWithSprite(Transform parent, string spriteName)
    {
        foreach (Image img in parent.GetComponentsInChildren<Image>(true))
            if (img.transform != parent && img.sprite != null && img.sprite.name == spriteName) return img.transform;
        return null;
    }

    static void SetY(Transform t, float y)
    {
        if (t == null) return;
        RectTransform rt = (RectTransform)t;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, y);
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    // Place une image (carré de 100 agrandi) pour que sa partie visible fasse "visibleWidth" et soit centrée sur "visibleCenter"
    static void PlaceImage(Transform t, Vector2 visibleCenter, float visibleWidth, float visibleFraction, Vector2 visibleOffset)
    {
        if (t == null) return;
        RectTransform rt = (RectTransform)t;
        float side = visibleWidth / visibleFraction; // taille de l'image entière, marges comprises
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(100f, 100f);
        rt.localScale = Vector3.one * (side / 100f);
        rt.anchoredPosition = visibleCenter - visibleOffset * side;
    }

    // Bouton : la zone cliquable a la taille du bouton dessiné ; son image (avec marges) est recentrée dessus
    static void PlaceButton(Transform t, float centerX, float centerY)
    {
        if (t == null) return;
        RectTransform rt = (RectTransform)t;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localScale = Vector3.one;
        rt.sizeDelta = new Vector2(ButtonWidth, ButtonHeight);
        rt.anchoredPosition = new Vector2(centerX, centerY);

        Transform visual = t.Find("Visual_Image");
        if (visual != null)
            PlaceImage(visual, Vector2.zero, ButtonWidth, ButtonVisibleWidth, new Vector2(0f, ButtonVisibleOffsetY));
    }
}
