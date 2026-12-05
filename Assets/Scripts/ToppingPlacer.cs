using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Pose des décorations sur le gâteau (étape Déco de la scène Travail).
// - On choisit une déco dans l'inventaire (ToolManager), puis chaque clic sur le gâteau la pose
//   exactement à cet endroit, orientée selon la surface.
// - Les décos sont attachées au morceau de gâteau touché : elles tournent avec le plateau.
// - Les décos posées sont mémorisées (pour la comparaison finale) et peuvent être retirées.
// - Pattern Observer : OnToppingsChanged prévient quand la liste des décos change.
public class ToppingPlacer : MonoBehaviour
{
    public static ToppingPlacer Instance { get; private set; }

    // Prévient quand une déco est posée ou retirée
    public static event System.Action OnToppingsChanged;

    [Header("Ajustements de placement")]
    [Tooltip("Petit décalage pour éviter que l'objet s'enfonce dans le gâteau")]
    [SerializeField] private float spawnOffset = 0.02f;

    [Tooltip("Taille des décos posées (plus grande dimension, en unités Unity)")]
    [SerializeField] private float toppingSize = 0.35f;

    private struct PlacedTopping
    {
        public GameObject prefab;   // modèle d'origine (pour la comparaison avec la recette)
        public GameObject instance; // objet posé sur le gâteau
    }

    private readonly List<PlacedTopping> placed = new List<PlacedTopping>();
    private Camera mainCamera;

    public int Count => placed.Count;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        mainCamera = Camera.main;
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Gateau) return;

        // On s'arrête si l'outil actuel n'est pas la décoration
        if (ToolManager.Instance != null && ToolManager.Instance.currentTool != ToolType.Decoration) return;

        // Pas de pose à travers l'interface (inventaire, boutons...)
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            PlaceTopping();
        }
    }

    private void PlaceTopping()
    {
        GameObject prefabToPlace = ToolManager.Instance != null ? ToolManager.Instance.currentDecorationPrefab : null;
        if (prefabToPlace == null || mainCamera == null) return;

        Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());

        // On ne vise que le gâteau (les décos déjà posées ne bloquent pas le clic)
        int cakeMask = LayerMask.GetMask("Cake");
        if (!Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, cakeMask) || !hit.collider.CompareTag("Cake"))
            return;

        Quaternion spawnRotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
        GameObject topping = Instantiate(prefabToPlace, hit.point, spawnRotation, hit.collider.transform);
        FitOnSurface(topping, hit.point, hit.normal);

        placed.Add(new PlacedTopping { prefab = prefabToPlace, instance = topping });
        OnToppingsChanged?.Invoke();
    }

    // Met la déco à la bonne taille et la pose juste sur la surface (quelle que soit l'échelle du modèle)
    private void FitOnSurface(GameObject topping, Vector3 point, Vector3 normal)
    {
        Renderer[] renderers = topping.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds bounds = GetBounds(renderers);
        float biggest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (biggest > 0f) topping.transform.localScale *= toppingSize / biggest;

        // On remonte la déco le long de la normale pour que son point le plus bas touche la surface
        bounds = GetBounds(renderers);
        float extentAlongNormal = Mathf.Abs(bounds.extents.x * normal.x) + Mathf.Abs(bounds.extents.y * normal.y) + Mathf.Abs(bounds.extents.z * normal.z);
        float lowest = Vector3.Dot(bounds.center - point, normal) - extentAlongNormal;
        topping.transform.position += normal * (spawnOffset - lowest);
    }

    private static Bounds GetBounds(Renderer[] renderers)
    {
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }

    // ---- Boutons ----

    public void RemoveLast()
    {
        if (placed.Count == 0) return;
        PlacedTopping last = placed[placed.Count - 1];
        placed.RemoveAt(placed.Count - 1);
        if (last.instance != null) Destroy(last.instance);
        OnToppingsChanged?.Invoke();
    }

    public void RemoveAll()
    {
        foreach (PlacedTopping p in placed)
            if (p.instance != null) Destroy(p.instance);
        placed.Clear();
        OnToppingsChanged?.Invoke();
    }

    // ---- Pour la comparaison avec la recette ----

    // Nombre de décos posées pour chaque modèle 3D
    public IReadOnlyDictionary<GameObject, int> CountByPrefab()
    {
        Dictionary<GameObject, int> counts = new Dictionary<GameObject, int>();
        foreach (PlacedTopping p in placed)
        {
            if (p.prefab == null || p.instance == null) continue;
            counts.TryGetValue(p.prefab, out int n);
            counts[p.prefab] = n + 1;
        }
        return counts;
    }
}
