using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Lecteur de sons et de musiques du jeu (un seul pour toutes les scènes).
// - Musique : chaque scène peut avoir sa musique ; au changement de scène on passe de l'une à l'autre
//   par un fondu enchaîné (deux AudioSource). Une scène sans musique (ex : la pause) garde la musique en cours.
// - Bruitages : Play(Sfx) ; un même son ne peut pas être rejoué trop vite (évite les doublons).
// - Clic de l'interface : ajouté automatiquement à tous les boutons de chaque scène chargée.
// Créé automatiquement au lancement depuis Resources/AudioManager (comme RecipeSelector).
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public enum Sfx { Click, Step, Cut, Delete, Shape, Frosting, Pop, Unpop, Select, Bell, Win, Lose, Sparkle }

    [System.Serializable]
    private class SfxEntry
    {
        public Sfx id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("Variation aléatoire de la hauteur (0 = aucune) : un son répété paraît moins mécanique")]
        [Range(0f, 0.3f)] public float pitchVariation = 0.05f;
    }

    [System.Serializable]
    private class SceneMusic
    {
        public string sceneName;
        public AudioClip music;
    }

    [Header("Bruitages")]
    [SerializeField] private SfxEntry[] sounds = new SfxEntry[0];
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;
    [Tooltip("Délai minimal avant de rejouer le même son (secondes)")]
    [SerializeField] private float minRepeatDelay = 0.06f;

    [Header("Musiques")]
    [SerializeField] private SceneMusic[] sceneMusics = new SceneMusic[0];
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.45f;
    [SerializeField] private float crossfadeDuration = 1.2f;

    private readonly Dictionary<Sfx, SfxEntry> soundById = new Dictionary<Sfx, SfxEntry>();
    private readonly Dictionary<Sfx, float> lastPlayTime = new Dictionary<Sfx, float>();
    private AudioSource[] sfxSources; // petite réserve : plusieurs sons en même temps, chacun avec sa hauteur
    private int nextSfxSource;
    const int SfxSourceCount = 6;
    private AudioSource[] musicSources;
    private int activeMusic;
    private Coroutine crossfade;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateInstance()
    {
        if (Instance != null) return;
        AudioManager prefab = Resources.Load<AudioManager>("AudioManager");
        if (prefab != null) Instantiate(prefab).name = "AudioManager";
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        foreach (SfxEntry entry in sounds)
            if (entry != null && entry.clip != null) soundById[entry.id] = entry;

        sfxSources = new AudioSource[SfxSourceCount];
        for (int i = 0; i < SfxSourceCount; i++)
        {
            sfxSources[i] = gameObject.AddComponent<AudioSource>();
            sfxSources[i].playOnAwake = false;
        }

        musicSources = new AudioSource[2];
        for (int i = 0; i < musicSources.Length; i++)
        {
            musicSources[i] = gameObject.AddComponent<AudioSource>();
            musicSources[i].loop = true;
            musicSources[i].playOnAwake = false;
            musicSources[i].volume = 0f;
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AudioClip music = MusicFor(scene.name);
        if (music != null) PlayMusic(music);
        AddClickToButtons(scene);
    }

    // ======================= BRUITAGES =======================

    public void Play(Sfx id)
    {
        if (!soundById.TryGetValue(id, out SfxEntry entry)) return;

        float now = Time.unscaledTime;
        if (lastPlayTime.TryGetValue(id, out float last) && now - last < minRepeatDelay) return;
        lastPlayTime[id] = now;

        AudioSource source = sfxSources[nextSfxSource];
        nextSfxSource = (nextSfxSource + 1) % SfxSourceCount;
        source.pitch = 1f + Random.Range(-entry.pitchVariation, entry.pitchVariation);
        source.PlayOneShot(entry.clip, entry.volume * sfxVolume);
    }

    private void AddClickToButtons(Scene scene)
    {
        // Seulement les boutons de la scène qui vient d'arriver (une scène ajoutée, comme la pause, ne double pas les autres)
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
                button.onClick.AddListener(PlayClick);
    }

    private void PlayClick()
    {
        Play(Sfx.Click);
    }

    // ======================= MUSIQUE =======================

    private AudioClip MusicFor(string sceneName)
    {
        foreach (SceneMusic sm in sceneMusics)
            if (sm != null && sm.sceneName == sceneName) return sm.music;
        return null;
    }

    public void PlayMusic(AudioClip clip)
    {
        if (musicSources[activeMusic].clip == clip && musicSources[activeMusic].isPlaying) return; // déjà en cours

        if (crossfade != null) StopCoroutine(crossfade);
        crossfade = StartCoroutine(Crossfade(clip));
    }

    // Fondu enchaîné : la nouvelle musique monte pendant que l'ancienne descend (temps réel : marche aussi en pause)
    private IEnumerator Crossfade(AudioClip clip)
    {
        AudioSource from = musicSources[activeMusic];
        activeMusic = 1 - activeMusic;
        AudioSource to = musicSources[activeMusic];

        to.clip = clip;
        to.volume = 0f;
        to.Play();

        float startFrom = from.volume;
        for (float t = 0f; t < crossfadeDuration; t += Time.unscaledDeltaTime)
        {
            float k = t / crossfadeDuration;
            to.volume = k * musicVolume;
            from.volume = (1f - k) * startFrom;
            yield return null;
        }
        to.volume = musicVolume;
        from.volume = 0f;
        from.Stop();
        crossfade = null;
    }
}
