using System.IO;
using UnityEditor;
using UnityEngine;

// Prépare l'audio du jeu :
// - réglages d'import (musiques lues en streaming et compressées, bruitages chargés en mémoire pour réagir sans délai) ;
// - prefab Resources/AudioManager (AudioManager + GameAudioEvents) avec tous les sons et la musique de chaque scène.
// Menu Unity : Outils > Construire l'audio. Peut être relancé sans risque.
[InitializeOnLoad]
public static class AudioBuilder
{
    const string MusicFolder = "Assets/Audio/Music/";
    const string SfxFolder = "Assets/Audio/SFX/";
    const string PrefabPath = "Assets/Resources/AudioManager.prefab";
    const string PendingFlag = "Library/AudioBuilder.pending";

    // id, fichier, volume, variation de hauteur
    static readonly (AudioManager.Sfx id, string file, float volume, float pitch)[] Sounds =
    {
        (AudioManager.Sfx.Click, "sfx_click", 0.6f, 0.05f),
        (AudioManager.Sfx.Step, "sfx_step", 0.7f, 0f),
        (AudioManager.Sfx.Cut, "sfx_cut", 0.8f, 0.08f),
        (AudioManager.Sfx.Delete, "sfx_delete", 0.7f, 0.06f),
        (AudioManager.Sfx.Shape, "sfx_shape", 0.7f, 0.03f),
        (AudioManager.Sfx.Frosting, "sfx_frosting", 0.9f, 0.06f),
        (AudioManager.Sfx.Pop, "sfx_pop", 0.8f, 0.12f),
        (AudioManager.Sfx.Unpop, "sfx_unpop", 0.6f, 0.08f),
        (AudioManager.Sfx.Select, "sfx_select", 0.5f, 0.04f),
        (AudioManager.Sfx.Bell, "sfx_bell", 0.8f, 0f),
        (AudioManager.Sfx.Win, "sfx_win", 0.9f, 0f),
        (AudioManager.Sfx.Lose, "sfx_lose", 0.8f, 0f),
        (AudioManager.Sfx.Sparkle, "sfx_sparkle", 0.6f, 0f),
    };

    // scène, musique
    static readonly (string scene, string music)[] SceneMusics =
    {
        ("UI-Menu-Principal", "music_salon_de_the"),
        ("Boutique", "music_salon_de_the"),
        ("UI-Score", "music_salon_de_the"),
        ("UI-Creation", "music_salon_de_the"),
        ("Travail", "music_atelier"),
    };

    static AudioBuilder()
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

    [MenuItem("Outils/Construire l'audio")]
    public static void Build()
    {
        foreach (var s in Sounds) ConfigureImport(SfxFolder + s.file + ".wav", AudioClipLoadType.DecompressOnLoad);
        foreach (var m in SceneMusics) ConfigureImport(MusicFolder + m.music + ".ogg", AudioClipLoadType.Streaming);

        GameObject go = new GameObject("AudioManager");
        AudioManager manager = go.AddComponent<AudioManager>();
        go.AddComponent<GameAudioEvents>();

        SerializedObject so = new SerializedObject(manager);
        SerializedProperty sounds = so.FindProperty("sounds");
        sounds.arraySize = Sounds.Length;
        for (int i = 0; i < Sounds.Length; i++)
        {
            SerializedProperty e = sounds.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("id").enumValueIndex = (int)Sounds[i].id;
            e.FindPropertyRelative("clip").objectReferenceValue = LoadClip(SfxFolder + Sounds[i].file + ".wav");
            e.FindPropertyRelative("volume").floatValue = Sounds[i].volume;
            e.FindPropertyRelative("pitchVariation").floatValue = Sounds[i].pitch;
        }

        SerializedProperty musics = so.FindProperty("sceneMusics");
        musics.arraySize = SceneMusics.Length;
        for (int i = 0; i < SceneMusics.Length; i++)
        {
            SerializedProperty e = musics.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("sceneName").stringValue = SceneMusics[i].scene;
            e.FindPropertyRelative("music").objectReferenceValue = LoadClip(MusicFolder + SceneMusics[i].music + ".ogg");
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        Debug.Log("AudioBuilder : prefab " + PrefabPath + " créé.");
    }

    static void ConfigureImport(string path, AudioClipLoadType loadType)
    {
        AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (importer == null) { Debug.LogWarning("AudioBuilder : son introuvable " + path); return; }

        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.loadType = loadType;
        settings.compressionFormat = loadType == AudioClipLoadType.Streaming ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
        settings.quality = 0.7f;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
    }

    static AudioClip LoadClip(string path)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) Debug.LogWarning("AudioBuilder : son introuvable " + path);
        return clip;
    }
}
