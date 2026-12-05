using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Construit (et peut reconstruire sans risque) :
//  1) le décor de la Boutique : murs prolongés jusqu'à un plafond, moulure, enseigne, extérieur derrière la porte ;
//  2) le mode Libre dans la scène Travail (FreeModeTravail) ;
//  3) la scène de fin du mode Libre "UI-Creation", à partir de l'écran de score (même fond, mêmes boutons).
// Menu Unity : Outils > Construire le mode Libre et le décor de la Boutique.
[InitializeOnLoad]
public static class LibreEtDecorBuilder
{
    const string BoutiquePath = "Assets/Scenes/Boutique.unity";
    const string TravailPath = "Assets/Scenes/Travail.unity";
    const string ScorePath = "Assets/Scenes/UI-Score.unity";
    const string CreationPath = "Assets/Scenes/UI-Creation.unity";
    const string MaterialFolder = "Assets/Materials/Decor";
    const string LogoPath = "Assets/Items/UI_accueil/logo.png";
    const string StarPath = "Assets/Items/UI_score/star_full.png";
    const string PendingFlag = "Library/LibreEtDecorBuilder.pending";

    static readonly Color Brown = new Color32(113, 89, 80, 255);
    static readonly Color Cream = new Color32(251, 219, 208, 255);

    static LibreEtDecorBuilder()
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

    [MenuItem("Outils/Construire le mode Libre et le décor de la Boutique")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("LibreEtDecorBuilder : quitte le mode Play d'abord.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        BuildBoutiqueDecor();
        BuildTravailFreeMode();
        BuildCreationScene();
        AddToBuildSettings(CreationPath);

        EditorSceneManager.OpenScene(TravailPath, OpenSceneMode.Single);
        Debug.Log("LibreEtDecorBuilder : décor de la Boutique, mode Libre et scène UI-Creation construits.");
    }

    // ======================= 1) DÉCOR DE LA BOUTIQUE =======================
    // La pièce n'avait qu'un mur du fond et deux murs latéraux de 6 m de haut : la caméra, placée plus haut,
    // voyait le ciel par défaut d'Unity au-dessus. On prolonge les murs (même matériau) jusqu'à un plafond.
    static void BuildBoutiqueDecor()
    {
        Scene scene = EditorSceneManager.OpenScene(BoutiquePath, OpenSceneMode.Single);

        GameObject old = FindRoot(scene, "Decor_Boutique");
        if (old != null) Object.DestroyImmediate(old);

        GameObject backWall = FindRoot(scene, "Cube");
        if (backWall == null) throw new System.Exception("Mur du fond (Cube) introuvable dans la Boutique");
        Material wall = backWall.GetComponent<Renderer>().sharedMaterial;
        Material trim = LoadOrCreateMaterial("Boutique_Moulure", Brown);
        Material outside = LoadOrCreateMaterial("Boutique_Exterieur", Cream);

        Transform root = new GameObject("Decor_Boutique").transform;

        // Dimensions de la pièce (murs existants : fond en z = -9, côtés en x = ±10, hauteur 6)
        const float wallTop = 6f, ceiling = 16f, backZ = -9f, sideX = 10f, frontZ = 13f;
        float upperHeight = ceiling - wallTop;
        float upperY = wallTop + upperHeight / 2f;
        float depth = frontZ - backZ;
        float centerZ = (frontZ + backZ) / 2f;

        Box(root, "Mur_Haut_Fond", new Vector3(0f, upperY, backZ), new Vector3(2f * sideX + 1f, upperHeight, 1f), wall);
        Box(root, "Mur_Haut_Gauche", new Vector3(-sideX, upperY, centerZ), new Vector3(1f, upperHeight, depth), wall);
        Box(root, "Mur_Haut_Droit", new Vector3(sideX, upperY, centerZ), new Vector3(1f, upperHeight, depth), wall);
        Box(root, "Plafond", new Vector3(0f, ceiling + 0.5f, centerZ), new Vector3(2f * sideX + 1f, 1f, depth), wall);

        // Moulure marron à la jonction (rappelle les couleurs de l'interface)
        const float trimHeight = 0.25f, trimDepth = 0.2f;
        Box(root, "Moulure_Fond", new Vector3(0f, wallTop, backZ + 0.5f + trimDepth / 2f), new Vector3(2f * sideX, trimHeight, trimDepth), trim);
        Box(root, "Moulure_Gauche", new Vector3(-sideX + 0.5f + trimDepth / 2f, wallTop, centerZ), new Vector3(trimDepth, trimHeight, depth), trim);
        Box(root, "Moulure_Droite", new Vector3(sideX - 0.5f - trimDepth / 2f, wallTop, centerZ), new Vector3(trimDepth, trimHeight, depth), trim);

        // Fond derrière la porte vitrée (au lieu du vide)
        Box(root, "Exterieur", new Vector3(0f, 5f, backZ - 4f), new Vector3(40f, 20f, 0.5f), outside);

        // Enseigne "Sculpt' Cake" au-dessus de la porte
        Sprite logo = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
        if (logo != null)
        {
            GameObject sign = new GameObject("Enseigne");
            sign.transform.SetParent(root, false);
            // Centrée sur la porte (centre de son modèle 3D, pas son point d'origine), entre la porte et le haut de l'écran
            GameObject door = FindRoot(scene, "EntranceDoor");
            float doorX = door != null ? RendererBounds(door).center.x : 0.47f;
            sign.transform.position = new Vector3(doorX, 7.6f, backZ + 0.55f);
            sign.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // tournée vers la salle (et la caméra)
            SpriteRenderer sr = sign.AddComponent<SpriteRenderer>();
            sr.sprite = logo;
            float width = logo.bounds.size.x;
            if (width > 0f) sign.transform.localScale = Vector3.one * (3.8f / width);
        }

        // Par sécurité : s'il reste un interstice, la caméra affiche la couleur des murs, pas le ciel
        Camera cam = scene.GetRootGameObjects().Select(g => g.GetComponentInChildren<Camera>(true)).FirstOrDefault(c => c != null);
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = wall.HasProperty("_BaseColor") ? wall.GetColor("_BaseColor") : Cream;
            EditorUtility.SetDirty(cam);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = material;
        go.isStatic = true;
    }

    static Material LoadOrCreateMaterial(string name, Color color)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Materials", "Decor");

        string path = MaterialFolder + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", 0.2f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ======================= 2) MODE LIBRE DANS TRAVAIL =======================
    static void BuildTravailFreeMode()
    {
        Scene scene = EditorSceneManager.OpenScene(TravailPath, OpenSceneMode.Single);

        GameObject manager = FindRoot(scene, "BakeStepManager");
        GameObject canvas = FindRoot(scene, "Canvas");
        GameObject plateau = FindRoot(scene, "Plateau");
        if (manager == null || canvas == null || plateau == null)
            throw new System.Exception("BakeStepManager, Canvas ou Plateau introuvable dans Travail");

        FreeModeTravail free = manager.GetComponent<FreeModeTravail>();
        if (free == null) free = manager.AddComponent<FreeModeTravail>();

        Transform thumbnail = canvas.transform.Find("HUD_Panel/RecipeThumbnail");
        Transform timerBar = canvas.transform.Find("HUD_Panel/TimerBarBackground");
        Transform recipePanel = canvas.transform.Find("RecipePanel");

        SerializedObject so = new SerializedObject(free);
        SerializedProperty disabled = so.FindProperty("disabledInFreeMode");
        disabled.ClearArray();
        if (thumbnail != null)
        {
            // On cache la miniature de la recette mais on garde son texte (étape en cours)
            AddToArray(disabled, thumbnail.GetComponent<Image>());
            AddToArray(disabled, thumbnail.GetComponent<Button>());
        }
        // Barre du chrono vide : on garde seulement son texte ("Mode Libre")
        if (timerBar != null) AddToArray(disabled, timerBar.GetComponent<Image>());
        SerializedProperty hidden = so.FindProperty("hiddenInFreeMode");
        hidden.ClearArray();
        if (recipePanel != null) AddToArray(hidden, recipePanel.gameObject);
        so.FindProperty("cakeRoot").objectReferenceValue = plateau;
        Transform chrono = canvas.transform.Find("HUD_Panel/TimerBarBackground/Chrono");
        Transform stepText = canvas.transform.Find("HUD_Panel/RecipeThumbnail/Text (TMP)");
        so.FindProperty("modeLabel").objectReferenceValue = chrono != null ? chrono.GetComponent<TextMeshProUGUI>() : null;
        so.FindProperty("alignWith").objectReferenceValue = stepText;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void AddToArray(SerializedProperty array, Object value)
    {
        if (value == null) return;
        array.InsertArrayElementAtIndex(array.arraySize);
        array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = value;
    }

    // ======================= 3) SCÈNE DE FIN DU MODE LIBRE =======================
    // Copie de l'écran de score (fond nappe, logo, boutons Replay / Quit avec leurs visuels),
    // dont on retire le panneau des notes pour laisser la place au gâteau et aux étoiles.
    static void BuildCreationScene()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(CreationPath) != null) AssetDatabase.DeleteAsset(CreationPath);
        if (!AssetDatabase.CopyAsset(ScorePath, CreationPath)) throw new System.Exception("Copie de UI-Score impossible");

        Scene scene = EditorSceneManager.OpenScene(CreationPath, OpenSceneMode.Single);

        GameObject scoreController = FindRoot(scene, "ScoreController");
        if (scoreController != null) Object.DestroyImmediate(scoreController);

        GameObject canvasGO = FindRoot(scene, "Canvas");
        GameObject camGO = FindRoot(scene, "Main Camera");
        GameObject lightGO = FindRoot(scene, "Directional Light");
        if (canvasGO == null || camGO == null) throw new System.Exception("Canvas ou caméra introuvable dans la copie de UI-Score");

        // Caméra légèrement au-dessus du gâteau, qui le regarde
        Camera cam = camGO.GetComponent<Camera>();
        cam.orthographic = false;
        cam.fieldOfView = 30f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 60f;
        camGO.transform.position = new Vector3(0f, 3f, -9f);
        camGO.transform.LookAt(new Vector3(0f, 0.3f, 0f));
        if (lightGO != null) lightGO.transform.rotation = Quaternion.Euler(45f, -30f, 0f);

        // Le Canvas passe devant la caméra (et plus par-dessus tout) : le gâteau 3D, plus proche, s'affiche devant le fond
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 20f;

        Transform root = canvasGO.transform.Find("Score_Root");
        if (root == null) throw new System.Exception("Score_Root introuvable");
        root.name = "Creation_Root";

        // On garde le style des textes de l'écran de score
        Transform panel = root.Find("Panel_Score");
        TextMeshProUGUI title = MoveText(panel, "Text_Resultat", root, "Text_Compliment", "Super stylé !", new Vector2(0f, 400f));
        TextMeshProUGUI subtitle = MoveText(panel, "Text_Commentaire", root, "Text_SousTitre", "Ta création est prête à être dégustée", new Vector2(0f, 310f));
        if (panel != null) Object.DestroyImmediate(panel.gameObject);

        // Couronne d'étoiles animées autour du gâteau, sur un calque au premier plan
        // (le gâteau 3D est dessiné devant le fond : des étoiles dans le même Canvas seraient cachées par le plateau)
        GameObject starsCanvasGO = new GameObject("Canvas_Etoiles", typeof(RectTransform));
        Canvas starsCanvas = starsCanvasGO.AddComponent<Canvas>();
        starsCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        starsCanvas.sortingOrder = 1;
        CanvasScaler scaler = starsCanvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;

        GameObject starsGO = new GameObject("Etoiles", typeof(RectTransform));
        RectTransform starsRect = (RectTransform)starsGO.transform;
        starsRect.SetParent(starsCanvasGO.transform, false);
        starsRect.anchorMin = starsRect.anchorMax = new Vector2(0.5f, 0.5f);
        starsRect.anchoredPosition = new Vector2(0f, -40f); // centre du gâteau à l'écran
        starsRect.sizeDelta = new Vector2(100f, 100f);
        StarSparkles sparkles = starsGO.AddComponent<StarSparkles>();
        SerializedObject sparkSO = new SerializedObject(sparkles);
        sparkSO.FindProperty("starSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(StarPath);
        sparkSO.FindProperty("radius").vector2Value = new Vector2(310f, 170f);
        sparkSO.ApplyModifiedPropertiesWithoutUndo();

        // Présentoir du gâteau (point visé par la caméra)
        GameObject showcase = new GameObject("Presentoir_Gateau");
        showcase.transform.position = new Vector3(0f, 0.3f, 0f);
        showcase.AddComponent<CreationShowcase>();

        // Contrôleur de l'écran + boutons
        GameObject controller = new GameObject("CreationController");
        CreationScreenUI ui = controller.AddComponent<CreationScreenUI>();
        SerializedObject uiSO = new SerializedObject(ui);
        uiSO.FindProperty("titleText").objectReferenceValue = title;
        uiSO.FindProperty("subtitleText").objectReferenceValue = subtitle;
        uiSO.ApplyModifiedPropertiesWithoutUndo();

        RewireButton(root.Find("Button_Replay"), ui.Replay);
        RewireButton(root.Find("Button_Quit"), ui.Quit);

        // Mise en page commune aux écrans d'interface (formats d'écran, fond, positions)
        MenuLayoutBuilder.LayoutCreation(canvasGO.transform);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static TextMeshProUGUI MoveText(Transform from, string name, Transform to, string newName, string text, Vector2 position)
    {
        Transform t = from != null ? from.Find(name) : null;
        if (t == null) return null;
        t.SetParent(to, false);
        t.name = newName;
        RectTransform rt = (RectTransform)t;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        TextMeshProUGUI tmp = t.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        return tmp;
    }

    static void RewireButton(Transform buttonTransform, UnityEngine.Events.UnityAction action)
    {
        Button button = buttonTransform != null ? buttonTransform.GetComponent<Button>() : null;
        if (button == null) return;
        button.onClick = new Button.ButtonClickedEvent();
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    // ======================= OUTILS =======================

    static Bounds RendererBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    static GameObject FindRoot(Scene scene, string name)
    {
        return scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
    }

    static void AddToBuildSettings(string path)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == path)) return;
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
