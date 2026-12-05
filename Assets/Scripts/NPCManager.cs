
using Genies.Sdk;
using UnityEngine;
using System.Collections.Generic;

public class NPCManager : MonoBehaviour
{
    private ManagedAvatar avatar;
    private Transform avatarTransform;
    private Animator avatarAnimator;

    public enum CustomerState
    {
        Loading,
        WalkingToCheckout,
        WaitingForOrder,
        WalkingToExit,
        Finished
    }

    [Header("Customer Points")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private Transform checkoutPoint;
    [SerializeField] private Transform exitPoint;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private float rotationSpeed = 10f;
    [SerializeField] private float arrivalDistance = 0.1f;

    [Tooltip("Nombre d'essais de connexion au service Genies")]
    [SerializeField] private int loginAttempts = 3;

    // Avatars disponibles dans Genies, avec la taille de chacun
    private readonly Dictionary<string, float> avatars = new Dictionary<string, float>()
    {
        { "SatoruGojo", 1.9f },
        { "AlexHitchens", 2f },
        { "KarabaLaSorciere", 2f },
        { "KacperPluta", 1.90f },
        { "Booba", 1.9f },
        { "Hamza", 1.5f },
        { "HommePoire", 1.8f },
        { "MarineLePen", 1.7f }
    };

    [SerializeField] private CustomerState currentState = CustomerState.Loading;

    // Prevenu quand le client arrive au comptoir (affiche la commande dans la Boutique).
    public static event System.Action<NPCManager> OnCustomerArrived;

    private bool isDisposed = false;

    // Mémorise le dernier avatar sélectionné.
    private static string lastSelectedAvatar = "";

    private async void Start()
    {
        if (spawnPoint == null ||
            checkoutPoint == null ||
            exitPoint == null)
        {
            Debug.LogError("Il manque un point de déplacement !");
            return;
        }

        if (avatars == null || avatars.Count == 0)
        {
            Debug.LogError("Aucun avatar configuré dans la liste !");
            return;
        }

        try
        {
            Debug.Log("Connexion Genies...");

            if (!AvatarSdk.IsLoggedIn)
            {
                // Plusieurs essais : la connexion au service Genies echoue parfois.
                bool success = false;
                string reason = "";
                for (int attempt = 1; attempt <= loginAttempts && !success; attempt++)
                {
                    (success, reason) = await AvatarSdk.StartLoginAnonymousAsync();
                    if (this == null) return;
                    if (!success && attempt < loginAttempts)
                    {
                        Debug.LogWarning("Connexion Genies impossible (essai " + attempt + "/" + loginAttempts + "), nouvel essai...");
                        await System.Threading.Tasks.Task.Delay(2000);
                        if (this == null) return;
                    }
                }

                if (!success)
                {
                    Debug.LogError("Connexion impossible : " + reason);
                    return;
                }
            }

            Debug.Log("Connexion confirmée.");

            // Sélection aléatoire sans répétition immédiate.
            string selectedAvatar = SelectRandomAvatar();

            Debug.Log("Avatar sélectionné : " + selectedAvatar);

            avatar = await AvatarSdk.LoadFromLocalGameObjectAsync(
                selectedAvatar
            );

            if (this == null)
            {
                if (avatar != null)
                    avatar.Dispose();

                return;
            }

            if (avatar == null)
            {
                Debug.LogError("Avatar NULL !");
                return;
            }

            Debug.Log("Avatar chargé !");

            avatarTransform = avatar.Root.transform;

            avatarTransform.localScale =
                Vector3.one * avatars[selectedAvatar];

            avatarTransform.position = spawnPoint.position;
            avatarTransform.rotation = spawnPoint.rotation;

            avatarAnimator = avatar.Animator;

            if (avatarAnimator == null)
            {
                Debug.LogError("Animator introuvable !");
            }
            else if (avatarAnimator.GetComponent<FootstepReceiver>() == null)
            {
                // Reçoit les Animation Events OnFootstep / OnLand des animations Walk et Run.
                avatarAnimator.gameObject.AddComponent<FootstepReceiver>();
            }

            currentState = CustomerState.WalkingToCheckout;

            Debug.Log("Le client se dirige vers la caisse !");
        }
        catch (System.Exception e)
        {
            Debug.LogError("ERREUR : " + e);
        }
    }

    // Choisit un avatar différent du précédent.
    private string SelectRandomAvatar()
    {
        List<string> availableAvatars = new List<string>();

        foreach (string name in avatars.Keys)
        {
            if (!string.IsNullOrWhiteSpace(name))
            {
                if (name != lastSelectedAvatar)
                {
                    availableAvatars.Add(name);
                }
            }
        }

        // Si un seul avatar est configuré, on le sélectionne.
        if (availableAvatars.Count == 0)
        {
            foreach (string name in avatars.Keys)
            {
                if (!string.IsNullOrWhiteSpace(name))
                {
                    availableAvatars.Add(name);
                }
            }
        }

        if (availableAvatars.Count == 0)
            return null;

        int randomIndex = Random.Range(0, availableAvatars.Count);

        string selected = availableAvatars[randomIndex];

        lastSelectedAvatar = selected;

        return selected;
    }

    private void Update()
    {
        if (avatarTransform == null)
            return;

        switch (currentState)
        {
            case CustomerState.WalkingToCheckout:

                MoveTowardsPoint(checkoutPoint);

                if (HasReachedPoint(checkoutPoint))
                {
                    currentState = CustomerState.WaitingForOrder;

                    SetAnimationSpeed(0f);

                    Debug.Log("Le client attend sa commande.");

                    OnCustomerArrived?.Invoke(this);
                }

                break;

            case CustomerState.WaitingForOrder:

                SetAnimationSpeed(0f);

                break;

            case CustomerState.WalkingToExit:

                MoveTowardsPoint(exitPoint);

                if (HasReachedPoint(exitPoint))
                {
                    currentState = CustomerState.Finished;

                    SetAnimationSpeed(0f);

                    Debug.Log("Le client quitte la boutique.");

                    DisposeAvatar();
                }

                break;
        }
    }

    private void MoveTowardsPoint(Transform target)
    {
        if (target == null)
            return;

        Vector3 direction =
            target.position - avatarTransform.position;

        direction.y = 0f;

        if (direction.magnitude > arrivalDistance)
        {
            Vector3 movement = direction.normalized;

            avatarTransform.position = Vector3.MoveTowards(
                avatarTransform.position,
                target.position,
                moveSpeed * Time.deltaTime
            );

            Quaternion targetRotation =
                Quaternion.LookRotation(movement);

            avatarTransform.rotation = Quaternion.Slerp(
                avatarTransform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );

            SetAnimationSpeed(moveSpeed);
        }
    }

    private bool HasReachedPoint(Transform target)
    {
        if (target == null)
            return false;

        Vector3 currentPosition = avatarTransform.position;
        Vector3 targetPosition = target.position;

        currentPosition.y = 0f;
        targetPosition.y = 0f;

        return Vector3.Distance(
            currentPosition,
            targetPosition
        ) <= arrivalDistance;
    }

    private void SetAnimationSpeed(float speed)
    {
        if (avatarAnimator != null)
        {
            avatarAnimator.SetFloat("Speed", speed);
        }
    }

    // À appeler lorsque la commande du client est traitée.
    public void CompleteOrder()
    {
        if (currentState != CustomerState.WaitingForOrder)
        {
            Debug.LogWarning(
                "Le client n'est pas en attente de commande."
            );

            return;
        }

        Debug.Log("Commande terminée ! Le client part.");

        currentState = CustomerState.WalkingToExit;
    }

    private void DisposeAvatar()
    {
        if (avatar != null && !isDisposed)
        {
            isDisposed = true;

            avatar.Dispose();

            avatar = null;
            avatarTransform = null;
            avatarAnimator = null;
        }
    }

    private void OnDestroy()
    {
        DisposeAvatar();
    }
}
