using UnityEngine;
using UnityEngine.InputSystem;

// Plateau de la scène Travail :
// - clic molette maintenu + glisser à gauche/droite : fait tourner le plateau (et le gâteau dessus)
// - molette : zoom de la caméra
public class PlateRotator : MonoBehaviour
{
    [Header("Rotation")]
    [Tooltip("Degrés de rotation par pixel de déplacement de la souris")]
    [SerializeField] private float rotationSpeed = 0.4f;

    [Header("Zoom (champ de vision de la caméra)")]
    [SerializeField] private bool enableZoom = true;
    [SerializeField] private float zoomSpeed = 0.02f;
    [SerializeField] private float minFieldOfView = 25f;
    [SerializeField] private float maxFieldOfView = 60f;

    private Camera cam;

    private void Start()
    {
        cam = Camera.main;
    }

    private void Update()
    {
        if (Mouse.current == null || PauseManager.IsPaused) return;

        // Rotation du plateau autour de l'axe vertical
        if (Mouse.current.middleButton.isPressed)
        {
            float dx = Mouse.current.delta.ReadValue().x;
            transform.Rotate(0f, -dx * rotationSpeed, 0f, Space.World);
        }

        // Zoom
        if (enableZoom && cam != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
                cam.fieldOfView = Mathf.Clamp(cam.fieldOfView - scroll * zoomSpeed, minFieldOfView, maxFieldOfView);
        }
    }
}
