using UnityEngine;

// Reçoit les Animation Events des animations Walk et Run de l'avatar Genies.
// Sans ce script, Unity affiche l'erreur « AnimationEvent 'OnFootstep' ... has no receiver ».
public class FootstepReceiver : MonoBehaviour
{
    // Appelée à chaque pas par les animations Walk et Run.
    public void OnFootstep(AnimationEvent animationEvent)
    {
        // Rien pour l'instant : on pourra jouer un son de pas ici.
    }

    // Appelée à l'atterrissage (certaines animations ont aussi cet event).
    public void OnLand(AnimationEvent animationEvent)
    {
    }
}
