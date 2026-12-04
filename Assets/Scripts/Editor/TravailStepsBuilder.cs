using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Ajoute à la scène Travail la structure des étapes :
// - le gestionnaire d'étapes (BakeStepManager) et le ToolManager,
// - le bouton "Next Step / Finish" en bas à droite,
// - le bandeau de consigne en bas de l'écran,
// - l'affichage de l'étape dans le bandeau du haut.
//
// Menu Unity : Outils > Construire les étapes de Travail (peut être relancé).
[InitializeOnLoad]
public static class TravailStepsBuilder
{
    const string TravailScenePath = "Assets/Scenes/Travail.unity";
    const string SpriteFolder = "Assets/Items/UI_score/";
    const string PendingFlag = "Library/TravailStepsBuilder.pending";

    static readonly Color Pink = new Color32(245, 143, 164, 255);
    static readonly Color Brown = new Color32(113, 89, 80, 255);

    static TMP_FontAsset font;

    static TravailStepsBuilder()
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

    [MenuItem("Outils/Construire les étapes de Travail")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("TravailStepsBuilder : quitte le mode Play d'abord.");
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
            Debug.Log("TravailStepsBuilder : étapes ajoutées à la scène Travail.");
        }
        catch (System.Exception e)
        {
            Debug.LogError("TravailStepsBuilder : erreur -> " + e);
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

        Sprite btnBlank = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "btn_blank.png");
        Sprite panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "panel.png");

        GameObject canvasGO = travail.GetRootGameObjects().FirstOrDefault(g => g.name == "Canvas");
        if (canvasGO == null) throw new System.Exception("Canvas introuvable dans Travail");
        Transform ct = canvasGO.transform;

        // 1) Nettoyage d'une construction précédente
        DestroyIfExists(ct.Find("Step_Banner"));
        DestroyIfExists(ct.Find("Button_NextStep"));
        foreach (GameObject go in travail.GetRootGameObjects())
            if (go.name == "BakeStepManager") Object.DestroyImmediate(go);

        // 2) ToolManager (outil actif : sculptage, glaçage, déco)
        bool hasToolManager = travail.GetRootGameObjects().Any(g => g.GetComponentInChildren<ToolManager>(true) != null);
        if (!hasToolManager)
        {
            GameObject tm = new GameObject("ToolManager");
            SceneManager.MoveGameObjectToScene(tm, travail);
            tm.AddComponent<ToolManager>();
        }

        // 3) Gestionnaire d'étapes
        GameObject managerGO = new GameObject("BakeStepManager");
        SceneManager.MoveGameObjectToScene(managerGO, travail);
        BakeStepManager manager = managerGO.AddComponent<BakeStepManager>();

        // Position dans le Canvas : sous la recette en grand (RecipePanel) pour qu'elle passe devant
        Transform recipePanel = ct.Find("RecipePanel");
        int insertIndex = recipePanel != null ? recipePanel.GetSiblingIndex() : ct.childCount;

        // 4) Bandeau de consigne (juste sous le bandeau du haut)
        Image banner = NewImage("Step_Banner", ct, panelSprite, Color.white, Vector2.zero, new Vector2(620, 54));
        banner.type = Image.Type.Sliced;
        banner.pixelsPerUnitMultiplier = 2f;
        RectTransform brt = banner.rectTransform;
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 1f);
        brt.pivot = new Vector2(0.5f, 1f);
        brt.anchoredPosition = new Vector2(0f, -130f);
        brt.SetSiblingIndex(insertIndex++);
        TextMeshProUGUI instruction = NewText("Text", brt, "Sculpte la forme du gâteau", 24, Brown, Vector2.zero, new Vector2(590, 48), FontStyles.Bold);

        // 5) Bouton Next Step / Finish (bas à droite)
        RectTransform btn = NewRect("Button_NextStep", ct, Vector2.zero, new Vector2(380, 120));
        btn.anchorMin = btn.anchorMax = new Vector2(1f, 0f);
        btn.pivot = new Vector2(1f, 0f);
        btn.anchoredPosition = new Vector2(-30f, 18f);
        btn.SetSiblingIndex(insertIndex++);
        Image hit = btn.gameObject.AddComponent<Image>();
        hit.color = new Color(1, 1, 1, 0); // zone cliquable invisible
        // (la pilule est un peu au-dessus du centre de l'image : on décale vers le bas)
        Image pill = NewImage("Visual", btn, btnBlank, Color.white, new Vector2(0, -65), new Vector2(1030, 1030));
        Button button = btn.gameObject.AddComponent<Button>();
        button.targetGraphic = pill;
        TextMeshProUGUI label = NewText("Text", btn, "Next Step", 46, Pink, Vector2.zero, new Vector2(380, 120), FontStyles.Bold);
        button.onClick = new Button.ButtonClickedEvent();
        UnityEventTools.AddPersistentListener(button.onClick, manager.NextStep);

        // 6) Texte de l'étape dans le bandeau du haut (à la place de l'aide sous la barre)
        Transform hint = ct.Find("HUD_Panel/RecipeThumbnail/Text (TMP)");
        manager.stepText = hint != null ? hint.GetComponent<TextMeshProUGUI>() : null;
        manager.instructionText = instruction;
        manager.nextButton = btn.gameObject;
        if (manager.stepText != null) manager.stepText.text = "Étape 1/3 · Sculptage";
    }

    static void DestroyIfExists(Transform t)
    {
        if (t != null) Object.DestroyImmediate(t.gameObject);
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
