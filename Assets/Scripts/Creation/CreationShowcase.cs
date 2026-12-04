using System.Collections.Generic;
using UnityEngine;

// Présentoir de la scène de fin du mode Libre : le gâteau créé par le joueur, posé au centre et qui tourne.
//
// Le gâteau vient de la scène Travail : Carry() le garde en vie pendant le changement de scène
// (DontDestroyOnLoad). Ici, on coupe ses scripts de jeu (découpe, rotation à la souris...),
// on le centre et on l'adapte à la taille voulue, puis il tourne lentement sur lui-même.
public class CreationShowcase : MonoBehaviour
{
    // Gâteau transporté depuis la scène Travail (null s'il n'y en a pas)
    public static GameObject CarriedCake { get; private set; }

    // Copies des matériaux du gâteau : les originaux créés pendant le jeu (ex : le glaçage)
    // sont détruits avec la scène Travail, le gâteau doit donc avoir les siens.
    private static readonly List<Material> ownedMaterials = new List<Material>();

    [Tooltip("Largeur du gâteau à l'écran, en unités Unity")]
    [SerializeField] private float targetWidth = 1.8f;

    [Tooltip("Vitesse de rotation, en degrés par seconde")]
    [SerializeField] private float spinSpeed = 20f;

    // Appelé par la scène Travail juste avant de la quitter
    public static void Carry(GameObject cakeRoot)
    {
        if (cakeRoot == null) return;
        cakeRoot.transform.SetParent(null);
        DontDestroyOnLoad(cakeRoot);
        CarriedCake = cakeRoot;

        foreach (Renderer r in cakeRoot.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = r.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null) continue;
                materials[i] = new Material(materials[i]);
                ownedMaterials.Add(materials[i]);
            }
            r.sharedMaterials = materials;
        }
    }

    private void Start()
    {
        if (CarriedCake == null)
        {
            Debug.LogWarning("CreationShowcase : aucun gâteau transmis (scène lancée directement ?)");
            return;
        }

        // Le gâteau n'est plus qu'un objet à regarder : plus de découpe, de rotation à la souris, etc.
        foreach (MonoBehaviour script in CarriedCake.GetComponentsInChildren<MonoBehaviour>(true))
            script.enabled = false;

        FitToShowcase(CarriedCake.transform);
    }

    private void Update()
    {
        if (CarriedCake != null)
            CarriedCake.transform.RotateAround(transform.position, Vector3.up, spinSpeed * Time.deltaTime);
    }

    private void OnDestroy()
    {
        // On quitte la scène de fin : le gâteau transporté disparaît avec elle
        if (CarriedCake != null) Destroy(CarriedCake);
        CarriedCake = null;

        foreach (Material m in ownedMaterials)
            if (m != null) Destroy(m);
        ownedMaterials.Clear();
    }

    // Met le gâteau à l'échelle (targetWidth) et le centre sur le présentoir
    private void FitToShowcase(Transform cake)
    {
        cake.rotation = Quaternion.identity;
        Bounds bounds = RendererBounds(cake);
        float width = Mathf.Max(bounds.size.x, bounds.size.z);
        if (width > 0.0001f) cake.localScale *= targetWidth / width;

        bounds = RendererBounds(cake);
        cake.position += transform.position - bounds.center;
    }

    private static Bounds RendererBounds(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(root.position, Vector3.zero);

        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        return bounds;
    }
}
