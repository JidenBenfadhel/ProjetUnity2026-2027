using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Glaçage du gâteau (étape Glaçage de la scène Travail).
// - La couleur est choisie dans la palette (FrostingPaletteUI -> SetColor).
// - Un clic sur le gâteau le recouvre ENTIÈREMENT de glaçage (tous les morceaux tagués "Cake").
// - Pattern Observer : OnFrostingApplied prévient les autres scripts (ex : comparaison finale).
public class FrostingManager : MonoBehaviour
{
    public static FrostingManager Instance { get; private set; }

    // Prévient quand le gâteau vient d'être glacé (couleur appliquée)
    public static event System.Action<Color> OnFrostingApplied;

    [Header("Paramètres de glaçage")]
    [SerializeField] private Color currentColor = new Color(0.98f, 0.95f, 0.88f);

    [Tooltip("Brillance du glaçage (0 = mat, 1 = miroir)")]
    [Range(0f, 1f)] public float smoothness = 0.65f;

    // Couleur effectivement posée sur le gâteau (null tant qu'il n'est pas glacé)
    public Color? AppliedColor { get; private set; }

    private Camera mainCamera;
    private Material frostingMaterial;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (frostingMaterial != null) Destroy(frostingMaterial);
    }

    private void Start()
    {
        mainCamera = Camera.main;
    }

    public void SetColor(Color color)
    {
        currentColor = color;
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Gateau) return;

        // On s'arrête si l'outil actuel n'est pas le glaçage
        if (ToolManager.Instance != null && ToolManager.Instance.currentTool != ToolType.Glacage) return;

        // Pas de glaçage à travers l'interface (palette, boutons...)
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            ApplyFrosting();
        }
    }

    private void ApplyFrosting()
    {
        if (mainCamera == null) return;
        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = mainCamera.ScreenPointToRay(mousePos);

        // On ne vise que le gâteau (layer "Cake"), pour ne pas être bloqué par le décor
        int cakeMask = LayerMask.GetMask("Cake");
        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, cakeMask) && hit.collider.CompareTag("Cake"))
        {
            CoverWholeCake();
        }
    }

    // Recouvre tous les morceaux du gâteau avec la couleur choisie
    public void CoverWholeCake()
    {
        Material material = GetFrostingMaterial();
        material.SetColor("_BaseColor", currentColor);

        foreach (GameObject piece in GameObject.FindGameObjectsWithTag("Cake"))
        {
            MeshRenderer cakeRenderer = piece.GetComponent<MeshRenderer>();
            if (cakeRenderer != null) cakeRenderer.sharedMaterial = material;
        }

        AppliedColor = currentColor;
        OnFrostingApplied?.Invoke(currentColor);
        Debug.Log("Glaçage appliqué ! Nouvelle couleur : " + currentColor);
    }

    // Matière "glaçage" : URP Lit lisse et brillante, visible des deux côtés
    // (le shader du gâteau n'a pas de couleur réglable)
    private Material GetFrostingMaterial()
    {
        if (frostingMaterial != null) return frostingMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        frostingMaterial = new Material(shader) { name = "Glaçage" };
        frostingMaterial.SetFloat("_Smoothness", smoothness);
        frostingMaterial.SetFloat("_Cull", 0f); // les deux faces (certaines faces découpées sont à l'envers)
        return frostingMaterial;
    }
}
