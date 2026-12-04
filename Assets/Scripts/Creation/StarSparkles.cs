using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Petites étoiles animées en couronne autour du gâteau (scène de fin du mode Libre).
// Chaque étoile apparaît avec un petit "pop", tourne doucement autour du centre et scintille
// (taille, transparence et rotation qui varient avec des sinus décalés).
[RequireComponent(typeof(RectTransform))]
public class StarSparkles : MonoBehaviour
{
    [SerializeField] private Sprite starSprite;
    [SerializeField, Range(4, 40)] private int count = 16;

    [Tooltip("Rayons horizontal et vertical de la couronne d'étoiles (pixels du Canvas)")]
    [SerializeField] private Vector2 radius = new Vector2(360f, 250f);

    [Tooltip("Taille minimale et maximale des étoiles (pixels)")]
    [SerializeField] private Vector2 sizeRange = new Vector2(40f, 90f);

    [Tooltip("Vitesse de rotation de la couronne (degrés par seconde)")]
    [SerializeField] private float orbitSpeed = 8f;

    [Tooltip("Durée de l'apparition de chaque étoile (secondes)")]
    [SerializeField] private float popDuration = 0.5f;

    private class Star
    {
        public RectTransform rect;
        public Image image;
        public float angle;       // position sur la couronne (degrés)
        public float distance;    // 1 = sur la couronne, un peu plus ou un peu moins sinon
        public float twinkleSpeed;
        public float phase;
        public float spin;        // rotation propre (degrés par seconde)
        public float appearAt;    // instant d'apparition
    }

    private readonly List<Star> stars = new List<Star>();

    private void Start()
    {
        for (int i = 0; i < count; i++)
            stars.Add(CreateStar(i));
    }

    private Star CreateStar(int index)
    {
        GameObject go = new GameObject("Etoile_" + index, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);

        Image image = go.GetComponent<Image>();
        image.sprite = starSprite;
        image.raycastTarget = false;
        image.preserveAspect = true;

        RectTransform rect = go.GetComponent<RectTransform>();
        float size = Random.Range(sizeRange.x, sizeRange.y);
        rect.sizeDelta = new Vector2(size, size);

        return new Star
        {
            rect = rect,
            image = image,
            angle = index * 360f / count + Random.Range(-8f, 8f),
            distance = Random.Range(0.85f, 1.15f),
            twinkleSpeed = Random.Range(1.5f, 3.5f),
            phase = Random.Range(0f, Mathf.PI * 2f),
            spin = Random.Range(-40f, 40f),
            appearAt = Time.time + index * 0.06f
        };
    }

    private void Update()
    {
        float time = Time.time;
        foreach (Star star in stars)
        {
            star.angle += orbitSpeed * Time.deltaTime;
            float a = star.angle * Mathf.Deg2Rad;
            star.rect.anchoredPosition = new Vector2(Mathf.Cos(a) * radius.x, Mathf.Sin(a) * radius.y) * star.distance;

            // Scintillement : entre 0 et 1
            float twinkle = 0.5f + 0.5f * Mathf.Sin(time * star.twinkleSpeed + star.phase);
            float pop = PopScale(Mathf.Clamp01((time - star.appearAt) / popDuration));

            star.rect.localScale = Vector3.one * pop * (0.6f + 0.4f * twinkle);
            star.rect.localRotation = Quaternion.Euler(0f, 0f, time * star.spin);

            Color c = star.image.color;
            c.a = 0.45f + 0.55f * twinkle;
            star.image.color = c;
        }
    }

    // Apparition qui dépasse un peu avant de se poser (effet "pop")
    private static float PopScale(float t)
    {
        if (t <= 0f) return 0f;
        if (t >= 1f) return 1f;
        const float overshoot = 1.7f;
        float u = t - 1f;
        return 1f + u * u * ((overshoot + 1f) * u + overshoot);
    }
}
