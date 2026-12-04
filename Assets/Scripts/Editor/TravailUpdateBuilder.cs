using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Mise à jour de la scène Travail, SANS reconstruire ce qui existe déjà :
// - ajoute un bouton "Finish" séparé (copie du bouton Next Step, avec sa propre image),
// - retire l'ancienne section "Découpes rapides" du panneau de sculpture si elle est présente.
// Menu Unity : Outils > Mettre à jour Travail (bouton Finish). Peut être relancé sans risque.
[InitializeOnLoad]
public static class TravailUpdateBuilder
{
    const string TravailScenePath = "Assets/Scenes/Travail.unity";
    const string FinishSpritePath = "Assets/Items/UI_accueil/finish.png";
    const string PendingFlag = "Library/TravailUpdateBuilder.pending";

    // Décalages appliqués à l'époque de la section "Découpes rapides" (annulés ici)
    const float TopShift = 38f;
    const float BottomShift = -34f;
    const float ExtraHeight = 72f;
    static readonly string[] QuickCutObjects = { "Titre_Decoupes", "Btn_Part", "Btn_Biseau", "Btn_Etages" };

    static TravailUpdateBuilder()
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

    [MenuItem("Outils/Mettre à jour Travail (bouton Finish)")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("TravailUpdateBuilder : quitte le mode Play d'abord.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != TravailScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(TravailScenePath, OpenSceneMode.Single);
        }

        GameObject canvas = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Canvas");
        BakeStepManager manager = scene.GetRootGameObjects()
            .Select(g => g.GetComponentInChildren<BakeStepManager>(true)).FirstOrDefault(m => m != null);
        if (canvas == null || manager == null)
        {
            Debug.LogError("TravailUpdateBuilder : Canvas ou BakeStepManager introuvable dans Travail.");
            return;
        }

        AddFinishButton(canvas.transform, manager);
        RemoveQuickCuts(canvas.transform);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("TravailUpdateBuilder : bouton Finish en place, découpes rapides retirées.");
    }

    // ---- Bouton Finish ----
    static void AddFinishButton(Transform canvas, BakeStepManager manager)
    {
        Transform next = canvas.Find("Button_NextStep");
        if (next == null) { Debug.LogError("TravailUpdateBuilder : Button_NextStep introuvable."); return; }
        manager.nextButton = next.gameObject;

        Transform finish = canvas.Find("Button_Finish");
        if (finish == null)
        {
            finish = Object.Instantiate(next.gameObject, canvas).transform;
            finish.name = "Button_Finish";
            finish.SetSiblingIndex(next.GetSiblingIndex() + 1);

            Image visual = finish.Find("Visual") != null ? finish.Find("Visual").GetComponent<Image>() : null;
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(FinishSpritePath);
            if (visual != null && sprite != null) visual.sprite = sprite;

            Button button = finish.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            UnityEventTools.AddPersistentListener(button.onClick, manager.Finish);
        }
        finish.gameObject.SetActive(false); // affiché par BakeStepManager à la dernière étape
        manager.finishButton = finish.gameObject;
        EditorUtility.SetDirty(manager);
    }

    // ---- Retire la section "Découpes rapides" et remet le panneau comme avant ----
    static void RemoveQuickCuts(Transform canvas)
    {
        Transform panel = canvas.Find("Sculpt_Panel");
        if (panel == null || panel.Find("Btn_Part") == null) return; // rien à retirer

        RectTransform title = (RectTransform)panel.Find("Titre_Decoupes");
        float sectionY = title != null ? title.anchoredPosition.y : 0f;

        foreach (string name in QuickCutObjects)
        {
            Transform t = panel.Find(name);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        foreach (RectTransform child in panel)
            child.anchoredPosition -= Vector2.up * (child.anchoredPosition.y > sectionY ? TopShift : BottomShift);
        ((RectTransform)panel).sizeDelta -= new Vector2(0f, ExtraHeight);
    }
}
